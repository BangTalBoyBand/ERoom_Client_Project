using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using RoomCreateScripts;
using RoomCreation.Data;
using TriLibCore;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations; // 추가

public class GameLoadController : MonoBehaviour
{
    private class ModelLoadResult
    {
        public GameObject Instance;
        public string ModelName;
        public RuntimeObjectData ObjectData;
        public Exception Error;
        public bool IsCompleted = false;
    }

    [Header("Addressable Keys")]
    [SerializeField] private string characterAddressableKey = "mainCharacter";

    [Header("Dependencies")]
    [Tooltip("오브젝트 하이라이트에 사용할 머티리얼")]
    [SerializeField] private Material highlightMaterial;
    public Transform contentParent;

    private string LocalModelPath;
    private Dictionary<string, Type> _compiledScripts;

    public GameObject LoadingPanel;
    public Loader loader;
    
    private readonly Dictionary<string, string> _mapAddressableKeys = new Dictionary<string, string>
    {
        { "surgery", "testMap01" }, { "garage", "testMap02" },
        { "victoria", "testMap03" }, { "horror", "testMap04" },
        { "warehouse", "testMap05" }, { "funeral", "testMap06" }
    };

    public List<GameObject> spawnedObjects { get; private set; }
    public GameObject currentMap { get; private set; }

    private void Awake()
    {
        spawnedObjects = new List<GameObject>();
        // ✅ (수정) 하드코딩된 경로 대신 Application.persistentDataPath를 사용합니다.
        LocalModelPath = Path.Combine(Application.persistentDataPath, "ModelCache");
        if (!Directory.Exists(LocalModelPath))
        {
            Directory.CreateDirectory(LocalModelPath);
        }
    }

    private IEnumerator Start()
    {
        if (LoadingPanel != null)
        {
            LoadingPanel.SetActive(true);
            loader.Show();
        }
        
        // 1. 저장된 JSON 파일 로드
        string fileName = $"{RoomParamManager.Instance.GetRoomId()}.json";
        string filePath = Path.Combine(Application.persistentDataPath, fileName);

        if (!File.Exists(filePath))
        {
            Debug.LogError($"[GameLoadController] 저장 파일을 찾을 수 없습니다: {filePath}");
            yield break;
        }
        string jsonString = File.ReadAllText(filePath, Encoding.UTF8);
        var saveData = JsonConvert.DeserializeObject<ServerPayload>(jsonString);

        // 2. 스크립트 컴파일
        var decodedScripts = saveData.scripts.ToDictionary(k => k.Key, v => DecodeBase64(v.Value));
        var compiledTypes = DynamicCompiler.CompileScriptsToTypes(decodedScripts);
        if (compiledTypes == null) { Debug.LogError("스크립트 컴파일 실패!"); yield break; }
        _compiledScripts = compiledTypes.ToDictionary(t => t.Name, t => t);

        // 3. 테마에 맞는 맵 로드
        if (!_mapAddressableKeys.TryGetValue(saveData.theme, out string mapKey))
        {
            Debug.LogError($"[GameLoadController] 테마 '{saveData.theme}'에 해당하는 맵 Addressable 키를 찾을 수 없습니다.");
            yield break;
        }
        var mapHandle = Addressables.InstantiateAsync(mapKey, contentParent);
        yield return mapHandle;
        if (mapHandle.Status != AsyncOperationStatus.Succeeded) { yield break; }
        currentMap = mapHandle.Result;
        currentMap.name = saveData.theme + "_Map";

        // 4. 동적 오브젝트 모델 로딩
        var pendingLoads = new List<ModelLoadResult>();
        foreach (var objDataPair in saveData.objects)
        {
            var result = new ModelLoadResult { ModelName = objDataPair.Key, ObjectData = objDataPair.Value };
            pendingLoads.Add(result);
            string modelFileName = $"{objDataPair.Key}.fbx";
            string localModelPath = Path.Combine(LocalModelPath, modelFileName);
            StartCoroutine(LoadModelFromFile(localModelPath, currentMap.transform, result));
        }
        yield return new WaitUntil(() => pendingLoads.All(r => r.IsCompleted));

        // 5. 로드된 동적 오브젝트 Transform 적용
        foreach (var result in pendingLoads)
        {
            if (result.Instance != null)
            {
                var instance = result.Instance;
                var data = result.ObjectData;
                instance.name = result.ModelName;
                instance.transform.SetParent(currentMap.transform, false);
                instance.transform.localPosition = new Vector3(data.transform.position[0], data.transform.position[1], data.transform.position[2]);
                instance.transform.localRotation = new Quaternion(data.transform.rotation[0], data.transform.rotation[1], data.transform.rotation[2], data.transform.rotation[3]);
                instance.transform.localScale = new Vector3(data.transform.scale[0], data.transform.scale[1], data.transform.scale[2]);

                // ✅ (수정) 동적 오브젝트에 스크립트와 콜라이더를 직접 부착합니다.
                AttachComponents(instance, data.attachedScripts);
                instance.tag = "Interactable";

                spawnedObjects.Add(instance);
            }
        }

        // 6. GameManager 생성 및 '기존' 오브젝트에 스크립트 부착
        AttachRemainingScripts(saveData);

        // ✅ (수정) 7. 메인 캐릭터 생성 및 카메라 설정
        var charHandle = Addressables.LoadAssetAsync<GameObject>(characterAddressableKey);
        yield return charHandle;
        if (charHandle.Status == AsyncOperationStatus.Succeeded)
        {
            var characterPrefab = charHandle.Result;
            Vector3 spawnPos = currentMap.transform.position; // 맵 중앙에 생성
            // ✅ (수정) 생성된 캐릭터 인스턴스를 변수에 저장합니다.
            var characterInstance = Instantiate(characterPrefab, spawnPos, Quaternion.identity, currentMap.transform);
            
            // ✅ (수정) 프리팹이 아닌, 생성된 인스턴스를 함수에 넘겨줍니다.
            AttachMainCameraToCharacter(characterInstance);
        }

        Debug.Log("[GameLoadController] 저장된 방 로딩 완료!");
        LoadingPanel.SetActive(false);
        loader.Hide();
    }
    
