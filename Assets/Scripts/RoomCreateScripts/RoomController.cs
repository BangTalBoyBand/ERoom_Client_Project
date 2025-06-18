using System.Collections.Generic;
using Calcatz.VNDetectiveGUI;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

namespace RoomCreateScripts
{
    public class RoomController : MonoBehaviour
    {
        [SerializeField] private Alert confirmAlert;
        
        [SerializeField] private Button room1Button;
        [SerializeField] private Button room2Button;
        [SerializeField] private Button room3Button;
        [SerializeField] private Button room4Button;
        [SerializeField] private Button room5Button;
        [SerializeField] private Button room6Button;

        [SerializeField] private PageItemContainer room1Container;
        [SerializeField] private PageItemContainer room2Container;
        [SerializeField] private PageItemContainer room3Container;
        [SerializeField] private PageItemContainer room4Container;
        [SerializeField] private PageItemContainer room5Container;
        [SerializeField] private PageItemContainer room6Container;

        [SerializeField] private Transform mapParent; // 맵이 생성될 부모 오브젝트
        [SerializeField] private GameObject mapSelectUI; // MapSelect UI 오브젝트
        [SerializeField] private GameObject objectListUI; // ObjectList UI 오브젝트
        [SerializeField] private GameObject settingsUI; // Settings UI 오브젝트
        [SerializeField] private GameObject mapDetailUI; // Detail UI 오브젝트
            
        // ObjectList UI 내부 버튼들 참조
        [SerializeField] private Button settingButton; // ObjectList UI의 Setting 버튼
        [SerializeField] private Button backButton; // ObjectList UI의 Back 버튼
        [SerializeField] private Button settingsBackButton; // Settings UI의 Back 버튼
        [SerializeField] private Button detailApplyButton;
        [SerializeField] private Button detailBackButton;

        // ObjectList 관리자 참조
        [SerializeField] private ObjectListManager objectListManager;

        
        
        private List<PageItemContainer> allContainers = new List<PageItemContainer>();
        private Dictionary<Button, PageItemContainer> buttonContainerPairs = new Dictionary<Button, PageItemContainer>();
        private Dictionary<PageItemContainer, string> containerMapNames = new Dictionary<PageItemContainer, string>();
        private GameObject currentLoadedMap; // 현재 로드된 맵
        private GameObject currentMainCharacter; // 현재 로드된 메인 캐릭터
        private Transform originalCameraParent; // 카메라의 원래 부모 저장
        private bool isMapLoaded = false; // 맵이 로드되었는지 확인하는 플래그
        private bool isObjectListUIVisible = false; // ObjectList UI 표시 상태
        private string selectedMapName = "";
        
        // AutoScriptSpawner 참조 추가
        private AutoScriptSpawner autoScriptSpawner;

        private void Awake()
        {
            // AutoScriptSpawner 찾기
            autoScriptSpawner = FindFirstObjectByType<AutoScriptSpawner>();
            if (autoScriptSpawner == null)
            {
                Debug.LogWarning("[RoomController] AutoScriptSpawner not found in scene!");
            }
            else
            {
                Debug.Log("[RoomController] AutoScriptSpawner found and referenced");
                
                // AutoScriptSpawner 이벤트 구독
                if (autoScriptSpawner != null)
                {
                    autoScriptSpawner.OnObjectSpawned += HandleObjectSpawned;
                    autoScriptSpawner.OnObjectDestroyed += HandleObjectDestroyed;
                }
            }

            // ObjectListManager 찾기
            if (objectListManager == null)
            {
                objectListManager = FindFirstObjectByType<ObjectListManager>();
            }

            if (objectListManager != null)
            {
                // ObjectListManager 이벤트 구독
                objectListManager.OnObjectSelected += HandleObjectSelectedFromUI;
                objectListManager.OnObjectDeselected += HandleObjectDeselectedFromUI;
            }

            // 모든 컨테이너 초기화
            allContainers.Add(room1Container);
            allContainers.Add(room2Container);
            allContainers.Add(room3Container);
            allContainers.Add(room4Container);
            allContainers.Add(room5Container);
            allContainers.Add(room6Container);

            // 버튼과 컨테이너 페어링
            buttonContainerPairs.Add(room1Button, room1Container);
            buttonContainerPairs.Add(room2Button, room2Container);
            buttonContainerPairs.Add(room3Button, room3Container);
            buttonContainerPairs.Add(room4Button, room4Container);
            buttonContainerPairs.Add(room5Button, room5Container);
            buttonContainerPairs.Add(room6Button, room6Container);

            // 각 컨테이너와 맵 이름 매핑
            containerMapNames.Add(room1Container, "testMap01");
            containerMapNames.Add(room2Container, "testMap02");
            containerMapNames.Add(room3Container, "testMap03");
            containerMapNames.Add(room4Container, "testMap04");
            containerMapNames.Add(room5Container, "testMap05");
            containerMapNames.Add(room6Container, "testMap06");

            // 버튼 이벤트 리스너 설정
            room1Button.onClick.AddListener(() => HandleButtonClick(room1Button));
            room2Button.onClick.AddListener(() => HandleButtonClick(room2Button));
            room3Button.onClick.AddListener(() => HandleButtonClick(room3Button));
            room4Button.onClick.AddListener(() => HandleButtonClick(room4Button));
            room5Button.onClick.AddListener(() => HandleButtonClick(room5Button));
            room6Button.onClick.AddListener(() => HandleButtonClick(room6Button));

            // ObjectList UI 내부 버튼 이벤트 설정
            SetupObjectListUIButtons();

            // Detail UI 내부 버튼 이벤트 설정
            SetupDetailUIButtons();
            
            // UI 초기 상태 설정
            InitializeUIState();
        }

