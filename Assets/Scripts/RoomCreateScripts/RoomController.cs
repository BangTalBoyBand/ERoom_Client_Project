using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Firebase.Auth;
using Manager;
using Newtonsoft.Json;
using RoomCreation.Data;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RoomData = Manager.RoomData; // MeshUpdateFlags

[DisallowMultipleComponent]
public class RuntimeScriptSource : MonoBehaviour
{
    [Tooltip("원본 .cs 파일 이름 (예: GameManager.cs)")]
    public string FileName;

    [TextArea(5, 20)]
    [Tooltip("스크립트 전체 텍스트")]
    public string SourceCode;
}

namespace RoomCreateScripts
{
    public class RoomController : MonoBehaviour
    {
        private Dictionary<string, string> mapNameDict = new Dictionary<string, string>
        {
            { "우주선", "testMap01" },
            { "연구소", "testMap01" },
            { "저택", "testMap02" },
            { "빅토리아", "testMap03" },
            { "정신병동", "testMap04" },
            { "물류창고", "testMap05" },
            { "영안실", "testMap06" }
        };

        [SerializeField] private Transform mapParent; // 맵이 생성될 부모 오브젝트
        [SerializeField] private GameObject objectListUI; // ObjectList UI 오브젝트
        [SerializeField] private GameObject settingsUI; // Settings UI 오브젝트
        [SerializeField] private GameObject LoadingUI; // Settings UI 오브젝트
        [SerializeField] private GameObject toastPanel; // save panel 오브젝트

        // ObjectList UI 내부 버튼들 참조
        [Header("ObjectList UI Buttons")]
        [SerializeField] private Button settingButton; // ObjectList UI의 Setting 버튼
        [SerializeField] private Button saveButton;
        [SerializeField] private Button uploadButton;
        [SerializeField] private Button backButton; // ObjectList UI의 Back 버튼

        [SerializeField] private Button settingsBackButton; // Settings UI의 Back 버튼

        // ObjectList 관리자 참조
        [SerializeField] private ObjectListManager objectListManager;

        [Header("핵심 의존성")]
        [Tooltip("씬에 있는 AutoScriptSpawner를 여기에 연결해야 합니다.")]
        [SerializeField] private AutoScriptSpawner autoScriptSpawner;

        private bool isObjectListUIVisible = false; // ObjectList UI 표시 상태

        public GameObject currentLoadedMap { get; set; } // 현재 로드된 맵
        public GameObject currentMainCharacter { get; set; }  // 현재 로드된 메인 캐릭터
        public Transform originalCameraParent { get; set; }  // 카메라의 원래 부모 저장

        private string selectedMapName = "";
        private string currentTheme; // 현재 선택된 테마

        private bool isSceneReady = false; // 이 플래그가 중요합니다.

