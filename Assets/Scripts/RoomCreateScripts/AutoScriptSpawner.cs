
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using TriLibCore;
using UnityEngine;
using TriLibCore.HDRP;
using UnityEditor; // HDRP 모듈이 설치되어야 인식됨
using UnityEngine.AddressableAssets;

public static class RendererBoundsUtility
{
    public static Bounds GetCombinedBounds(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(obj.transform.position, Vector3.zero);

        Bounds combinedBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combinedBounds.Encapsulate(renderers[i].bounds);
        }

        return combinedBounds;
    }
}

public static class ThumbnailGenerator
{
    public static Texture2D Capture(GameObject obj, Camera camera, RenderTexture renderTex)
    {
        var clone = GameObject.Instantiate(obj);
        clone.transform.localScale = Vector3.one;
        SetLayerRecursively(clone.transform, LayerMask.NameToLayer("Thumbnail"));

        // 고유한 위치로 격리하기 위해 Random 값 사용
        Vector3 isolatedPos = new Vector3(1000f + UnityEngine.Random.Range(-50f, 50f), 0f, 1000f + UnityEngine.Random.Range(-50f, 50f));
        clone.transform.position = isolatedPos;

        foreach (var renderer in clone.GetComponentsInChildren<Renderer>())
        {
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        Bounds bounds = RendererBoundsUtility.GetCombinedBounds(clone);

        // 카메라 위치 쿼터뷰 설정
        camera.orthographic = true;
        float maxExtent = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z);
        camera.orthographicSize = maxExtent * 3f;

        Vector3 offset = new Vector3(-1f, 1.5f, -1f).normalized * bounds.extents.magnitude * 2f;
        Vector3 cameraPos = bounds.center + offset;
        camera.transform.position = cameraPos;
        camera.transform.LookAt(bounds.center);

        // ✅ 동적 라이트 생성
        var lightGO = new GameObject("TempThumbnailLight");
        var light = lightGO.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.8f;
        light.color = Color.white;
        light.shadows = LightShadows.None;
        light.cullingMask = LayerMask.GetMask("Thumbnail");

        lightGO.transform.position = cameraPos + new Vector3(0.5f, 0.8f, 0.5f);
        lightGO.transform.rotation = Quaternion.Euler(45f, 45f, 0f);

        // 렌더링
        camera.targetTexture = renderTex;
        camera.Render();

        RenderTexture.active = renderTex;
        Texture2D texture = new Texture2D(renderTex.width, renderTex.height, TextureFormat.RGBA32, false);
        texture.ReadPixels(new Rect(0, 0, renderTex.width, renderTex.height), 0, 0);
        texture.Apply();

        RenderTexture.active = null;
        camera.targetTexture = null;

        // 즉시 제거를 위해 DestroyImmediate 사용
        GameObject.DestroyImmediate(clone);
        GameObject.DestroyImmediate(lightGO);

        return texture;
    }
    
    private static void SetLayerRecursively(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        foreach (Transform child in root)
            SetLayerRecursively(child, layer);
    }
}

namespace RoomCreateScripts
{
    public class AutoScriptSpawner : MonoBehaviour
    {
        private string waitingJsonData = null;
        private bool isMapReady = false;

        private class GameObjectResult
        {
            public GameObject Instance;
            public Exception Error;
            public bool IsCompleted => Instance != null || Error != null;
        }

        [SerializeField] private Camera thumbnailCamera;
        [SerializeField] private RenderTexture thumbnailRenderTexture;
        [SerializeField] private GameObject objectItemPrefab; // ObjectItemController 붙은 UI 프리팹
        [SerializeField] private Transform objectListParent; // UI 리스트 위치

        public Camera ThumbnailCamera => thumbnailCamera;
        public RenderTexture ThumbnailRenderTexture => thumbnailRenderTexture;

        [Header("Settings")] public string LocalModelPath = @"C:\\Users\\201-10\\EroomModels";
        public bool IsLocalTestMode = false;

        [Header("Runtime References")] public GameObject currentMap;
        [HideInInspector] public List<GameObject> spawnedObjects = new List<GameObject>();

        [Header("Loading UI")] public LoadingScreen loadingScreen; // 로딩창 참조 추가

        // 이벤트 추가 (ObjectListManager 연동용)
        public event Action<GameObject> OnObjectSpawned;
        public event Action<GameObject> OnObjectDestroyed; // 추가

        // RootObject 를 임시로 저장해두는 멤버 변수
        private int _scriptCount = 0;

        [Serializable]
        private class RootObject_Net
        {
            // Newtonsoft.Json 은 Dictionary<string, string>을 그대로 매핑해 줍니다.
            public Dictionary<string, string> model_tracking { get; set; }
            public Dictionary<string, string> scripts { get; set; }
        }

        /// <summary>
        /// 맵 로드 완료 시 호출
        /// </summary>
        public void OnMapLoadCompleted(GameObject map)
        {
            currentMap = map;
            isMapReady = true;
            Debug.Log("✅ 맵 준비 완료");

            // 이미 JSON 데이터가 도착했다면 즉시 처리
            if (!string.IsNullOrEmpty(waitingJsonData))
            {
                Debug.Log("📦 이미 도착한 JSON으로 오브젝트 스폰");
                LoadAndSpawn(waitingJsonData);
                waitingJsonData = null;
            }
        }

        /// <summary>
        /// 맵 언로드 시 호출 (기존에 스폰된 모든 오브젝트 제거)
        /// </summary>
        public void OnMapUnloaded()
        {
            foreach (var obj in spawnedObjects)
            {
                if (obj != null)
                {
                    // 오브젝트 삭제 이벤트 발생 (추가)
                    OnObjectDestroyed?.Invoke(obj);
                    Destroy(obj);
                }
            }

            Camera.main.transform.position = new Vector3(0f, 10f, -10f);
            spawnedObjects.Clear();
        }