        private void OnDestroy()
        {
            // 이벤트 구독 해제
            if (autoScriptSpawner != null)
            {
                autoScriptSpawner.OnObjectSpawned -= HandleObjectSpawned;
                autoScriptSpawner.OnObjectDestroyed -= HandleObjectDestroyed;
            }

            if (objectListManager != null)
            {
                objectListManager.OnObjectSelected -= HandleObjectSelectedFromUI;
                objectListManager.OnObjectDeselected -= HandleObjectDeselectedFromUI;
            }
        }

        #region Object List Management

        /// <summary>
        /// AutoScriptSpawner에서 오브젝트가 생성되었을 때 호출
        /// </summary>
        private void HandleObjectSpawned(GameObject spawnedObject)
        {
            if (objectListManager != null && spawnedObject != null)
            {
                // 오브젝트 이름을 정리해서 표시
                string displayName = GetCleanObjectName(spawnedObject.name);
                objectListManager.AddObjectToList(spawnedObject, displayName);
                
                Debug.Log($"[RoomController] Added {displayName} to object list");
                
                if (autoScriptSpawner != null &&
                    autoScriptSpawner.ThumbnailCamera != null &&
                    autoScriptSpawner.ThumbnailRenderTexture != null)
                {
                    Texture2D thumbnail = ThumbnailGenerator.Capture(
                        spawnedObject,
                        autoScriptSpawner.ThumbnailCamera,
                        autoScriptSpawner.ThumbnailRenderTexture
                    );

                    objectListManager.RegisterPendingThumbnail(spawnedObject, thumbnail);
                }
                else
                {
                    Debug.LogWarning("[RoomController] ❌ 썸네일 생성 실패: AutoScriptSpawner 또는 카메라/RT 없음");
                }
            }
        }

        /// <summary>
        /// AutoScriptSpawner에서 오브젝트가 삭제되었을 때 호출
        /// </summary>
        private void HandleObjectDestroyed(GameObject destroyedObject)
        {
            if (objectListManager != null && destroyedObject != null)
            {
                objectListManager.RemoveObjectFromList(destroyedObject);
                
                Debug.Log($"[RoomController] Removed {destroyedObject.name} from object list");
            }
        }

        /// <summary>
        /// UI에서 오브젝트가 선택되었을 때 호출
        /// </summary>
        private void HandleObjectSelectedFromUI(GameObject selectedObject)
        {
            Debug.Log($"[RoomController] Object selected from UI: {selectedObject.name}");
            
            // 필요시 카메라를 해당 오브젝트로 이동하거나 기타 처리
            FocusOnSelectedObject(selectedObject);
        }

        /// <summary>
        /// UI에서 오브젝트 선택이 해제되었을 때 호출
        /// </summary>
        private void HandleObjectDeselectedFromUI(GameObject deselectedObject)
        {
            Debug.Log($"[RoomController] Object deselected from UI: {deselectedObject.name}");
        }

