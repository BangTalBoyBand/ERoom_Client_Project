
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using TriLibCore;
using UnityEngine;
using TriLibCore.HDRP;
using UnityEditor; // HDRP 모듈이 설치되어야 인식됨
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using RoomCreation.Data;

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
    // [RequireComponent(typeof(ModelLoader))]
    public class AutoScriptSpawner : MonoBehaviour
    {
        // 로딩 결과를 전달하기 위한 내부 클래스
        private class ModelLoadResult
        {
            public GameObject Instance;
            public string ModelName;
            public Exception Error;
            public bool IsCompleted = false;
        }

        [Header("Settings")]
        public string LocalModelPath = "C:\\Users\\201-10\\EroomModels\\";
        public bool IsLocalTestMode = false;

        [Header("Runtime References")]
        public GameObject currentMap;
        public GameObject loadingScreen;
        public Loader loader;

        public event Action<GameObject> OnObjectSpawned;
        public event Action<GameObject> OnObjectDestroyed;

        private List<GameObject> originalObjects = new List<GameObject>();
        public List<GameObject> spawnedObjects { get; private set; }
        private bool isMapReady = false;
        private string waitingJsonData = null;

        [SerializeField] private Camera thumbnailCamera;
        [SerializeField] private RenderTexture thumbnailRenderTexture;
        [SerializeField] private GameObject objectItemPrefab; // ObjectItemController 붙은 UI 프리팹
        [SerializeField] private Transform objectListParent; // UI 리스트 위치

        public Camera ThumbnailCamera => thumbnailCamera;
        public RenderTexture ThumbnailRenderTexture => thumbnailRenderTexture;

        // RootObject 를 임시로 저장해두는 멤버 변수
        private int _scriptCount = 0;
        
        private void Awake()
        {
            spawnedObjects = new List<GameObject>();
            // 의존성 자동 할당
            // if (modelLoader == null) modelLoader = GetComponent<ModelLoader>();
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
        
        /// <summary>
        /// SceneOrchestrator가 맵과 데이터를 모두 준비한 후 호출하는 새로운 진입점 메서드
        /// </summary>
        public void StartSpawningProcess(GameObject mapInstance, string json, Transform rootGameObjects)
        {
            Debug.Log("✅ AutoScriptSpawner가 맵과 데이터를 모두 전달받아 스폰을 시작합니다.");
        
            this.currentMap = mapInstance;
            loadingScreen.SetActive(true);
            loader.Show();
        
            // // 곧바로 비동기 스폰 프로세스를 시작합니다.
            // _ = RunLoadAndSpawnAsync(new TextAsset(json));
            StartCoroutine(LoadAndSpawnCoroutine(new TextAsset(json), rootGameObjects));
        }

        private IEnumerator LoadAndSpawnCoroutine(TextAsset externalAsset, Transform parent)
        {
            loader.UpdateLoadingUI(0);
            yield return null;

            // 1. JSON 파싱
            var root = JsonConvert.DeserializeObject<RootObject_Net>(externalAsset.text);
            if (root == null) { Debug.LogError("JSON 파싱 실패!"); if (loadingScreen != null) loadingScreen.SetActive(false); yield break; }
            loader.UpdateLoadingUI(0.1f);
            
            // 2. 스크립트 디코딩
            var decodedScripts = new Dictionary<string, string>();
            if (root.scripts != null)
            {
                foreach (var kvp in root.scripts) { decodedScripts[kvp.Key] = DecodeBase64(kvp.Value); }
            }

            loader.UpdateLoadingUI(0.2f);
            
            // 3. 스크립트 컴파일
            Type[] compiledTypes = DynamicCompiler.CompileScriptsToTypes(decodedScripts);
            if (compiledTypes == null) { Debug.LogError("스크립트 컴파일 실패!"); if (loadingScreen != null) loadingScreen.SetActive(false); yield break; }

            loader.UpdateLoadingUI(0.4f);
            
            // 4. 모델 동시 로딩 및 대기
            var modelsToLoad = root.model_tracking.urlModels ?? new Dictionary<string, JToken>();
            var pendingLoads = new List<ModelLoadResult>();

            if (modelsToLoad.Count > 0)
            {
                int count = 0;
                foreach (var kvp in modelsToLoad)
                {
                    var result = new ModelLoadResult { ModelName = kvp.Key };
                    pendingLoads.Add(result);

                    string filePath = Path.Combine(LocalModelPath, kvp.Value.Value<string>());
                    JToken scaleToken = root.scenario.model_scales.ContainsKey(kvp.Key) ? root.scenario.model_scales[kvp.Key] : null;
                    Vector3 modelScale = ParseModelScale(scaleToken, kvp.Key);

                    Vector3 centerPos = GetMapCenter(currentMap);
                    Vector3 spawnPos = CalculateSpawnPosition(centerPos, count++);
                    
                    // 이 스크립트가 직접 로딩 코루틴을 실행합니다.
                    StartCoroutine(LoadModelFromFile(filePath, parent, spawnPos, modelScale, result));
                }
                yield return new WaitUntil(() => pendingLoads.All(r => r.IsCompleted));
            }

            loader.UpdateLoadingUI(0.6f);
            
            // 5. 로드된 모델 결과 처리
            foreach (var result in pendingLoads)
            {
                if (result.Instance != null)
                {
                    result.Instance.name = result.ModelName;
                    spawnedObjects.Add(result.Instance);
                    OnObjectSpawned?.Invoke(result.Instance);
                }
                else
                {
                    Debug.LogError($"모델 '{result.ModelName}' 로딩 실패: {result.Error?.Message}");
                }
            }

            loader.UpdateLoadingUI(0.8f);
            
            // 6. 스크립트 부착
            AttachAllScripts(decodedScripts, compiledTypes, root.scenario.object_instructions);
            
            foreach (var obj in originalObjects)
            {
                obj.SetActive(false);
            }
            
            loader.UpdateLoadingUI(1f);
            
            if (loadingScreen != null) loadingScreen.SetActive(false);
            
            Debug.Log($"[AutoScriptSpawner] 스폰 완료! 총 생성된 오브젝트: {spawnedObjects.Count}");
            loader.Hide();
        }

        private IEnumerator LoadModelFromFile(string localPath, Transform parent, Vector3 pos, Vector3 modelScale, ModelLoadResult result)
        {
            bool isLoaded = false;
            bool isMaterialed = false;

            if (!File.Exists(localPath))
            {
                result.Error = new FileNotFoundException($"파일이 존재하지 않음: {localPath}");
                result.IsCompleted = true;
                yield break;
            }

            var options = AssetLoader.CreateDefaultLoaderOptions(false, true);
            options.ImportMeshes = true;
            options.ImportMaterials = true;

            GameObject loadedRoot = null;

            AssetLoader.LoadModelFromFile(
                localPath,
                onLoad: ctx => {
                    loadedRoot = ctx.RootGameObject;
                    isLoaded = true;
                },
                onMaterialsLoad: ctx => {
                    if (loadedRoot == null)
                    {
                        result.Error = new Exception($"OnLoad에서 모델 원본이 로드되지 않았습니다.");
                        isMaterialed = true;
                        return;
                    }
                    
                    var clone = Instantiate(loadedRoot);
                    
                    clone.transform.SetParent(parent, false);
                    clone.transform.localPosition = pos;
                    clone.transform.localRotation = Quaternion.identity;
                    clone.transform.localScale = modelScale;
                    
                    ProcessMaterials(clone);

                    foreach (var r in clone.GetComponentsInChildren<Renderer>(true))
                    {
                        r.enabled = false; r.enabled = true;
                    }
                    
                    result.Instance = clone;
                    isMaterialed = true;
                },
                onError: err => {
                    result.Error = new Exception(err.ToString());
                    isLoaded = isMaterialed = true;
                },
                wrapperGameObject: null,
                assetLoaderOptions: options
            );

            yield return new WaitUntil(() => isLoaded && isMaterialed);
            
            if (loadedRoot != null)
            {
                 originalObjects.Add(loadedRoot);
            }

            result.IsCompleted = true;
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
        
        #region Helper Methods

        private Vector3 ParseModelScale(JToken scaleToken, string modelKey)
        {
            Vector3 modelScale = Vector3.one * 0.2f; // 기본값
            if (scaleToken == null) return modelScale;
        
            if (scaleToken.Type == JTokenType.Float || scaleToken.Type == JTokenType.Integer)
            {
                modelScale = Vector3.one * scaleToken.Value<float>();
            }
            else if (scaleToken.Type == JTokenType.String)
            {
                if(float.TryParse(scaleToken.Value<string>(), out float uniformScale))
                    modelScale = Vector3.one * uniformScale;
            }
            else if (scaleToken.Type == JTokenType.Object)
            {
                float x = scaleToken["x"]?.Value<float>() ?? 0.2f;
                float y = scaleToken["y"]?.Value<float>() ?? 0.2f;
                float z = scaleToken["z"]?.Value<float>() ?? 0.2f;
                modelScale = new Vector3(x, y, z);
            }
            else
            {
                Debug.LogWarning($"[AutoScriptSpawner] 모델 `{modelKey}`의 scale 정보가 올바르지 않습니다. 기본값 사용.");
            }
            return modelScale;
        }
        
        private GameObject FindTargetGameObject(string nameKey, string type)
        {
            if (type == "interactive_object")
            {
                return spawnedObjects.FirstOrDefault(o => string.Equals(o.name, nameKey, StringComparison.OrdinalIgnoreCase));
            }
            else // existing_interactive_object
            {
                return currentMap.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => string.Equals(t.name, nameKey, StringComparison.OrdinalIgnoreCase))?.gameObject;
            }
        }
        
        private string DecodeBase64(string base64String)
        {
            if (string.IsNullOrWhiteSpace(base64String) || base64String.Length % 4 != 0) return base64String;
            try
            {
                return Encoding.UTF8.GetString(Convert.FromBase64String(base64String));
            }
            catch { return base64String; }
        }
        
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
            float angle = index * Mathf.PI * 2f / (spawnedObjects.Count > 0 ? spawnedObjects.Count : 1);
            return center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
        }

        private void AttachAllScripts(Dictionary<string, string> decodedScripts, Type[] compiledTypes, List<Instruction_Net> instructionsList)
        {
            var instructions = instructionsList.ToDictionary(i => i.name, i => i);
            var orderedScriptKeys = decodedScripts.Keys.OrderBy(k => Path.GetFileNameWithoutExtension(k) == "GameManager" ? 0 : 1).ToList();
        
            foreach (var scriptKey in orderedScriptKeys)
            {
                string scriptClassName = Path.GetFileNameWithoutExtension(scriptKey);
                Type typeToAttach = compiledTypes.FirstOrDefault(t => t.Name == scriptClassName);
                if (typeToAttach == null) continue;

                if (scriptClassName == "GameManager")
                {
                    var go = new GameObject("GameManager");
                    go.transform.SetParent(currentMap.transform, false);
                    go.AddComponent(typeToAttach);
                    continue;
                }

                instructions.TryGetValue(scriptClassName, out var instr);
                string type = instr?.type ?? "interactive_object";
                string idKey = (type == "existing_interactive_object" && !string.IsNullOrEmpty(instr.id)) ? instr.id : scriptClassName;

                GameObject rootTarget = FindTargetGameObject(idKey, type);
                if (rootTarget != null)
                {
                    AttachToTarget(rootTarget, type, typeToAttach, scriptClassName, decodedScripts[scriptKey]);
                }
            }
        }
        
        private void AttachToTarget(GameObject rootObject, string type, Type scriptType, string className, string decodedCode)
        {
            var mesh1Transform = rootObject.transform.Find("Mesh1");
            GameObject targetGo = mesh1Transform?.gameObject ?? rootObject;

            var comp = targetGo.AddComponent(scriptType) as MonoBehaviour;
            if (comp != null) comp.enabled = false;
        
            var holder = targetGo.AddComponent<RuntimeScriptSource>();
            holder.FileName = className;
            holder.SourceCode = decodedCode;

            EnsureCollider(targetGo);
            targetGo.tag = (type == "interactive_object") ? "Interactable" : "Interactable2";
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
        
        private void HandleError(IContextualizedError error, GameObject loadedRoot, TaskCompletionSource<GameObject> tcs, string errorSource)
        {
            var errorMsg = $"[ModelLoader] ❌ 로딩 에러: {errorSource} -> {error}";
            Debug.LogError(errorMsg);
            if (loadedRoot != null) Destroy(loadedRoot);
            tcs.TrySetException(new Exception(errorMsg));
        }
        
        private AssetLoaderOptions GetDefaultOptions()
        {
            var options = AssetLoader.CreateDefaultLoaderOptions(
                generateAssets: false,  // 에디터에 에셋으로 저장할 필요 없으면 false
                supressWarning: true    // 반복 경고 숨기기
            );
            
            options.ImportMeshes = true;
            options.ImportMaterials = true;
            options.ImportTextures = true;
            options.UseUnityNativeTextureLoader = true;
            options.LoadTexturesAsSRGB = false; // Linear 색 공간
            
            return options;
        }

        private void ProcessMaterials(GameObject root)
        {
            Shader hdrpShader = GetHDRPShader();
            if (hdrpShader == null) { Debug.LogError("사용 가능한 HDRP 셰이더를 찾을 수 없습니다!"); return; }

            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                // .materials를 사용하여 고유 인스턴스를 만듭니다. (가장 중요한 부분)
                var originalMaterials = renderer.materials;
                var newMaterials = new Material[originalMaterials.Length];
            
                for (int matIndex = 0; matIndex < originalMaterials.Length; matIndex++)
                {
                    var oldMat = originalMaterials[matIndex];
                    var newMat = new Material(hdrpShader);
                    if (oldMat != null)
                    {
                        newMat.name = oldMat.name + "_HDRP";
                        SetupHDRPMaterial(newMat);
                        CopyMaterialPropertiesForHDRP(oldMat, newMat);
                    }
                    newMaterials[matIndex] = newMat;
                }
                // 두 속성 모두에 할당하여 안정성을 높입니다.
                renderer.materials = newMaterials;
                renderer.sharedMaterials = newMaterials;
            }
        }
        
        private Shader GetHDRPShader()
        {
            // HDRP 쉐이더들을 우선순위대로 시도
            string[] hdrpShaders = {
                "HDRP/Lit",
                "HDRP/LitTessellation", 
                "HDRP/Unlit",
                "Shader Graphs/HDRP_Lit", // 커스텀 HDRP 쉐이더가 있다면
                "Hidden/HDRP/FallbackError" // 최후의 수단
            };

            foreach (string shaderName in hdrpShaders)
            {
                Shader shader = Shader.Find(shaderName);
                if (shader != null)
                {
                    Debug.Log($"✅ HDRP 쉐이더 발견: {shaderName}");
                    return shader;
                }
                else
                {
                    Debug.Log($"❌ HDRP 쉐이더 없음: {shaderName}");
                }
            }

            // 정말 마지막 수단 - 모든 쉐이더에서 HDRP 포함된 것 찾기
            Debug.LogWarning("⚠️ 기본 HDRP 쉐이더를 찾을 수 없어 대체 쉐이더를 검색합니다...");

            var allShaders = UnityEngine.Resources.FindObjectsOfTypeAll<Shader>();
            foreach (var shader in allShaders)
            {
                if (shader.name.Contains("HDRP") && !shader.name.Contains("Hidden"))
                {
                    Debug.Log($"🔍 대체 HDRP 쉐이더 발견: {shader.name}");
                    return shader;
                }
            }

            return null;
        }
        
        private void SetupHDRPMaterial(Material material)
        {
            if (material == null || material.shader == null) return;

            Debug.Log($"🔧 HDRP 머터리얼 기본 설정: {material.name}");

            // HDRP/Lit 쉐이더의 기본 설정
            try
            {
                // Surface Options
                if (material.HasProperty("_SurfaceType"))
                    material.SetFloat("_SurfaceType", 0); // 0 = Opaque, 1 = Transparent
            
                if (material.HasProperty("_BlendMode"))
                    material.SetFloat("_BlendMode", 0); // 0 = Alpha, 1 = Premultiply, etc.
            
                if (material.HasProperty("_AlphaCutoffEnable"))
                    material.SetFloat("_AlphaCutoffEnable", 0); // Alpha clipping off
            
                if (material.HasProperty("_DoubleSidedEnable"))
                    material.SetFloat("_DoubleSidedEnable", 0); // Double sided off
            
                // Material Type
                if (material.HasProperty("_MaterialID"))
                    material.SetFloat("_MaterialID", 1); // 1 = Standard
            
                // Base Color
                if (material.HasProperty("_BaseColor"))
                    material.SetColor("_BaseColor", Color.white);
            
                // PBR Properties
                if (material.HasProperty("_Metallic"))
                    material.SetFloat("_Metallic", 0.0f);
            
                if (material.HasProperty("_Smoothness"))
                    material.SetFloat("_Smoothness", 0.5f);
            
                // Normal Map Scale
                if (material.HasProperty("_NormalScale"))
                    material.SetFloat("_NormalScale", 1.0f);
            
                // Emission
                if (material.HasProperty("_EmissionColor"))
                    material.SetColor("_EmissionColor", Color.black);
            
                Debug.Log($"✅ HDRP 기본 설정 완료: {material.name}");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"⚠️ HDRP 설정 중 오류: {e.Message}");
            }
        }
        
        private void CopyMaterialPropertiesForHDRP(Material source, Material target)
        {
            if (source == null || target == null) return;
            
            Debug.Log($"🔄 HDRP용 속성 복사: {source.name} -> {target.name}");
            
            try
            {
                // 기본 색상 복사
                Color baseColor = Color.white;
                if (source.HasProperty("_Color")) baseColor = source.GetColor("_Color");
                else if (source.HasProperty("_BaseColor")) baseColor = source.GetColor("_BaseColor");
                else if (source.HasProperty("_MainColor")) baseColor = source.GetColor("_MainColor");
                else if (source.HasProperty("_Diffuse")) baseColor = source.GetColor("_Diffuse");
                else if (source.HasProperty("_Albedo")) baseColor = source.GetColor("_Albedo");
                
                if (target.HasProperty("_BaseColor"))
                {
                    target.SetColor("_BaseColor", baseColor);
                    Debug.Log($"🎨 베이스 컬러 복사: {baseColor}");
                }
                
                // 메인 텍스처 복사
                Texture mainTexture = null;
                if (source.HasProperty("_MainTex")) mainTexture = source.GetTexture("_MainTex");
                else if (source.HasProperty("_BaseColorMap")) mainTexture = source.GetTexture("_BaseColorMap");
                else if (source.HasProperty("_Diffuse")) mainTexture = source.GetTexture("_Diffuse");
                else if (source.HasProperty("_AlbedoMap")) mainTexture = source.GetTexture("_AlbedoMap");
                
                if (mainTexture != null && target.HasProperty("_BaseColorMap"))
                {
                    target.SetTexture("_BaseColorMap", mainTexture);
                    Debug.Log($"🖼️ 베이스 컬러 맵 복사: {mainTexture.name}");
                }
                
                // 노멀맵 복사
                Texture normalMap = null;
                if (source.HasProperty("_BumpMap")) normalMap = source.GetTexture("_BumpMap");
                else if (source.HasProperty("_NormalMap")) normalMap = source.GetTexture("_NormalMap");
                
                if (normalMap != null && target.HasProperty("_NormalMap"))
                {
                    target.SetTexture("_NormalMap", normalMap);
                    Debug.Log($"🗺️ 노멀맵 복사: {normalMap.name}");
                    
                    // 노멀맵 스케일
                    float normalScale = 1.0f;
                    if (source.HasProperty("_BumpScale")) normalScale = source.GetFloat("_BumpScale");
                    else if (source.HasProperty("_NormalScale")) normalScale = source.GetFloat("_NormalScale");
                    
                    if (target.HasProperty("_NormalScale"))
                    {
                        target.SetFloat("_NormalScale", normalScale);
                    }
                }
                
                // 메탈릭 복사
                if (target.HasProperty("_Metallic"))
                {
                    float metallic = 0.0f;
                    if (source.HasProperty("_Metallic")) metallic = source.GetFloat("_Metallic");
                    target.SetFloat("_Metallic", metallic);
                    Debug.Log($"⚡ 메탈릭 복사: {metallic}");
                }
                
                // 스무스니스 복사
                if (target.HasProperty("_Smoothness"))
                {
                    float smoothness = 0.5f;
                    if (source.HasProperty("_Smoothness")) smoothness = source.GetFloat("_Smoothness");
                    else if (source.HasProperty("_Glossiness")) smoothness = source.GetFloat("_Glossiness");
                    target.SetFloat("_Smoothness", smoothness);
                    Debug.Log($"✨ 스무스니스 복사: {smoothness}");
                }
                
                // 오클루전 맵
                if (source.HasProperty("_OcclusionMap") && target.HasProperty("_OcclusionMap"))
                {
                    Texture occlusionMap = source.GetTexture("_OcclusionMap");
                    if (occlusionMap != null)
                    {
                        target.SetTexture("_OcclusionMap", occlusionMap);
                        Debug.Log($"🌫️ 오클루전 맵 복사: {occlusionMap.name}");
                    }
                }
                
                // 예시: CopyMaterialPropertiesForHDRP 내부에서
                // Albedo(BaseColor) 텍스처 복사
                string[] albedoProps = { "_BaseColorMap", "_BaseMap", "_MainTex", "_AlbedoMap", "_Diffuse" };
                foreach (var prop in albedoProps) {
                    if (source.HasProperty(prop)) {
                        var tex = source.GetTexture(prop);
                        if (tex != null && target.HasProperty("_BaseColorMap")) {
                            target.SetTexture("_BaseColorMap", tex);
                            Debug.Log($"Copied Albedo from {prop}: {tex.name}");
                            break;
                        }
                    }
                }
                
                Debug.Log($"✅ HDRP 속성 복사 완료");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"❌ 속성 복사 중 오류: {e.Message}");
            }
        }
        
        #endregion
    }
}