        public void LoadAndSpawn(string json)
        {
            if (!isMapReady)
            {
                Debug.Log("🔄 맵이 아직 준비되지 않음. JSON 데이터 대기열에 추가");
                waitingJsonData = json;
                return;
            }

            Debug.Log("[AutoScriptSpawner] JSON 데이터로 오브젝트 스폰 시작");

            StartCoroutine(LoadAndSpawnCoroutine(json));
        }

        private IEnumerator LoadAndSpawnCoroutine(string json)
        {
            // json 문자열을 TextAsset처럼 래핑하여 기존 LoadAndSpawn 흐름과 동일하게 처리
            TextAsset wrappedAsset = new TextAsset(json);
            yield return LoadAndSpawn(wrappedAsset);
        }

        /// <summary>
        /// externe 에서 개별 오브젝트를 지울 때
        /// </summary>
        public void RemoveObject(GameObject obj)
        {
            if (spawnedObjects.Contains(obj))
            {
                spawnedObjects.Remove(obj);
                // 오브젝트 삭제 이벤트 발생 (추가)
                OnObjectDestroyed?.Invoke(obj);
                Destroy(obj);
            }
        }

        /// <summary>
        /// DynamicItemSpawner에서 호출할 수 있는 삭제 메서드 (추가)
        /// </summary>
        public void DestroySpawnedObject(GameObject objectToDestroy)
        {
            if (objectToDestroy == null) return;

            if (spawnedObjects.Contains(objectToDestroy))
            {
                spawnedObjects.Remove(objectToDestroy);

                // 오브젝트 삭제 이벤트 발생
                OnObjectDestroyed?.Invoke(objectToDestroy);

                Debug.Log($"[AutoScriptSpawner] Destroying object: {objectToDestroy.name}");

                // 실제 오브젝트 삭제
                Destroy(objectToDestroy);
            }
        }

        /// <summary>
        /// 생성된 모든 오브젝트 리스트를 반환 (추가)
        /// </summary>
        public List<GameObject> GetSpawnedObjects()
        {
            return new List<GameObject>(spawnedObjects);
        }

        /// <summary>
        /// 특정 이름의 오브젝트를 찾기 (추가)
        /// </summary>
        public GameObject FindSpawnedObject(string objectName)
        {
            foreach (GameObject obj in spawnedObjects)
            {
                if (obj != null && obj.name.Contains(objectName))
                {
                    return obj;
                }
            }

            return null;
        }

        /// <summary>
        /// Base64로 인코딩된 문자열을 디코딩합니다
        /// </summary>
        private string DecodeBase64(string base64String)
        {
            try
            {
                byte[] bytes = Convert.FromBase64String(base64String);
                return Encoding.UTF8.GetString(bytes);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AutoScriptSpawner] ❌ Base64 디코딩 실패: {ex.Message}");
                return string.Empty;
            }
        }

        /// <summary>
        /// 문자열이 Base64로 인코딩되어 있는지 확인합니다
        /// </summary>
        private bool IsBase64String(string str)
        {
            if (string.IsNullOrWhiteSpace(str))
                return false;

            // Base64 문자열 패턴 확인 (A-Z, a-z, 0-9, +, /, = 패딩)
            return Regex.IsMatch(str, @"^[A-Za-z0-9+/]*={0,2}$") && str.Length % 4 == 0;
        }

        // --------------------------------------------------------------------------------
        //   (2) LoadAndSpawn() 내부에서 "JSON → 전처리 → 컴파일 → Attach" 과정을 수행
        // --------------------------------------------------------------------------------
        private IEnumerator LoadAndSpawn(TextAsset externalAsset = null)
        {
            // 로딩창 표시
            if (loadingScreen != null)
            {
                loadingScreen.ShowLoadingScreen("스크립트 데이터 로딩 중...");
                loadingScreen.UpdateProgress(0f);
            }

            yield return new WaitForSeconds(0.1f); // UI 업데이트를 위한 짧은 대기

            TextAsset txtAsset = externalAsset;

            if (txtAsset == null)
            {
                // 테스트 모드 아닐 경우
                if (!IsLocalTestMode)
                {
                    Debug.LogError("❌ 텍스트 에셋이 외부에서 주입되지 않았습니다.");
                    yield break;
                }
            }

            if (IsLocalTestMode)
            {
                txtAsset = Addressables.LoadAssetAsync<TextAsset>("newMeshyDummyData.json").WaitForCompletion();

                if (txtAsset == null)
                {
                    Debug.LogError("[AutoScriptSpawner] ❌ Resources/newMeshyDummyData 텍스트 에셋을 찾을 수 없습니다.");
                    if (loadingScreen != null) loadingScreen.HideLoadingScreen();
                    yield break;
                }
            }

            if (loadingScreen != null)
                loadingScreen.UpdateProgress(0.1f, "JSON 데이터 파싱 중...");

            // 2. JSON 파싱: JsonUtility 대신 Json.NET 사용
            RootObject_Net root = null;
            try
            {
                // Newtonsoft.Json.JsonConvert 사용
                root = Newtonsoft.Json.JsonConvert.DeserializeObject<RootObject_Net>(txtAsset.text);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AutoScriptSpawner] ❌ JSON 파싱 오류 (Json.NET): {ex.Message}");
                if (loadingScreen != null) loadingScreen.HideLoadingScreen();
                yield break;
            }

            // 3. 실제로 딕셔너리가 제대로 들어왔는지 확인
            if (root == null || root.scripts == null || root.scripts.Count == 0)
            {
                Debug.LogWarning("[AutoScriptSpawner] ⚠️ scripts가 비어 있거나 JSON 파싱 결과가 null입니다.");
                if (loadingScreen != null) loadingScreen.HideLoadingScreen();
                yield break;
            }

            if (loadingScreen != null)
                loadingScreen.UpdateProgress(0.2f, "Base64 디코딩 중...");