        /// <summary>
        /// 오브젝트 이름을 UI 표시용으로 정리
        /// </summary>
        private string GetCleanObjectName(string objectName)
        {
            // (Clone) 제거
            string cleanName = objectName.Replace("(Clone)", "").Trim();
            
            // 언더스코어를 공백으로 변경
            cleanName = cleanName.Replace("_", " ");
            
            // 첫 글자 대문자로
            if (cleanName.Length > 0)
            {
                cleanName = char.ToUpper(cleanName[0]) + cleanName.Substring(1);
            }
            
            return cleanName;
        }

        /// <summary>
        /// 선택된 오브젝트에 포커스
        /// </summary>
        private void FocusOnSelectedObject(GameObject targetObject)
        {
            if (targetObject == null || currentMainCharacter == null) return;

            // 캐릭터와 선택된 오브젝트 사이의 방향 계산
            Vector3 direction = (targetObject.transform.position - currentMainCharacter.transform.position).normalized;
            
            // 캐릭터가 오브젝트를 바라보도록 회전
            if (direction != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction);
                currentMainCharacter.transform.rotation = Quaternion.Slerp(
                    currentMainCharacter.transform.rotation, 
                    targetRotation, 
                    Time.deltaTime * 2f
                );
            }
        }

        #endregion

        private void SetupObjectListUIButtons()
        {
            // Setting 버튼 이벤트 설정
            if (settingButton != null)
            {
                settingButton.onClick.AddListener(OnSettingButtonClicked);
            }
            else
            {
                Debug.LogWarning("[RoomController] Setting button not assigned in inspector");
            }

            // Back 버튼 이벤트 설정
            if (backButton != null)
            {
                backButton.onClick.AddListener(OnBackButtonClicked);
            }
            else
            {
                Debug.LogWarning("[RoomController] Back button not assigned in inspector");
            }

            // Settings UI의 Back 버튼 이벤트 설정
            if (settingsBackButton != null)
            {
                settingsBackButton.onClick.AddListener(OnSettingsBackButtonClicked);
            }
            else
            {
                Debug.LogWarning("[RoomController] Settings back button not assigned in inspector");
            }
        }

        private void SetupDetailUIButtons()
        {
            if (detailBackButton != null)
            {
                detailBackButton.onClick.AddListener(HideMapDetailUI);
            }
            else
            {
                Debug.LogWarning("[RoomController] Detail back button not assigned in inspector");
            }

            if (detailApplyButton != null)
            {
                detailApplyButton.onClick.AddListener(() =>
                {
                    confirmAlert.Show(() =>
                    {
                        var detailController = mapDetailUI.GetComponent<RoomCreateDetailUIController>();
                        if (detailController != null)
                        {
                            detailController.OnApplyClicked(); // <-- 여기서 호출
                            LoadMap(selectedMapName);
                            mapDetailUI.SetActive(false);
                        }
                        else
                        {
                            Debug.LogError("[RoomController] ❌ DetailController 컴포넌트를 찾을 수 없습니다.");
                        }
                    });
                });
            }
            else
            {
                Debug.LogWarning("[RoomController] Detail apply button not assigned in inspector");
            }
        }
        
        private void InitializeUIState()
        {
            // ObjectList UI 초기에는 비활성화
            if (objectListUI != null)
            {
                objectListUI.SetActive(false);
                isObjectListUIVisible = false;
            }

            // Settings UI 초기에는 비활성화
            if (settingsUI != null)
            {
                settingsUI.SetActive(false);
            }

            // Detail UI 초기에는 비활성화
            if (mapDetailUI != null)
            {
                mapDetailUI.SetActive(false);
            }
        }

        private void Update()
        {
            // Q키 입력 처리 (맵이 로드된 경우에만)
            if (isMapLoaded && Keyboard.current.qKey.wasPressedThisFrame)
            {
                ToggleObjectListUI();
            }
        }

        #region UI Button Event Handlers

        /// <summary>
        /// ObjectList UI의 Setting 버튼 클릭 이벤트
        /// </summary>
        private void OnSettingButtonClicked()
        {
            ShowSettingsUI();
            Debug.Log("[RoomController] Settings button clicked - Settings UI opened");
        }

        /// <summary>
        /// ObjectList UI의 Back 버튼 클릭 이벤트
        /// </summary>
        private void OnBackButtonClicked()
        {
            // 맵과 오브젝트 모두 삭제
            UnloadCurrentMap();
            
            // MapSelect UI 다시 표시
            ShowMapSelectUI();
            
            Debug.Log("[RoomController] Back button clicked - Returned to Map Select");
        }