    private void AttachMainCameraToCharacter(GameObject characterInstance)
    {
        Camera mainCamera = Camera.main;
        if (mainCamera != null && characterInstance != null)
        {
            mainCamera.transform.SetParent(characterInstance.transform);
            mainCamera.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            mainCamera.transform.localRotation = Quaternion.identity;

            // ✅ PlayerMovement에 카메라 Transform 할당
            var playerMovement = characterInstance.GetComponent<PlayerMovement>();
            if (playerMovement != null)
            {
                playerMovement.cameraTransform = mainCamera.transform;
                Debug.Log("PlayerMovement에 카메라 Transform 할당 완료.");
            }

            // ✅ 카메라에 HighlightOutlineOnLook 컴포넌트 추가 및 설정
            if (highlightMaterial != null)
            {
                var highlighter = mainCamera.gameObject.AddComponent<HighlightOutlineOnLook>();
                highlighter.cam = mainCamera;
                highlighter.outlineMaterial = highlightMaterial;
                Debug.Log("카메라에 오브젝트 하이라이트(후광) 효과 추가 완료.");
            }
            else
            {
                Debug.LogWarning("Highlight Material이 할당되지 않아 후광 효과를 추가할 수 없습니다.");
            }
        }
    }
    
    /// <summary>
    /// ✅ (수정) 'Mesh1' 자식을 찾아 스크립트와 콜라이더를 부착하는 메서드
    /// </summary>
    private void AttachComponents(GameObject rootObject, List<SavedScriptData> scripts)
    {
        // "Mesh1" 자식 오브젝트를 찾습니다.
        Transform mesh1Transform = rootObject.transform.Find("Mesh1");
        GameObject targetGo = (mesh1Transform != null) ? mesh1Transform.gameObject : rootObject;

        // 이제 모든 컴포넌트는 찾아낸 'targetGo'에 부착됩니다.
        EnsureCollider(targetGo);
        
        // ✅ "Interactable" 태그를 targetGo(Mesh1)에 설정합니다.
        targetGo.tag = "Interactable";
        
        foreach (var scriptData in scripts)
        {
            if (_compiledScripts.TryGetValue(scriptData.scriptName, out Type scriptType))
            {
                targetGo.AddComponent(scriptType);
                Debug.Log($"'{targetGo.name}'에 '{scriptData.scriptName}' 스크립트 부착 완료.");
            }
        }
    }
    
    /// <summary>
    /// ✅ (수정) GameManager와 '기존' 오브젝트(existing_objects)에 대한 스크립트만 부착합니다.
    /// </summary>
    private void AttachRemainingScripts(ServerPayload saveData)
    {
        // GameManager 특별 처리
        if (_compiledScripts.TryGetValue("GameManager", out Type gameManagerType))
        {
            var gmObject = new GameObject("GameManager");
            gmObject.transform.SetParent(currentMap.transform);
            gmObject.AddComponent(gameManagerType);
            Debug.Log("[GameLoadController] GameManager 오브젝트 생성 완료.");
            _compiledScripts.Remove("GameManager");
        }

        var instructions = saveData.scenario.object_instructions.ToDictionary(i => i.name, i => i);
        foreach (var scriptPair in _compiledScripts)
        {
            string scriptName = scriptPair.Key;

            if (instructions.TryGetValue(scriptName, out var instruction) && instruction.type == "existing_interactive_object")
            {
                GameObject target = FindTargetGameObject(instruction.id, instruction.type);
                if (target != null)
                {
                    target.AddComponent(scriptPair.Value);
                    EnsureCollider(target);
                    target.tag = "Interactable2";
                    Debug.Log($"기존 오브젝트 '{target.name}'에 '{scriptName}' 스크립트 부착 완료.");
                }
                else
                {
                    Debug.LogWarning($"기존 오브젝트 '{instruction.id}'를 찾지 못했습니다.");
                }
            }
        }
    }
    
    private IEnumerator LoadModelFromFile(string localPath, Transform parent, ModelLoadResult result)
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
                    result.Error = new Exception("OnLoad에서 모델 원본이 로드되지 않았습니다.");
                    isMaterialed = true;
                    return;
                }
                
                result.Instance = Instantiate(loadedRoot);
                ProcessMaterials(result.Instance);

                foreach (var r in result.Instance.GetComponentsInChildren<Renderer>(true))
                {
                    r.enabled = false; r.enabled = true;
                }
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
        
        if (loadedRoot != null) { Destroy(loadedRoot); }
        result.IsCompleted = true;
    }

    // --- Helper Methods ---
    private GameObject FindTargetGameObject(string name, string type)
    {
        if (type == "interactive_object") // 동적으로 스폰된 오브젝트
        {
            return spawnedObjects.FirstOrDefault(o => o.name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }
        else // 맵에 원래 있던 오브젝트
        {
            return currentMap.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name.Equals(name, StringComparison.OrdinalIgnoreCase))?.gameObject;
        }
    }
    
    private void EnsureCollider(GameObject go)
    {
        if (go.GetComponent<Collider>() != null) return;
        var mc = go.AddComponent<MeshCollider>();
        mc.convex = true;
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
    
    // ProcessMaterials, GetHDRPShader 등 머티리얼 관련 메서드는 제공된 코드와 동일하게 유지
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
}