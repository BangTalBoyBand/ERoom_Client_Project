// 파일명: SceneOrchestrator.cs
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Manager;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Newtonsoft.Json;
using RoomCreateScripts;
using UnityEngine.ResourceManagement.AsyncOperations; // JSON 파싱을 위해 추가
using RoomData = Manager.RoomData; // MeshUpdateFlags

public class SceneOrchestrator : MonoBehaviour
{
    [Header("핵심 의존성")]
    [SerializeField] private AutoScriptSpawner _autoScriptSpawner;
    [Tooltip("씬의 UI 및 상호작용을 제어하는 RoomController")]
    [SerializeField] private RoomController _roomController; // RoomController 참조 추가

    [SerializeField] private RoomData roomData;
    
    private Dictionary<string, string> _mapAddressableKeys = new Dictionary<string, string>
    {
        { "surgery", "testMap01" }, { "garage", "testMap02" },
        { "victoria", "testMap03" }, { "horror", "testMap04" },
        { "warehouse", "testMap05" }, { "funeral", "testMap06" }
    };

    // JSON에서 'theme' 필드만 추출하기 위한 간단한 클래스
    private class ThemePayload
    {
        public string theme;
    }

    // Start 메서드를 async void로 변경하여 비동기 작업을 처리합니다.
    private async void Start()
    {
        if (_autoScriptSpawner == null || _roomController == null)
        {
            Debug.LogError("SceneOrchestrator에 AutoScriptSpawner 또는 RoomController가 연결되지 않았습니다!");
            return;
        }

        var roomId = RoomParamManager.Instance.GetRoomId();
        if (string.IsNullOrEmpty(roomId))
        {
            Debug.LogError("[RoomController] Room ID를 찾을 수 없습니다. MainScene부터 시작했는지 확인하세요.");
            return;
        }
            
        // 1. (가장 중요) .Result 대신 await를 사용하여 비동기적으로 결과를 기다립니다.
        try
        {
            roomData = await FirebaseDataService.Instance.LoadRoom(roomId);
            if (roomData == null)
            {
                Debug.LogError($"[RoomController] Room ID '{roomId}'에 해당하는 방 데이터를 불러오는 데 실패했습니다.");
                return;
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[RoomController] Firebase에서 방 데이터를 불러오는 중 예외 발생: {e.Message}");
            return;
        }
        
        string roomJson = RoomParamManager.Instance?.FinalRoomJson;
        if (string.IsNullOrEmpty(roomJson))
        {
            Debug.LogError("RoomParamManager에 방 데이터가 없어 프로세스를 시작할 수 없습니다.");
            return;
        }

        try
        {
            // 1. JSON에서 테마를 파싱하여 맵 키를 찾습니다.
            var payload = JsonConvert.DeserializeObject<ThemePayload>(roomJson);
            if (!_mapAddressableKeys.TryGetValue(payload?.theme, out string mapKey))
            {
                throw new Exception($"테마 '{payload?.theme}'에 해당하는 맵 키를 찾을 수 없습니다.");
            }

            Transform root = GameObject.Find("rootGameObjects")?.transform;
            if (root == null)
            {
                Debug.LogError("rootGameObjects가 존재하지 않음");
                return;
            }
            
            // 2. 맵을 로드 및 생성합니다. 이 맵이 모든 것의 최상위 부모가 됩니다.
            GameObject mapInstance = await Addressables.InstantiateAsync(mapKey).Task;
            if (mapInstance == null)
            {
                throw new Exception($"Addressable 맵 '{mapKey}' 생성에 실패했습니다.");
            }
            mapInstance.name = mapKey;
            mapInstance.transform.SetParent(root, false);
            
            Debug.Log($"[SceneOrchestrator] 맵 '{mapInstance.name}' 생성 완료.");

            // 3. 캐릭터를 생성하고 맵의 자식으로 설정합니다.
            GameObject characterInstance = await SpawnCharacterAsync(mapInstance);
        
            // 4. RoomController를 초기화합니다.
            _roomController.InitializeScene(mapInstance, characterInstance);
        
            // 5. (가장 중요) AutoScriptSpawner에 스폰 시작 명령을 내릴 때,
            //    생성된 'mapInstance'의 Transform을 부모로 직접 전달합니다.
            _autoScriptSpawner.StartSpawningProcess(mapInstance, roomJson, mapInstance.transform);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SceneOrchestrator] 씬 초기 설정 중 오류: {e.Message}");
        }
    }
    
    /// <summary>
    /// 맵 중앙에 메인 캐릭터를 생성하고 카메라를 붙입니다.
    /// </summary>
    private async Task<GameObject> SpawnCharacterAsync(GameObject mapInstance)
    {
        var handle = Addressables.LoadAssetAsync<GameObject>("mainCharacter");
        GameObject characterPrefab = await handle.Task;

        if (characterPrefab == null)
        {
            throw new Exception("mainCharacter 프리팹을 Addressables에서 로드할 수 없습니다.");
        }
        
        Vector3 mapCenter = GetMapCenter(mapInstance);
        GameObject characterInstance = Instantiate(characterPrefab, mapCenter, Quaternion.identity);
        characterInstance.transform.SetParent(mapInstance.transform, true);
        
        AttachMainCameraToCharacter(characterInstance);
        
        Debug.Log($"[SceneOrchestrator] 메인 캐릭터 생성 완료. 위치: {mapCenter}");
        return characterInstance;
    }
    
    private void AttachMainCameraToCharacter(GameObject characterInstance)
    {
        Camera mainCamera = Camera.main;
        
        if (mainCamera == null)
        {
            GameObject cameraObj = GameObject.FindWithTag("MainCamera");
            if (cameraObj != null)
            {
                mainCamera = cameraObj.GetComponent<Camera>();
            }
        }

        if (mainCamera != null && characterInstance != null)
        {
            _roomController.originalCameraParent = mainCamera.transform.parent;
            mainCamera.transform.SetParent(characterInstance.transform);
            mainCamera.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            mainCamera.transform.localRotation = Quaternion.identity;
            
            Debug.Log("Main camera attached to character at local position (0, 0.8, 0)");
        }
        else
        {
            Debug.LogError("Main camera or main character not found, cannot attach camera");
        }
    }

    private Vector3 GetMapCenter(GameObject map)
    {
        Renderer[] renderers = map.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return map.transform.position;

        Bounds combined = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combined.Encapsulate(renderers[i].bounds);
        }
        return combined.center;
    }
}