        /// <summary>
        /// Settings UI의 Back 버튼 클릭 이벤트
        /// </summary>
        private void OnSettingsBackButtonClicked()
        {
            HideSettingsUI();
            Debug.Log("[RoomController] Settings back button clicked - Returned to ObjectList UI");
        }

        #endregion

        #region Settings UI Management

        /// <summary>
        /// Settings UI를 표시하고 다른 UI 숨기기
        /// </summary>
        private void ShowSettingsUI()
        {
            if (settingsUI != null)
            {
                // Settings UI만 활성화
                settingsUI.SetActive(true);
                
                // ObjectList UI 숨기기 (Settings가 활성화된 동안)
                if (objectListUI != null)
                {
                    objectListUI.SetActive(false);
                }
                
                Debug.Log("[RoomController] Settings UI shown, ObjectList UI temporarily hidden");
            }
            else
            {
                Debug.LogWarning("[RoomController] Settings UI is not assigned in inspector");
            }
        }

        /// <summary>
        /// Settings UI를 숨기고 ObjectList UI 다시 표시
        /// </summary>
        private void HideSettingsUI()
        {
            if (settingsUI != null)
            {
                settingsUI.SetActive(false);
                
                // ObjectList UI 다시 표시 (맵이 로드된 상태라면)
                if (objectListUI != null && isMapLoaded)
                {
                    objectListUI.SetActive(true);
                    isObjectListUIVisible = true;
                }
                
                Debug.Log("[RoomController] Settings UI hidden, ObjectList UI restored");
            }
        }

        #endregion

        #region Detail UI Management

        private void ShowMapDetailUI()
        {
            if (mapSelectUI != null)
                mapSelectUI.SetActive(false);
            
            if (mapDetailUI != null)
            {
                var detailController = mapDetailUI.GetComponent<RoomCreateDetailUIController>();
                if (detailController != null)
                {
                    detailController.room_name = selectedMapName; // 전달
                }

                mapDetailUI.SetActive(true);
                Debug.Log("mapDetail UI shown");
            }
        }

        private void HideMapDetailUI()
        {
            if (mapDetailUI != null)
            {
                mapDetailUI.SetActive(false);
                Debug.Log("mapDetail UI hidden");
                
                if (mapSelectUI != null)
                    mapSelectUI.SetActive(true);
            }
            else
            {
                Debug.LogWarning("MapSelect UI is not assigned in the inspector");
            }
        }

        #endregion

        private void ToggleObjectListUI()
        {
            if (objectListUI != null)
            {
                isObjectListUIVisible = !isObjectListUIVisible;
                objectListUI.SetActive(isObjectListUIVisible);
                
                Debug.Log($"ObjectList UI {(isObjectListUIVisible ? "shown" : "hidden")} by Q key");
            }
        }

        private void HandleButtonClick(Button clickedButton)
        {
            PageItemContainer selectedContainer = buttonContainerPairs[clickedButton];
            selectedMapName = containerMapNames[selectedContainer];
            
            Debug.Log($"Button for {selectedContainer.name} clicked, loading map: {selectedMapName}");
            
            // 선택된 컨테이너 하이라이트, 나머지 언하이라이트
            HandleItemClick(selectedContainer);
        }

        private void HandleItemClick(PageItemContainer selected)
        {
            // 선택된 컨테이너 하이라이트
            selected.Highlight();
            
            // 나머지 컨테이너들 언하이라이트
            foreach (PageItemContainer container in allContainers)
            {
                if (container != selected)
                {
                    container.UnHighlight();
                }
            }

            confirmAlert.Show(() => {
                ShowMapDetailUI();
            });
        }

        private void LoadMap(string mapName)
        {
            // GameObject mapPrefab = Resources.Load<GameObject>($"testMap/{mapName}");

            Addressables.LoadAssetAsync<GameObject>($"{mapName}.prefab").Completed += handle =>
            {
                if (handle.Status == AsyncOperationStatus.Succeeded)
                {
                    GameObject mapPrefab = handle.Result;
                    // 1) 맵을 인스턴스화하고 위치 지정
                    currentLoadedMap = Instantiate(mapPrefab, mapParent != null ? mapParent : transform);
                    currentLoadedMap.transform.localPosition = new Vector3(14f, -4f, -16f);

                    // 2) 맵 내부 중심을 기준으로 캐릭터 배치
                    LoadMainCharacter();

                    HideMapSelectUI();
                    isMapLoaded = true;

                    // 3) AutoScriptSpawner에 맵 로드 완료 알림
                    if (autoScriptSpawner != null)
                    {
                        autoScriptSpawner.OnMapLoadCompleted(currentLoadedMap);
                        Debug.Log("[RoomController] ✅ Notified AutoScriptSpawner of map load completion");
                    }
                    else
                    {
                        Debug.LogError("[RoomController] ❌ AutoScriptSpawner is null!");
                    }

                    HideObjectListUI();

                    Debug.Log($"Map {mapName} loaded successfully with main character. Press Q to toggle ObjectList UI.");
                }
                else
                {
                    Debug.LogError($"Map {mapName} not found in Resources/testMap/");
                }
            };
        }