            // 4. Base64 디코딩된 스크립트들을 저장할 새로운 Dictionary
            var decodedScripts = new Dictionary<string, string>();

            int processedCount = 0;
            foreach (var kvp in root.scripts)
            {
                string fileName = kvp.Key;
                string encodedValue = kvp.Value;

                // Base64로 인코딩되어 있는지 확인하고 디코딩
                string decodedValue;
                if (IsBase64String(encodedValue))
                {
                    decodedValue = DecodeBase64(encodedValue);
                    Debug.Log(
                        $"[AutoScriptSpawner] 📄 Base64 디코딩 완료: {fileName} ({encodedValue.Length} chars → {decodedValue.Length} chars)");
                }
                else
                {
                    // Base64가 아닌 경우 그대로 사용
                    decodedValue = encodedValue;
                    Debug.Log($"[AutoScriptSpawner] 📄 일반 텍스트로 처리: {fileName}");
                }

                decodedScripts[fileName] = decodedValue;

                processedCount++;
                if (loadingScreen != null)
                {
                    float progress = 0.2f + (processedCount / (float)root.scripts.Count) * 0.2f; // 20% ~ 40%
                    loadingScreen.UpdateProgress(progress);
                }
            }

            // 5. (이전처럼) 스크립트 개수를 멤버 변수에 저장
            _scriptCount = decodedScripts.Count;

            if (loadingScreen != null)
                loadingScreen.UpdateProgress(0.4f, "스크립트 전처리 중...");

            // 6. 전처리된 코드들을 모아서 SyntaxTree를 만든다
            var syntaxTrees = new List<SyntaxTree>();
            processedCount = 0;

            foreach (var kvp in decodedScripts) // 디코딩된 스크립트 사용
            {
                string fileName = kvp.Key; // e.g. "GameManager.cs"
                string codeText = kvp.Value; // 이제 디코딩된 코드
                string className = Path.GetFileNameWithoutExtension(fileName);

                // // ── (A) JSON에서 읽어온 값에 아직 \" 같은 이스케이프 시퀀스가 남아 있는 경우:
                // if (codeText.Contains("\\\"") || codeText.Contains("\\n") || codeText.Contains("\\t"))
                // {
                //     // Regex.Unescape: " \" " → "  " 처럼, 이스케이프 시퀀스를 실제 문자로 바꿔 줌
                //     codeText = Regex.Unescape(codeText);
                // }
                //

                // (디버그용) 실제로 어떤 C# 코드가 만들어졌는지 로그 확인
                Debug.Log(
                    $"[AutoScriptSpawner] [{fileName}] 코드 after unescape and decode:\n{codeText.Substring(0, Math.Min(500, codeText.Length))}...");

                // ---- (1) 여기가 핵심: Roslyn에 넘겨줄 "진짜 C# 코드"를 미리 정규식으로 손본다
                string preprocessed = PreprocessScriptCode(codeText, className);
                // PreprocessScriptCode 내부에서 이미 …
                // - 작은따옴표로 묶인 여러 글자 문자열 → 큰따옴표로 치환
                // - Duplicate OpenSafeDoor → 다른 이름으로 치환
                // - AllCluesGathered에 public 추가
                // - Input API 호출 → New Input System 호출로 치환
                // … 하는 모든 부분이 처리되고 나오는 최종 C# 코드가 preprocessed다.

                // --- (2) 원본 C#이 아닌, JSON 전송/로그용으로만 이스케이프할 필요가 있으면 여기서만 한정적으로 실행
                //     (Roslyn 구문 트리 파싱용으로는 이 값을 사용하면 안 된다!)
                string jsonReady = EscapeCodeForJson(preprocessed);
                // └─"로그나 JSON 직렬화 시에"만 이 문자열을 쓴다. 
                //     예: Debug.Log(jsonReady);  
                //     하지만 이걸 다시 ParseText에 넘기면 "이미 \"로 바뀐" 상태라서 구문 오류가 발생한다.

                // --- (3) SyntaxTree 생성: 반드시 preprocessed(C# 코드)만 넣는다
                var parseOptions = new CSharpParseOptions(languageVersion: LanguageVersion.Latest);
                var tree = CSharpSyntaxTree.ParseText(preprocessed, parseOptions, path: fileName);
                syntaxTrees.Add(tree);

                processedCount++;
                if (loadingScreen != null)
                {
                    float progress = 0.4f + (processedCount / (float)decodedScripts.Count) * 0.2f; // 40% ~ 60%
                    loadingScreen.UpdateProgress(progress);
                }
            }

            if (loadingScreen != null)
                loadingScreen.UpdateProgress(0.6f, "스크립트 컴파일 중...");