        private void Awake()
        {
            // AutoScriptSpawner 찾기
            autoScriptSpawner = FindFirstObjectByType<AutoScriptSpawner>();

            if (autoScriptSpawner != null)
            {
                // AutoScriptSpawner의 이벤트를 구독합니다.
                autoScriptSpawner.OnObjectSpawned += HandleObjectSpawned;
                autoScriptSpawner.OnObjectDestroyed += HandleObjectDestroyed;
                Debug.Log("[RoomController] AutoScriptSpawner 이벤트를 성공적으로 구독했습니다.");
            }
            else
            {
                Debug.LogError("[RoomController] AutoScriptSpawner를 찾을 수 없어 이벤트를 구독할 수 없습니다!");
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

            // ObjectList UI 내부 버튼 이벤트 설정
            SetupObjectListUIButtons();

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

        /// <summary>
        /// SceneOrchestrator가 맵과 캐릭터 생성을 완료한 후 호출해주는 초기화 메서드
        /// </summary>
        public void InitializeScene(GameObject mapInstance, GameObject characterInstance)
        {
            currentLoadedMap = mapInstance;
            currentMainCharacter = characterInstance;
            isSceneReady = true;

            HideObjectListUI(); // UI 초기화

            Debug.Log("[RoomController] SceneOrchestrator로부터 맵과 캐릭터 정보를 받아 초기화 완료.");
        }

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

            if (saveButton != null)
            {
                saveButton.onClick.AddListener(GenerateAndSaveFinalJson);
                Debug.Log("[RoomController] Save button → SaveFilteredAsGlb 연결 완료");
            }
            else
            {
                Debug.LogWarning("[RoomController] Save button이 할당되지 않음");
            }
        }

        // '저장' 또는 '서버 업로드' 버튼에 이 메서드를 연결합니다.
        public async void GenerateAndSaveFinalJson()
        {
            if (currentLoadedMap == null)
            {
                Debug.LogError("맵이 로드되지 않아 저장할 수 없습니다.");
                return;
            }

            // 이미 실행 중인 코루틴이 있다면 중지하고 새로 시작
            // (버튼을 여러 번 눌렀을 때를 대비)
            StopAllCoroutines();
            StartCoroutine((IEnumerator)ShowToastPanel());

            // 1. 기본 정보를 원본 JSON에서 가져옵니다.
            string originalJson = RoomParamManager.Instance.FinalRoomJson;
            var originalData = JsonConvert.DeserializeObject<RootObject_Net>(originalJson);

            // 2. 최종적으로 서버에 보낼 데이터 객체를 생성합니다.
            var finalPayload = new ServerPayload
            {
                uuid = FirebaseDataService.Instance.CurrentUserId,
                ruid = RoomParamManager.Instance.GetRoomId(),
                theme = RoomParamManager.Instance.GetRoomTheme(),
                difficulty = RoomParamManager.Instance.GetRoomDifficulty(),
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(),
                keywords = RoomParamManager.Instance.GetRoomKeywords(),
                scenario = originalData.scenario,
                scripts = originalData.scripts, // 원본 Base64 스크립트
                model_tracking = originalData.model_tracking.urlModels,
                objects = new Dictionary<string, RuntimeObjectData>()
            };

            // ✅ (가장 중요) 값으로만 저장하기 위한 ES3 설정 객체 생성
            var valueOnlySettings = new ES3Settings(ES3.ReferenceMode.ByValue);

            // 1. AutoScriptSpawner의 정확한 오브젝트 리스트를 순회합니다.
            foreach (var rootGo in autoScriptSpawner.spawnedObjects)
            {
                var targetGo = rootGo.transform.Find("Mesh1")?.gameObject ?? rootGo;
                if (!targetGo.CompareTag("Interactable")) continue;

                var runtimeData = new RuntimeObjectData
                {
                    transform = new SerializableTransform(rootGo.transform),
                    attachedScripts = new List<SavedScriptData>()
                };

                // 2. 스크립트 정보를 수집합니다.
                foreach (var source in targetGo.GetComponents<RuntimeScriptSource>())
                {
                    runtimeData.attachedScripts.Add(new SavedScriptData { scriptName = source.FileName, sourceCode = source.SourceCode });
                }

                // 3. 메시 및 머티리얼을 'ByValue' 모드로 직렬화합니다.
                var meshFilter = targetGo.GetComponent<MeshFilter>();
                if (meshFilter != null && meshFilter.mesh != null)
                {
                    // ✅ 설정 객체를 함께 전달하여 값으로 저장하도록 강제합니다.
                    byte[] meshBytes = ES3.Serialize(meshFilter.mesh, valueOnlySettings);
                    runtimeData.meshBase64 = Convert.ToBase64String(meshBytes);
                }

                var meshRenderer = targetGo.GetComponent<MeshRenderer>();
                if (meshRenderer != null)
                {
                    // ✅ 머티리얼 배열도 값으로 저장하도록 강제합니다.
                    byte[] materialsBytes = ES3.Serialize(meshRenderer.sharedMaterials, valueOnlySettings);
                    runtimeData.materialsBase64 = Convert.ToBase64String(materialsBytes);
                }

                // 4. 부모의 이름("Parrot" 등)을 Key로 사용하여 덮어쓰기 문제를 해결합니다.
                finalPayload.objects[rootGo.name] = runtimeData;
            }

            // 4. 최종 데이터 객체를 JSON 문자열로 변환합니다.
            string finalJson = JsonConvert.SerializeObject(finalPayload, Formatting.Indented);

            // 5. 콘솔에 출력하거나 파일로 저장, 또는 서버로 전송합니다.
            Debug.Log("--- 생성된 최종 JSON 데이터 ---");
            Debug.Log(finalJson);

            //C:\Users\201-08\AppData\LocalLow\DefaultCompany\Escape With AI
            string filePath = Path.Combine(Application.persistentDataPath, $"{RoomParamManager.Instance.GetRoomId()}.json");
            File.WriteAllText(filePath, finalJson, Encoding.UTF8);
            Debug.Log($"최종 JSON 파일이 저장되었습니다: {filePath}");

            await Manager.FirebaseDataService.Instance.SaveRoomFromJson(finalJson);
        }

        // 4. 패널을 2초간 보여주고 사라지게 하는 코루틴
        private IEnumerable ShowToastPanel()
        {
            Debug.Log("토스트 패널을 보여줍니다.");

            // 패널 활성화
            toastPanel.SetActive(true);

            // 2초 기다리기
            yield return new WaitForSeconds(2f);

            // 패널 비활성화
            toastPanel.SetActive(false);

            Debug.Log("토스트 패널을 숨깁니다.");
        }

        // Transform의 상대 경로를 계산하는 헬퍼 메서드
        private string GetGameObjectPath(Transform obj, Transform root)
        {
            var path = new List<string>();
            var current = obj;
            while (current != null && current != root)
            {
                path.Add(current.name);
                current = current.parent;
            }
            path.Reverse();
            return string.Join("/", path);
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

            if (LoadingUI != null)
            {
                LoadingUI.SetActive(true);
            }
        }

        private void Update()
        {
            // Q키 입력 처리 (맵이 로드된 경우에만)
            if (isSceneReady && Keyboard.current.qKey.wasPressedThisFrame)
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

            Debug.Log("[RoomController] Back button clicked - Returned to Map Select");

            SceneManager.LoadScene("MainScene");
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
                if (objectListUI != null && isSceneReady)
                {
                    objectListUI.SetActive(true);
                    isObjectListUIVisible = true;
                }

                Debug.Log("[RoomController] Settings UI hidden, ObjectList UI restored");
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

        public void HideObjectListUI()
        {
            if (objectListUI != null)
            {
                objectListUI.SetActive(false);
                isObjectListUIVisible = false;
                Debug.Log("ObjectList UI hidden");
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

            isSceneReady = false;
            HideObjectListUI();
            HideSettingsUI();
            LoadingUI.SetActive(false);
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
    }
}