        // 나머지 기존 메서드들...
        private void LoadMainCharacter()
        {
            // GameObject characterPrefab = Resources.Load<GameObject>("Model/mainCharacter");
            Addressables.LoadAssetAsync<GameObject>($"mainCharacter.prefab").Completed += handle =>
            {
                if (handle.Status == AsyncOperationStatus.Succeeded)
                {
                    GameObject characterPrefab = handle.Result;
                    
                    if (characterPrefab == null && currentLoadedMap == null)
                    {
                        Debug.LogError("[RoomController] Main character prefab not found or map is null");
                        return;
                    }

                    Vector3 mapCenter = GetMapCenter(currentLoadedMap);
                    currentMainCharacter = Instantiate(characterPrefab, mapCenter, Quaternion.identity);
                    currentMainCharacter.transform.SetParent(currentLoadedMap.transform, true);

                    AttachMainCameraToCharacter();

                    Debug.Log($"[RoomController] Main character spawned at map center: {mapCenter}");
                }
                else
                {
                    Debug.LogError($"Main character not found!");
                }
            };
        }

        private void AttachMainCameraToCharacter()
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

            if (mainCamera != null && currentMainCharacter != null)
            {
                originalCameraParent = mainCamera.transform.parent;
                mainCamera.transform.SetParent(currentMainCharacter.transform);
                mainCamera.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                mainCamera.transform.localRotation = Quaternion.identity;
                
                Debug.Log("Main camera attached to character at local position (0, 0.8, 0)");
            }
            else
            {
                Debug.LogError("Main camera or main character not found, cannot attach camera");
            }
        }

        private void RestoreMainCamera()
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

            if (mainCamera != null)
            {
                mainCamera.transform.SetParent(originalCameraParent);
                Debug.Log("Main camera restored to original parent");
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

        private void HideMapSelectUI()
        {
            if (mapSelectUI != null)
            {
                mapSelectUI.SetActive(false);
                Debug.Log("MapSelect UI hidden");
            }
            else
            {
                Debug.LogWarning("MapSelect UI is not assigned in the inspector");
            }
        }

        private void ShowObjectListUI()
        {
            if (objectListUI != null && isMapLoaded)
            {
                objectListUI.SetActive(true);
                isObjectListUIVisible = true;
                Debug.Log("ObjectList UI shown");
            }
        }

        public void HideObjectListUI()
        {
            if (objectListUI != null)
            {
                objectListUI.SetActive(false);
                isObjectListUIVisible = false;
                Debug.Log("ObjectList UI hidden");
            }
        }

        public void ShowMapSelectUI()
        {
            if (mapSelectUI != null)
            {
                mapSelectUI.SetActive(true);
                Debug.Log("MapSelect UI shown");
            }
        }

        public void UnloadCurrentMap()
        {
            if (currentLoadedMap != null)
            {
                RestoreMainCamera();
                
                if (autoScriptSpawner != null)
                {
                    autoScriptSpawner.OnMapUnloaded();
                    Debug.Log("[RoomController] ✅ Notified AutoScriptSpawner of map unload");
                }
                
                DestroyImmediate(currentLoadedMap);
                currentLoadedMap = null;
                Debug.Log("Current map unloaded");
            }

            if (currentMainCharacter != null)
            {
                DestroyImmediate(currentMainCharacter);
                currentMainCharacter = null;
                Debug.Log("Main character unloaded");
            }

            // ObjectList 클리어
            if (objectListManager != null)
            {
                objectListManager.ClearObjectList();
            }

            isMapLoaded = false;
            HideObjectListUI();
            HideSettingsUI();
        }

        public bool IsMapLoaded()
        {
            return isMapLoaded;
        }

        public bool IsObjectListUIVisible()
        {
            return isObjectListUIVisible;
        }
    }
}