            // 7) 여러 SyntaxTree를 한 번에 컴파일
            Type[] compiledTypes = null;
            try
            {
                compiledTypes = CompileScriptsTogether(syntaxTrees);
                Debug.Log($"[AutoScriptSpawner] ✅ 스크립트 컴파일 성공: {compiledTypes.Length}개 타입");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AutoScriptSpawner] 🛑 전체 스크립트 컴파일 실패: {ex.Message}");
                if (loadingScreen != null) loadingScreen.HideLoadingScreen();
                yield break;
            }

            // ➤ (8) FBX 로딩 시작 — 동시 실행을 위해 하나하나가 아닌, 같이 실행시키고 나중에 기다림
            List<GameObjectResult> pendingLoads = new();
            int index = 0;
            foreach (var kvp in root.model_tracking)
            {
                Vector3 mapCenter = GetMapCenter(currentMap);
                Vector3 pos = CalculateSpawnPosition(mapCenter, index++);

                var result = new GameObjectResult();
                pendingLoads.Add(result);

                // 호출만 하고 yield 안 함-> 즉시 다음 루프 진입
                StartCoroutine(LoadModelFromFile(kvp.Value, currentMap, pos, result));
            }

            // ➤ (9) 모든 로딩 완료 시까지 대기 (동시 진행 중)
            yield return new WaitUntil(() => pendingLoads.All(r => r.IsCompleted));

            // ➤ (10) 완료된 결과 처리
            foreach (var res in pendingLoads)
            {
                if (res.Instance != null)
                {
                    spawnedObjects.Add(res.Instance);
                    OnObjectSpawned?.Invoke(res.Instance);
                }
                else
                {
                    Debug.LogError($"[AutoScriptSpawner] ❌ 모델 로딩 실패: {res.Error?.Message}");
                }
            }

            int loadedCount = pendingLoads.Count(r => r.Instance != null);
            Debug.Log($"[AutoScriptSpawner] 🎉 모든 모델 로딩 완료, 총 {loadedCount}개");

            // decodedScripts를 우선 'GameManager' 항목부터 분리해서 처리, 그 후 나머지를 처리
            var orderedScripts = new List<KeyValuePair<string, string>>();

            // 1) GameManager 먼저 추가
            foreach (var key in decodedScripts.Keys)
            {
                if (Path.GetFileNameWithoutExtension(key) == "GameManager")
                {
                    var value = "";

                    if (decodedScripts.TryGetValue(key, out value))
                        orderedScripts.Add(new KeyValuePair<string, string>(key, value));

                    break;
                }
            }

            // 2) GameManager 제외한 나머지 추가
            foreach (var key in decodedScripts.Keys)
            {
                if (Path.GetFileNameWithoutExtension(key) != "GameManager")
                {
                    var value = "";

                    if (decodedScripts.TryGetValue(key, out value))
                        orderedScripts.Add(new KeyValuePair<string, string>(key, value));
                }
            }

            foreach (var kvp in orderedScripts) // 디코딩된 스크립트 사용
            {
                string scriptFileName = kvp.Key;
                string scriptClassName = Path.GetFileNameWithoutExtension(scriptFileName);

                // 8-4) 컴포넌트 붙이기
                var typeToAttach = compiledTypes?.FirstOrDefault(t => t.Name == scriptClassName);
                if (typeToAttach != null && typeof(MonoBehaviour).IsAssignableFrom(typeToAttach))
                {
                    if (scriptClassName == "GameManager")
                    {
                        GameObject go = new GameObject("GameManager");
                        go.transform.SetParent(currentMap.transform, false);
                        go.AddComponent(typeToAttach);
                        Debug.Log("[AutoScriptSpawner] ✅ GameManager용 빈 오브젝트 생성 및 컴포넌트 붙임");
                    }
                    else
                    {
                        foreach (var spawnedObject in spawnedObjects)
                        {
                            if (spawnedObject.name == scriptClassName)
                            {
                                // 1) “Mesh1” 자식 찾기
                                var mesh1T = spawnedObject.transform.Find("Mesh1");
                                var target = mesh1T != null ? mesh1T.gameObject : spawnedObject;

                                EnsureCollider(target);

                                // 2) 스크립트 붙이기
                                var addedComponent = target.AddComponent(typeToAttach);
                                if (addedComponent is Behaviour behaviour)
                                {
                                    behaviour.enabled = false;
                                    Debug.Log($"[AutoScriptSpawner] ✅ {scriptClassName} 컴포넌트를 {target.name}에 붙이고 비활성화했습니다.");
                                }
                                else
                                {
                                    Debug.Log($"[AutoScriptSpawner] ✅ {scriptClassName} 컴포넌트를 {target.name}에 붙였습니다.");
                                }

                                // 3) InteractableObject 컴포넌트 추가
                                if (target.GetComponent<InteractableObject>() == null)
                                {
                                    target.AddComponent<InteractableObject>();
                                    Debug.Log($"[AutoScriptSpawner] ✅ InteractableObject 컴포넌트를 {target.name}에 추가했습니다.");
                                }


                                break;
                            }
                        }
                    }
                }
                else
                {
                    Debug.LogWarning($"[AutoScriptSpawner] ⚠️ 컴포넌트 타입을 찾을 수 없음: {scriptClassName}");
                }

                // 진행률 업데이트
                if (loadingScreen != null)
                {
                    float progress = 0.8f + (index / (float)decodedScripts.Count) * 0.2f; // 80% ~ 100%
                    loadingScreen.UpdateProgress(progress, $"오브젝트 생성 중... ({index}/{decodedScripts.Count})");
                }

                yield return null; // 한 프레임 쉬어서 렉 완화
            }

            // 완료
            if (loadingScreen != null)
            {
                loadingScreen.UpdateProgress(1f, "완료!");
                yield return new WaitForSeconds(0.5f); // 완료 메시지를 잠깐 보여줌
                loadingScreen.HideLoadingScreen();
            }

            Debug.Log($"[AutoScriptSpawner] 🎉 총 스폰된 오브젝트 수: {spawnedObjects.Count}");
        }

        // ▶ LoadModelFromUriCoroutine: 옵션 포함, FBX 확장자 판단, 로딩 완료 대기
        private IEnumerator LoadModelFromUriCoroutine(string uri, GameObject parent, Vector3 pos,
            GameObjectResult result)
        {
            var options = ScriptableObject.CreateInstance<AssetLoaderOptions>();
            options.ImportMaterials = true;
            options.ImportTextures = true;
            options.UseCoroutines = true;
            options.LoadTexturesViaWebRequest = true;

            string ext = Path.GetExtension(uri)?.Substring(1).ToLowerInvariant();
            if (string.IsNullOrEmpty(ext))
            {
                result.Error = new Exception("파일 확장자가 누락되었습니다. .fbx 등 포함해주세요.");
                Debug.LogError("[LoadModel] 확장자 오류: " + uri);
                yield break;
            }

            bool done = false;

            AssetDownloader.LoadModelFromUri(
                AssetDownloader.CreateWebRequest(uri),
                onLoad: ctx => { },
                onMaterialsLoad: ctx =>
                {
                    Debug.Log($"[LoadModel] onMaterialsLoad: {uri}");
                    var go = ctx.RootGameObject;
                    go.transform.SetParent(parent.transform, false);
                    go.transform.position = pos;
                    go.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);
                    result.Instance = go;
                    done = true;
                },
                onProgress: (ctx, prog) => { Debug.Log($"[LoadModel] progress {uri}: {prog:P1}"); },
                onError: err =>
                {
                    Debug.LogError($"[LoadModel] onError: {uri} → {err}");
                    result.Error = new Exception(err.ToString());
                    done = true;
                },
                wrapperGameObject: null,
                assetLoaderOptions: options,
                customContextData: null,
                fileExtension: ext,
                isZipFile: null,
                haltTask: false
            );

            Debug.Log($"[LoadModel] 시작: {uri}");
            yield return new WaitUntil(() => done);
            Debug.Log($"[LoadModel] 종료: {uri}, 성공? {result.Instance != null}");
        }

        private IEnumerator LoadModelFromFile(string localPath, GameObject parent, Vector3 pos, GameObjectResult result)
        {
            if (!File.Exists(localPath))
            {
                result.Error = new Exception($"파일이 존재하지 않음: {localPath}");
                yield break;
            }

            var options = ScriptableObject.CreateInstance<AssetLoaderOptions>();
            options.ImportMaterials = true;
            options.ImportTextures = true;
            options.UseCoroutines = true;
            options.LoadTexturesViaWebRequest = false;
            options.LoadTexturesAsSRGB = false;
            options.ShowLoadingWarnings = true;
            options.GetCompatibleTextureFormat = false;
            options.EnforceAlphaChannelTextures = false;
            options.UseUnityNativeTextureLoader = false;
            options.UseUnityNativeNormalCalculator = true;
            options.CreateMaterialsForAllModels = true;
            options.ApplyGammaCurveToMaterialColors = false;
            options.DoPBRConversion = false;

            bool done = false;
            bool materialsProcessed = false;

            AssetLoader.LoadModelFromFile(
                localPath,
                onLoad: ctx =>
                {
                    Debug.Log($"🎯 onLoad 콜백 실행: {ctx?.RootGameObject?.name}");
            
                    var root = ctx.RootGameObject;
                    
                    // 머터리얼이 아직 처리되지 않았다면 여기서 처리
                    if (!materialsProcessed)
                    {
                        ProcessMaterials(root);
                        materialsProcessed = true;
                    }
                    
                    SetupGameObject(root, parent, pos);
                    result.Instance = root;
                    done = true;
                },
                onMaterialsLoad: ctx =>
                {
                    Debug.Log($"🧾 onMaterialsLoad 콜백 실행: {ctx?.RootGameObject?.name}");
            
                    var root = ctx.RootGameObject;
            
                    // 머터리얼 처리
                    ProcessMaterials(root);
                    materialsProcessed = true;
            
                    // onLoad가 아직 실행되지 않았다면 여기서 GameObject 설정
                    if (result.Instance == null)
                    {
                        SetupGameObject(root, parent, pos);
                        result.Instance = root;
                        done = true;
                    }
                },
                onProgress: (ctx, prog) => { Debug.Log($"[LoadModel] progress {localPath}: {prog:P1}"); },
                onError: err =>
                {
                    Debug.LogError($"❌ 모델 로드 실패: {err}");
                    result.Error = new Exception(err.ToString());
                    done = true;
                },
                wrapperGameObject: parent,
                assetLoaderOptions: options
            );

            Debug.Log($"[LoadModel] 시작: {localPath}");
            yield return new WaitUntil(() => done);
            Debug.Log($"[LoadModel] 종료: {localPath}, 성공? {result.Instance != null}");
        }

        private void ProcessMaterials(GameObject root)
        {
            Shader hdrpShader = Shader.Find("HDRP/Lit");
            if (hdrpShader == null)
            {
                Debug.LogWarning("⚠️ HDRP/Lit 쉐이더를 찾을 수 없습니다. 기본 쉐이더를 사용합니다.");
                hdrpShader = Shader.Find("Standard"); // 대체 쉐이더
            }

            foreach (var renderer in root.GetComponentsInChildren<Renderer>())
            {
                Material[] newMats = new Material[renderer.sharedMaterials.Length];
        
                for (int i = 0; i < renderer.sharedMaterials.Length; i++)
                {
                    var oldMat = renderer.sharedMaterials[i];
            
                    if (oldMat == null)
                    {
                        // null 머터리얼인 경우 기본 머터리얼 생성
                        newMats[i] = new Material(hdrpShader);
                        continue;
                    }

                    // 🔍 원본 머터리얼 속성 디버깅 - 여기서 호출!
                    DebugMaterialProperties(oldMat);
                    
                    Debug.Log($"📦 기존 머터리얼: {oldMat.name}, 쉐이더: {oldMat.shader.name}");
            
                    var newMat = new Material(hdrpShader);
                    newMat.name = oldMat.name + "_HDRP";

                    // 다양한 속성명 시도해서 복사
                    CopyMaterialProperties(oldMat, newMat);
            
                    newMats[i] = newMat;
                    Debug.Log($"✅ 새 머터리얼 생성: {newMat.name}");
                }

                renderer.sharedMaterials = newMats;
                Debug.Log($"🔄 렌더러 {renderer.name}의 머터리얼 교체 완료");
            }
        }

        private void CopyMaterialProperties(Material source, Material target)
        {
            // 기본 색상 복사 (여러 속성명 시도)
            string[] colorProperties = { "_BaseColor", "_Color", "_MainColor", "_Diffuse" };
            foreach (var prop in colorProperties)
            {
                if (source.HasProperty(prop))
                {
                    Color color = source.GetColor(prop);
                    target.SetColor("_BaseColor", color);
                    Debug.Log($"🎨 색상 복사: {prop} -> _BaseColor = {color}");
                    break;
                }
            }

            // 메인 텍스처 복사 (여러 속성명 시도)
            string[] textureProperties = { "_BaseMap", "_MainTex", "_Diffuse", "_DiffuseMap", "_AlbedoMap" };
            foreach (var prop in textureProperties)
            {
                if (source.HasProperty(prop))
                {
                    Texture tex = source.GetTexture(prop);
                    if (tex != null)
                    {
                        target.SetTexture("_BaseColorMap", tex);
                        Debug.Log($"🖼️ 텍스처 복사: {prop} -> _BaseColorMap = {tex.name}");
                        break;
                    }
                }
            }

            // 노멀맵 복사
            string[] normalProperties = { "_BumpMap", "_NormalMap", "_Normal" };
            foreach (var prop in normalProperties)
            {
                if (source.HasProperty(prop))
                {
                    Texture normalTex = source.GetTexture(prop);
                    if (normalTex != null)
                    {
                        target.SetTexture("_NormalMap", normalTex);
                        target.SetFloat("_NormalScale", source.HasProperty("_BumpScale") ? source.GetFloat("_BumpScale") : 1.0f);
                        Debug.Log($"🗺️ 노멀맵 복사: {prop} -> _NormalMap = {normalTex.name}");
                        break;
                    }
                }
            }

            // 메탈릭/러프니스 복사
            if (source.HasProperty("_Metallic"))
            {
                target.SetFloat("_Metallic", source.GetFloat("_Metallic"));
            }
            if (source.HasProperty("_Glossiness") || source.HasProperty("_Smoothness"))
            {
                float smoothness = source.HasProperty("_Smoothness") ? source.GetFloat("_Smoothness") : source.GetFloat("_Glossiness");
                target.SetFloat("_Smoothness", smoothness);
            }
        }

        private void SetupGameObject(GameObject root, GameObject parent, Vector3 pos)
        {
            root.transform.SetParent(parent.transform, false);
            root.transform.position = pos;
            root.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);
        }
        
        private void DebugMaterialProperties(Material mat)
        {
            if (mat == null) 
            {
                Debug.Log("🔍 머터리얼이 null입니다.");
                return;
            }
    
            Debug.Log($"🔍 머터리얼 '{mat.name}' 속성 분석:");
            Debug.Log($"   쉐이더: {mat.shader.name}");
    
            // 쉐이더의 모든 속성 확인
            var shader = mat.shader;
            int propCount = ShaderUtil.GetPropertyCount(shader);
    
            for (int i = 0; i < propCount; i++)
            {
                string propName = ShaderUtil.GetPropertyName(shader, i);
                var propType = ShaderUtil.GetPropertyType(shader, i);
        
                try
                {
                    switch (propType)
                    {
                        case ShaderUtil.ShaderPropertyType.Color:
                            Debug.Log($"   🎨 {propName} (색상): {mat.GetColor(propName)}");
                            break;
                        case ShaderUtil.ShaderPropertyType.TexEnv:
                            var tex = mat.GetTexture(propName);
                            Debug.Log($"   🖼️ {propName} (텍스처): {(tex != null ? tex.name : "null")}");
                            break;
                        case ShaderUtil.ShaderPropertyType.Float:
                        case ShaderUtil.ShaderPropertyType.Range:
                            Debug.Log($"   🔢 {propName} (값): {mat.GetFloat(propName)}");
                            break;
                        case ShaderUtil.ShaderPropertyType.Vector:
                            Debug.Log($"   📐 {propName} (벡터): {mat.GetVector(propName)}");
                            break;
                    }
                }
                catch (System.Exception e)
                {
                    Debug.Log($"   ❌ {propName}: 속성 읽기 실패 - {e.Message}");
                }
            }
        }

        // FBX 오브젝트 생성 후 호출
        void EnsureCollider(GameObject go)
        {
            // 이미 콜라이더가 있으면 패스
            if (go.GetComponentInChildren<Collider>() != null)
                return;

            // MeshFilter 있는 곳에만 MeshCollider, 없으면 BoxCollider
            var meshFilters = go.GetComponentsInChildren<MeshFilter>();
            bool added = false;
            foreach (var mf in meshFilters)
            {
                if (mf.sharedMesh != null && mf.gameObject.GetComponent<Collider>() == null)
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.convex = true; // 동적/이벤트용엔 convex가 안전
                    added = true;
                }
            }

            if (!added)
            {
                // 그래도 없으면 루트에 BoxCollider라도 추가
                if (go.GetComponent<Collider>() == null)
                    go.AddComponent<BoxCollider>();
            }
        }

        #region Helpers for Preprocessing

        // --------------------------------------------------------------------------------
        //   (3) 전처리 메서드 모음
        // --------------------------------------------------------------------------------

        private string PreprocessScriptCode(string code, string className)
        {
            // // 1) 너무 긴 작은따옴표 문자 리터럴 → 큰따옴표 문자열로 치환
            // code = FixStringQuotes(code);
            //
            // // 2) Safe.OpenSafeDoor() 중복 정의 문제 자동 처리
            // code = RenameDuplicateOpenSafeDoor(code);
            //
            // // 3) GameManager.AllCluesGathered() 앞에 public을 붙여서 접근제한 해제
            // code = MakeAllCluesGatheredPublic(code);
            //
            // // 4) New Input System API 치환
            // code = AddInputSystemUsing(code);
            // code = ConvertInputApiCalls(code);
            //
            // // (추가) 너무 긴 문자열(큰따옴표 리터럴) 잘라내기
            // code = TruncateVeryLongStringLiterals(code);
            //
            // // (추가) 닫히지 않은 따옴표가 남아있다면 안전하게 빈 문자열로 대체
            // code = RemoveUnmatchedQuotes(code);

            return code;
        }

        private string FixStringQuotes(string code)
        {
            // (A) 'a'처럼 단일 문자 리터럴은 그대로 남긴다.
            // (B) '여러 글자 문자열...'처럼 작은따옴표로 묶여 있으면 큰따옴표로 바꿔 준다.
            return Regex.Replace(code,
                @"'([^']*)'", // 작은따옴표 내부 capture
                m =>
                {
                    string inner = m.Groups[1].Value;

                    // '한 글자만 있거나 제어문자 (예: '\n')인 경우 → 그대로 'x' 형태 유지
                    if (inner.Length == 1 || inner.StartsWith(@"\"))
                    {
                        return m.Value;
                    }

                    // 그 외 "여러 글자 문자열"은 큰따옴표로 바꾼다.
                    string escaped = inner.Replace("\"", "\\\"");
                    return "\"" + escaped + "\"";
                },
                RegexOptions.Singleline);
        }

        /// <summary>
        /// C# 코드를 JSON 안에 들어갈 문자열로 안전하게 변환한다.
        /// 내부의 모든 '\'를 '\\'로, '"'를 '\"'로 바꾼 뒤,
        /// 개행(\r\n 또는 \n)을 '\n' 리터럴로 치환해 준다.
        /// </summary>
        private string EscapeCodeForJson(string code)
        {
            // // 1) 역슬래시 자체를 먼저 이스케이프: "\" → "\\"
            // code = code.Replace(@"\", @"\\");
            //
            // // 2) 큰따옴표를 이스케이프: "\"" → "\\\""
            // //    (?<!\\)"  : 앞에 이미 백슬래시가 붙어 있지 않은 "를 찾아서
            // //    \\\"      : 백슬래시+큰따옴표("\\\"")로 바꾼다.
            // code = Regex.Replace(
            //     code,
            //     @"(?<!\\)""",
            //     "\\\"",
            //     RegexOptions.Singleline
            // );
            //
            // // 3) 개행(윈도우 \r\n과 유닉스 \n 모두) 을 \n 문자열 리터럴로 치환
            // code = code.Replace("\r\n", "\\n")
            //     .Replace("\n", "\\n");

            return code;
        }

        private string RenameDuplicateOpenSafeDoor(string code)
        {
            // Safe.cs 안에서 "void OpenSafeDoor(" 선언부를 "void OpenSafeDoorInstant("로 바꿔 준다.
            code = Regex.Replace(
                code,
                @"\bvoid\s+OpenSafeDoor\s*\(",
                "void OpenSafeDoorInstant(",
                RegexOptions.Singleline);

            // Safe.cs 안에서 "StartCoroutine(OpenSafeDoor())" 등 호출부도 같이 변환
            code = code.Replace("StartCoroutine(OpenSafeDoor()", "StartCoroutine(OpenSafeDoorInstant()");
            code = code.Replace("InitializeSafe(){ if", "InitializeSafe(){ if"); // 호출부가 따로 없으면 자연스럽게 넘어감

            return code;
        }

        private string MakeAllCluesGatheredPublic(string code)
        {
            // "bool AllCluesGathered(" 앞에 public이 없으면 붙여 준다. 
            // 원본에는 "bool AllCluesGathered()" → "public bool AllCluesGathered()"로 변경
            return Regex.Replace(code,
                @"\b(bool)\s+AllCluesGathered\s*\(",
                "public bool AllCluesGathered(",
                RegexOptions.Singleline);
        }

        private string AddInputSystemUsing(string code)
        {
            const string inputUsing = "using UnityEngine.InputSystem;";
            if (!Regex.IsMatch(code, @"using\s+UnityEngine\.InputSystem"))
            {
                if (code.Contains("using UnityEngine;"))
                    code = code.Replace("using UnityEngine;", "using UnityEngine;\n" + inputUsing);
                else
                    code = inputUsing + "\n" + code;
            }

            return code;
        }

        private string ConvertInputApiCalls(string code)
        {
            // 1) Keyboard 입력 치환 (camelCase로 변환)
            code = Regex.Replace(code,
                @"Input\.GetKeyDown\s*\(\s*KeyCode\.(UpArrow|DownArrow|Return|Escape)\s*\)",
                m =>
                {
                    // m.Groups[1].Value 는 "UpArrow" 또는 "DownArrow" 또는 "Return" 또는 "Escape"
                    string raw = m.Groups[1].Value;
                    // 첫 글자만 소문자로, 나머지는 그대로 둔 다음 "Key" 붙이기
                    string key = char.ToLower(raw[0]) + raw.Substring(1) + "Key";
                    // 단, Return → enterKey 로 매핑
                    if (raw == "Return") key = "enterKey";
                    // Escape → escapeKey 로 매핑 (InputSystem에서는 escapeKey)
                    if (raw == "Escape") key = "escapeKey";
                    return $"Keyboard.current.{key}.wasPressedThisFrame";
                });
            code = Regex.Replace(code,
                @"Input\.GetKeyUp\s*\(\s*KeyCode\.(UpArrow|DownArrow|Return|Escape)\s*\)",
                m =>
                {
                    string raw = m.Groups[1].Value;
                    string key = char.ToLower(raw[0]) + raw.Substring(1) + "Key";
                    if (raw == "Return") key = "enterKey";
                    if (raw == "Escape") key = "escapeKey";
                    return $"Keyboard.current.{key}.wasReleasedThisFrame";
                });
            code = Regex.Replace(code,
                @"Input\.GetKey\s*\(\s*KeyCode\.(UpArrow|DownArrow)\s*\)",
                m =>
                {
                    string raw = m.Groups[1].Value; // "UpArrow" 또는 "DownArrow"
                    string key = char.ToLower(raw[0]) + raw.Substring(1) + "Key";
                    return $"Keyboard.current.{key}.isPressed";
                });

            // 2) Mouse 입력 치환
            code = Regex.Replace(code,
                @"Input\.GetMouseButtonDown\s*\(\s*0\s*\)",
                "Mouse.current.leftButton.wasPressedThisFrame");
            code = Regex.Replace(code,
                @"Input\.GetMouseButtonDown\s*\(\s*1\s*\)",
                "Mouse.current.rightButton.wasPressedThisFrame");
            code = Regex.Replace(code,
                @"Input\.GetMouseButtonDown\s*\(\s*2\s*\)",
                "Mouse.current.middleButton.wasPressedThisFrame");

            code = Regex.Replace(code,
                @"Input\.GetMouseButton\s*\(\s*0\s*\)",
                "Mouse.current.leftButton.isPressed");
            code = Regex.Replace(code,
                @"Input\.GetMouseButton\s*\(\s*1\s*\)",
                "Mouse.current.rightButton.isPressed");
            code = Regex.Replace(code,
                @"Input\.GetMouseButton\s*\(\s*2\s*\)",
                "Mouse.current.middleButton.isPressed");

            return code;
        }

        private string TruncateVeryLongStringLiterals(string code)
        {
            // 예시: 큰따옴표 내부에 1000자 이상 들어 있는 문자열은 빈 문자열("")로 대체
            return Regex.Replace(code,
                @"""(.{1000,}?)""",
                "\"\"",
                RegexOptions.Singleline);
        }

        private string RemoveUnmatchedQuotes(string code)
        {
            // 예시: 설령 따옴표가 짝이 맞지 않아도 한 쌍이 넘어가는 부분을 무조건 빈 문자열로
            return Regex.Replace(code,
                @"""([^""]*?)(\r?\n|$)",
                "\"\"",
                RegexOptions.Singleline);
        }

        // --------------------------------------------------------------------------------
        //   (4) 모든 SyntaxTree를 모아서 동시에 컴파일하는 메서드
        // --------------------------------------------------------------------------------

        private Type[] CompileScriptsTogether(List<SyntaxTree> trees)
        {
            // 1) 현재 AppDomain에 로드된 어셈블리에서 "정적 참조" 수집
            var loadedAssemblies = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
                .Distinct()
                .ToList();

            var references = loadedAssemblies
                .Select(a => MetadataReference.CreateFromFile(a.Location))
                .OfType<PortableExecutableReference>()
                .Cast<MetadataReference>()
                .ToList();

            // 2) Unity가 빌드한 Assembly-CSharp.dll을 명시적으로 추가
            string asmCSharpPath =
                Path.Combine(Application.dataPath, "../Library/ScriptAssemblies/Assembly-CSharp.dll");
            if (File.Exists(asmCSharpPath))
            {
                var refAsmCSharp = MetadataReference.CreateFromFile(asmCSharpPath) as PortableExecutableReference;
                if (!references.OfType<PortableExecutableReference>().Any(r => r.FilePath == refAsmCSharp.FilePath))
                {
                    references.Add(refAsmCSharp);
                }
            }

            // 3) UnityEngine.CoreModule.dll (Vector3, MonoBehaviour 등) 추가
            var unityCore = loadedAssemblies.FirstOrDefault(a => a.GetName().Name == "UnityEngine.CoreModule");
            if (unityCore != null)
            {
                var refUnityCore = MetadataReference.CreateFromFile(unityCore.Location) as PortableExecutableReference;
                if (!references.OfType<PortableExecutableReference>().Any(r => r.FilePath == refUnityCore.FilePath))
                    references.Add(refUnityCore);
            }

            // 4) Unity.InputSystem.dll (New Input System) 추가
            var inputSysAsm = loadedAssemblies.FirstOrDefault(a => a.GetName().Name == "Unity.InputSystem");
            if (inputSysAsm != null)
            {
                var refInputSys = MetadataReference.CreateFromFile(inputSysAsm.Location) as PortableExecutableReference;
                if (!references.OfType<PortableExecutableReference>().Any(r => r.FilePath == refInputSys.FilePath))
                    references.Add(refInputSys);
            }

            // 5) CSharpCompilation 생성
            var compilation = CSharpCompilation.Create(
                assemblyName: "DynamicScripts_" + Guid.NewGuid().ToString("N"),
                syntaxTrees: trees.ToArray(),
                references: references,
                options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
            );

            // 6) Emit (DLL 생성)
            using (var ms = new MemoryStream())
            {
                EmitResult result = compilation.Emit(ms);
                if (!result.Success)
                {
                    // 오류가 있으면 모든 Diagnostic 메시지를 모아서 예외로 던진다.
                    var errors = string.Join("\n", result.Diagnostics
                        .Where(d => d.Severity == DiagnosticSeverity.Error)
                        .Select(d => d.ToString()));
                    throw new InvalidOperationException(errors);
                }

                ms.Seek(0, SeekOrigin.Begin);
                var assembly = Assembly.Load(ms.ToArray());

                // 7) MonoBehaviour를 상속한 타입만 골라서 배열로 반환
                return assembly.GetTypes()
                    .Where(t => typeof(MonoBehaviour).IsAssignableFrom(t))
                    .ToArray();
            }
        }

        // --------------------------------------------------------------------------------
        //   (5) 기타 헬퍼 메서드 (맵 중심 계산, Spawn 위치 등 기존 그대로 사용)
        // --------------------------------------------------------------------------------

        private Vector3 GetMapCenter(GameObject map)
        {
            var renderers = map.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return map.transform.position;
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers.Skip(1)) b.Encapsulate(r.bounds);
            return b.center;
        }

        private Vector3 CalculateSpawnPosition(Vector3 center, int index)
        {
            float radius = 2f;
            // ↳ 전체 스크립트 개수를 미리 멤버 변수 _scriptCount 에 저장했기 때문에, 여기서는 _scriptCount를 사용
            float angle = index * Mathf.PI * 2f / (_scriptCount > 0 ? _scriptCount : 1);
            return center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
        }

        #endregion
    }
}