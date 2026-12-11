using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using System.Collections;
using System.Collections.Generic;
using RoomCreation.Data; // for ServerPayload
using RoomCreateScripts;  // for RoomParamManager, AutoScriptSpawner
using Newtonsoft.Json;
using System.Linq;

/// <summary>
/// 메인 게임 씬이 시작될 때 방 데이터를 로드하고 환경을 구성하는 오케스트레이터 클래스.
/// </summary>
public class SceneLoadManager : MonoBehaviour
{
    [Header("Dependencies")]
    [Tooltip("맵과 오브젝트 스폰을 담당하는 컴포넌트")]
    [SerializeField] private AutoScriptSpawner autoScriptSpawner;

    [Header("Map Configuration")]
    [Tooltip("테마 이름과 맵 프리팹의 Addressable 키를 매핑합니다.")]
    [SerializeField] private List<ThemeMapMapping> themeMaps;

    private GameObject currentMapInstance;

    [System.Serializable]
    public class ThemeMapMapping
    {
        public string themeName;
        public AssetReferenceGameObject mapPrefab;
    }

    private void Start()
    {
        if (autoScriptSpawner == null)
        {
            Debug.LogError("[SceneLoadManager] AutoScriptSpawner가 할당되지 않았습니다!");
            return;
        }

        string roomJson = RoomParamManager.Instance?.FinalRoomJson;

        if (string.IsNullOrEmpty(roomJson))
        {
            Debug.LogError("[SceneLoadManager] 로드할 방 데이터(JSON)가 없습니다. 메인 메뉴로 돌아갑니다.");
            // 예: SceneManager.LoadScene("MainMenuScene");
            return;
        }

        StartCoroutine(LoadRoomFlow(roomJson));
    }

    private IEnumerator LoadRoomFlow(string json)
    {
        // 1. JSON을 ServerPayload 객체로 역직렬화
        ServerPayload savedData = null;
        try
        {
            savedData = JsonConvert.DeserializeObject<ServerPayload>(json);
            if (savedData == null || string.IsNullOrEmpty(savedData.theme))
            {
                throw new System.Exception("JSON 파싱에 실패했거나 'theme' 필드가 없습니다.");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SceneLoadManager] JSON 역직렬화 오류: {e.Message}");
            yield break;
        }

        Debug.Log($"[SceneLoadManager] '{savedData.theme}' 테마의 방 로드를 시작합니다. (RUID: {savedData.ruid})");

        // 2. 테마에 맞는 맵 프리팹 검색
        var mapping = themeMaps.FirstOrDefault(m => m.themeName.Equals(savedData.theme, System.StringComparison.OrdinalIgnoreCase));
        if (mapping == null || !mapping.mapPrefab.RuntimeKeyIsValid())
        {
            Debug.LogError($"[SceneLoadManager] 테마 '{savedData.theme}'에 해당하는 맵 프리팹을 찾을 수 없습니다.");
            yield break;
        }

        // 3. 맵 비동기 로드 및 인스턴스화
        var handle = mapping.mapPrefab.LoadAssetAsync<GameObject>();
        yield return handle;

        if (handle.Status != AsyncOperationStatus.Succeeded)
        {
            Debug.LogError($"[SceneLoadManager] 맵 프리팹 로드 실패: {mapping.mapPrefab.AssetGUID}");
            yield break;
        }

        currentMapInstance = Instantiate(handle.Result);
        Debug.Log($"[SceneLoadManager] 맵 '{currentMapInstance.name}' 인스턴스 생성 완료.");

        // 4. AutoScriptSpawner를 사용해 오브젝트와 스크립트 스폰/적용
        Transform rootObjectsParent = currentMapInstance.transform.Find("RootGameObjects");
        if (rootObjectsParent == null)
        {
            Debug.LogWarning("[SceneLoadManager] 'RootGameObjects'를 찾지 못해 맵의 루트에 오브젝트를 생성합니다.");
            rootObjectsParent = currentMapInstance.transform;
        }

        autoScriptSpawner.StartSpawningProcess(currentMapInstance, json, rootObjectsParent);
    }
}