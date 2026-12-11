using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UI.Data;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;
using RoomCreateScripts;
using UnityEngine.AddressableAssets;

namespace UI.Controllers
{
    /// <summary>
    /// 메인 UI 시스템 전체를 관리하는 컨트롤러 (안정성 개선, 해상도별 폰트 크기 조정)
    /// </summary>
    public class MainUIController : MonoBehaviour
    {
        [Header("UI Document")]
        [SerializeField]
        private UIDocument uiDocument;

        [Header("데이터베이스")][SerializeField] private RoomDatabase roomDatabase;
        [SerializeField] private bool enableAnimations = true;

        [Header("UI 설정")][SerializeField] private float uiScaleMultiplier = 1.0f;

        // ✅ 추가된 부분: 사운드 설정
        [Header("사운드 설정")]
        [SerializeField] private AudioClip buttonClickSound;
        
        // 하위 컨트롤러
        private NavigationController navigationController;
        private SidebarController sidebarController;
        private RoomListController roomListController;
        private RoomCreationController roomCreationController;
        private ShopController shopController;
        private HelpController helpController;

        // UI 상태
        private VisualElement root;
        private Dictionary<string, VisualElement> screens;
        private string currentScreen = "room-list";
        private string currentResolutionClass = "";
        private bool isInitialized = false;
        private float currentFontScale = 1.0f;

        // 폰트 관리
        private static readonly Dictionary<VisualElement, bool> fontAppliedElements =
            new Dictionary<VisualElement, bool>();

        public string CurrentScreen => currentScreen;

        private void Awake()
        {
            try
            {
                ValidateComponents();
                CreateControllers();
            }
            catch (Exception e)
            {
                Debug.LogError($"[MainUIController] Awake 오류: {e.Message}");
            }
        }

        private void OnEnable()
        {
            try
            {
                if (!isInitialized)
                {
                    InitializeUI();
                    RegisterEvents();
                    isInitialized = true;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[MainUIController] OnEnable 오류: {e.Message}");
            }
        }

        private void OnDisable()
        {
            UnregisterEvents();
            UnregisterButtonSoundEvents(); // ✅ 추가된 부분
        }

        private void OnDestroy()
        {
            CleanupResources();
        }

        private void ValidateComponents()
        {
            if (uiDocument == null)
            {
                uiDocument = GetComponent<UIDocument>();
                if (uiDocument == null)
                {
                    throw new System.Exception("UIDocument를 찾을 수 없습니다!");
                }
            }

            if (roomDatabase == null)
            {
                Debug.LogWarning("[MainUIController] RoomDatabase가 설정되지 않았습니다!");
            }
        }

        private void CreateControllers()
        {
            navigationController = GetOrAddComponent<NavigationController>();
            sidebarController = GetOrAddComponent<SidebarController>();
            roomListController = GetOrAddComponent<RoomListController>();
            roomCreationController = GetOrAddComponent<RoomCreationController>();
            shopController = GetOrAddComponent<ShopController>();
            helpController = GetOrAddComponent<HelpController>();
        }

        private void InitializeUI()
        {
            if (uiDocument?.rootVisualElement == null)
            {
                Debug.LogError("[MainUIController] UIDocument의 rootVisualElement가 null입니다!");
                return;
            }

            root = uiDocument.rootVisualElement;
            // 해상도별 폰트 스케일은 별도로 처리
            FindScreenElements();
            InitializeControllers();
            RegisterButtonSoundEvents(); // ✅ 추가된 부분: 모든 버튼에 사운드 이벤트 등록
            ShowScreen("room-list");

            // 초기 폰트 크기 설정 (FHD 기준)
            ApplyFontScale(1.0f);

            Debug.Log("[MainUIController] UI 초기화 완료");
        }

        private T GetOrAddComponent<T>() where T : Component
        {
            T component = GetComponent<T>();
            if (component == null)
            {
                component = gameObject.AddComponent<T>();
            }

            return component;
        }

        private void FindScreenElements()
        {
            screens = new Dictionary<string, VisualElement>();

            var screenNames = new[] { "room-list", "room-creation", "shop", "help", "profile" };

            foreach (var screenName in screenNames)
            {
                var screenElement = root.Q<VisualElement>($"{screenName}-screen");
                if (screenElement != null)
                {
                    screens[screenName] = screenElement;
                }
                else
                {
                    Debug.LogWarning($"[MainUIController] {screenName}-screen을 찾을 수 없습니다!");
                }
            }
        }

        private void InitializeControllers()
        {
            try
            {
                navigationController?.Initialize(root, this);
                sidebarController?.Initialize(root, roomDatabase);
                roomListController?.Initialize(root, roomDatabase);
                roomCreationController?.Initialize(root, roomDatabase);
                shopController?.Initialize(root);
                helpController?.Initialize(root);

                SetupControllerConnections();
            }
            catch (Exception e)
            {
                Debug.LogError($"[MainUIController] 컨트롤러 초기화 오류: {e.Message}");
            }
        }

        private void SetupControllerConnections()
        {
            // 사이드바와 방 목록 연결
            if (sidebarController != null && roomListController != null)
            {
                sidebarController.OnThemeSelected += roomListController.FilterByTheme;
            }

            // 네비게이션과 메인 연결
            if (navigationController != null)
            {
                navigationController.OnMenuSelected += ShowScreen;
                navigationController.OnSearchSubmitted += OnSearchSubmitted;
            }
        }

        private void RegisterEvents()
        {
            try
            {
                if (roomListController != null)
                    roomListController.OnRoomSelected += OnRoomSelected;

                if (roomCreationController != null)
                {
                    roomCreationController.OnRoomCreated += OnRoomCreated;
                    roomCreationController.OnCreationCancelled += OnRoomCreationCancelled;
                }

                if (shopController != null)
                    shopController.OnItemPurchased += OnItemPurchased;

                if (navigationController != null)
                    navigationController.OnSettingsApplied += OnSettingsApplied;
                var signOutBtn = root.Q<Button>("signout-btn");
                if (signOutBtn != null)
                {
                    signOutBtn.clicked += OnSignOutClicked;
                    Debug.Log("[MainUIController] Sign Out 버튼 이벤트 등록 완료");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[MainUIController] 이벤트 등록 오류: {e.Message}");
            }
        }

        private void UnregisterEvents()
        {
            try
            {
                if (roomListController != null)
                    roomListController.OnRoomSelected -= OnRoomSelected;

                if (roomCreationController != null)
                {
                    roomCreationController.OnRoomCreated -= OnRoomCreated;
                    roomCreationController.OnCreationCancelled -= OnRoomCreationCancelled;
                }

                if (shopController != null)
                    shopController.OnItemPurchased -= OnItemPurchased;

                if (sidebarController != null && roomListController != null)
                    sidebarController.OnThemeSelected -= roomListController.FilterByTheme;

                if (navigationController != null)
                {
                    navigationController.OnMenuSelected -= ShowScreen;
                    navigationController.OnSearchSubmitted -= OnSearchSubmitted;
                    navigationController.OnSettingsApplied -= OnSettingsApplied;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[MainUIController] 이벤트 해제 오류: {e.Message}");
            }
        }

        // ✅ 추가된 부분: 버튼 사운드 관련 메서드들
        #region Button Sound Handling
        
        /// <summary>
        /// UI 문서 내의 모든 버튼에 클릭 사운드 이벤트를 등록합니다.
        /// </summary>
        private void RegisterButtonSoundEvents()
        {
            if (root == null || buttonClickSound == null) return;

            // UI 문서 안의 모든 Button 타입의 요소를 찾아서 클릭 사운드 이벤트를 등록합니다.
            root.Query<Button>().ForEach(button =>
            {
                button.RegisterCallback<ClickEvent>(PlayButtonClickSound);
            });
            
            Debug.Log("[MainUIController] 모든 버튼에 클릭 사운드 이벤트 등록 완료");
        }

        /// <summary>
        /// 등록된 버튼 사운드 이벤트를 모두 해제합니다.
        /// </summary>
        private void UnregisterButtonSoundEvents()
        {
            if (root == null) return;
            
            root.Query<Button>().ForEach(button =>
            {
                button.UnregisterCallback<ClickEvent>(PlayButtonClickSound);
            });
        }
        
        /// <summary>
        /// 버튼 클릭 시 호출되어 사운드를 재생합니다.
        /// </summary>
        private void PlayButtonClickSound(ClickEvent evt)
        {
            // SFXManager를 통해 소리를 재생합니다.
            if (SFXManager.instance != null)
            {
                SFXManager.instance.PlaySFX(buttonClickSound);
            }
        }
        
        #endregion
        
        public void ShowScreen(string screenName)
        {
            if (screens == null) return;

            Debug.Log($"[MainUIController] 화면 전환: {currentScreen} -> {screenName}");

            // 모든 화면 숨기기
            foreach (var screen in screens.Values)
            {
                if (screen != null)
                {
                    screen.style.display = DisplayStyle.None;
                }
            }

            // 선택된 화면 표시
            if (screens.ContainsKey(screenName) && screens[screenName] != null)
            {
                screens[screenName].style.display = DisplayStyle.Flex;
                currentScreen = screenName;

                // 화면별 초기화
                OnScreenChanged(screenName);
            }
            else
            {
                Debug.LogWarning($"[MainUIController] {screenName} 화면을 찾을 수 없습니다!");
            }
        }

        private void OnScreenChanged(string screenName)
        {
            switch (screenName)
            {
                case "room-list":
                    roomListController?.RefreshRoomList();
                    break;
                case "room-creation":
                    roomCreationController?.ResetForm();
                    break;
                case "shop":
                    shopController?.RefreshItems();
                    break;
                case "help":
                    helpController?.ShowFirstPage();
                    break;
            }
        }

        /// <summary>
        /// 해상도에 따른 폰트 스케일 계산
        /// </summary>
        private float CalculateFontScale(string resolutionName)
        {
            return resolutionName switch
            {
                "SD (640x480)" => 0.6f,
                "HD (1280x720)" => 0.8f,
                "FHD (1920x1080)" => 1.0f,
                "WFHD (2560x1080)" => 1.15f,
                "QHD (2560x1440)" => 1.25f,
                "WQHD (3440x1440)" => 1.4f,
                "4K (3840x2160)" => 1.6f,
                _ => 1.0f
            };
        }

        /// <summary>
        /// 전체 UI에 폰트 스케일 적용
        /// </summary>
        private void ApplyFontScale(float scale)
        {
            if (root == null || Mathf.Approximately(scale, currentFontScale)) return;

            currentFontScale = scale;
            Debug.Log($"[MainUIController] 폰트 스케일 적용: {scale:F2}x");

            // 전체 UI 요소에 스케일 적용
            ApplyFontScaleToHierarchy(root, scale);
        }

        /// <summary>
        /// 계층 구조의 모든 요소에 폰트 스케일 적용
        /// </summary>
        private void ApplyFontScaleToHierarchy(VisualElement element, float scale)
        {
            if (element == null) return;

            // 텍스트 요소별 폰트 스케일 적용
            if (element is Label label)
            {
                ApplyFontScaleToLabel(label, scale);
            }
            else if (element is Button button)
            {
                var buttonLabel = button.Q<Label>();
                if (buttonLabel != null)
                {
                    ApplyFontScaleToLabel(buttonLabel, scale);
                }
            }
            else if (element is TextField textField)
            {
                ApplyFontScaleToTextField(textField, scale);
            }

            // 자식 요소 순회
            foreach (var child in element.Children())
            {
                ApplyFontScaleToHierarchy(child, scale);
            }
        }

        /// <summary>
        /// Label에 폰트 스케일 적용
        /// </summary>
        private void ApplyFontScaleToLabel(Label label, float scale)
        {
            if (label == null) return;

            // 기본 폰트 크기 정의
            Dictionary<string, float> baseFontSizes = new Dictionary<string, float>
            {
                { "game-logo", 52f },
                { "page-title", 56f },
                { "screen-title", 46f },
                { "sidebar-title", 36f },
                { "theme-name", 28f },
                { "room-title", 20f },
                { "filter-label", 24f },
                { "total-rooms", 26f },
                { "help-title", 30f },
                { "player-name", 34f },
                { "stats-title", 26f },
                { "empty-message", 28f },
                { "form-label", 22f },
                { "btn-primary", 20f },
                { "btn-secondary", 20f }
            };

            // 클래스별 폰트 크기 적용
            float baseFontSize = 22f; // 기본값
            foreach (var kvp in baseFontSizes)
            {
                if (label.ClassListContains(kvp.Key))
                {
                    baseFontSize = kvp.Value;
                    break;
                }
            }

            // 스케일 적용
            label.style.fontSize = Mathf.RoundToInt(baseFontSize * scale);
        }

        /// <summary>
        /// TextField에 폰트 스케일 적용
        /// </summary>
        private void ApplyFontScaleToTextField(TextField textField, float scale)
        {
            if (textField == null) return;

            float baseFontSize = 20f;

            // 특수한 경우 처리
            if (textField.ClassListContains("search-input"))
            {
                baseFontSize = 18f;
            }

            var textInput = textField.Q<TextElement>();
            if (textInput != null)
            {
                textInput.style.fontSize = Mathf.RoundToInt(baseFontSize * scale);
            }

            // TextField 라벨도 스케일 적용
            var label = textField.Q<Label>();
            if (label != null)
            {
                label.style.fontSize = Mathf.RoundToInt(22f * scale);
            }
        }

        // 이벤트 핸들러들
        private void OnSearchSubmitted(string query)
        {
            Debug.Log($"[MainUIController] 검색 요청: '{query}'");

            if (roomListController != null)
            {
                roomListController.SearchRooms(query);
            }

            // 검색 시 방 목록 화면으로 이동
            if (currentScreen != "room-list")
            {
                ShowScreen("room-list");
                navigationController?.SelectMenu("room-list");
            }
        }

        private void OnSignOutClicked()
        {
            if (Scripts.AuthManager.Instance != null)
            {
                Scripts.AuthManager.Instance.LogoutUser();
            }
            else
            {
                Debug.LogWarning("AuthManager 인스턴스를 찾을 수 없습니다");
            }
        }

        private async void OnRoomSelected(RoomData room)
        {
            Debug.Log($"[MainUIController] 방 선택됨: {room.roomTitle} (ID: {room.roomId}). 게임 씬으로 전환합니다.");

            if (RoomParamManager.Instance != null)
            {
                // 1. 선택된 방의 정보(ID 포함)를 RoomParamManager에 설정합니다.
                //    다음 씬의 GameLoadController가 이 ID를 사용하여 저장 파일을 찾게 됩니다.
                RoomParamManager.Instance.SetRoomData(room);

                // 2. 메인 게임 씬으로 전환합니다.
                StartCoroutine(LoadRoomScene());
            }
            else
            {
                Debug.LogError("[MainUIController] RoomParamManager 인스턴스가 없습니다!");
            }
        }

        private IEnumerator LoadRoomScene()
        {
            // 전환 애니메이션 등을 위한 짧은 대기 시간
            yield return new WaitForSeconds(0.5f);

            // 룸 씬으로 전환
            SceneManager.LoadScene("MainGameScene"); // 실제 씬 이름으로 변경 필요
        }

        private void OnRoomCreated(RoomData newRoom)
        {
            Debug.Log($"[MainUIController] 새 방 생성됨: {newRoom.roomTitle}");

            ShowScreen("room-list");
            navigationController?.SelectMenu("room-list");
            roomListController?.RefreshRoomList();
        }

        private void OnRoomCreationCancelled()
        {
            Debug.Log("[MainUIController] 방 생성 취소됨");

            ShowScreen("room-list");
            navigationController?.SelectMenu("room-list");
        }

        private void OnItemPurchased(string itemId)
        {
            Debug.Log($"[MainUIController] 아이템 구매됨: {itemId}");
            // TODO: 크레딧 차감 및 아이템 지급
        }

        private void OnSettingsApplied(NavigationController.SettingsData settings)
        {
            Debug.Log($"[MainUIController] 설정 적용됨: 해상도={settings.resolution}");

            // 해상도 클래스 적용 (룸 카드 크기 조정용)
            ApplyResolutionClass(settings.resolution);

            // 폰트 스케일 적용
            float fontScale = CalculateFontScale(settings.resolution);
            ApplyFontScale(fontScale);

            // 해상도 변경
            ApplyScreenResolution(settings.resolution, settings.isFullscreen);
        }

        /// <summary>
        /// 해상도 클래스 적용
        /// </summary>
        private void ApplyResolutionClass(string resolutionName)
        {
            if (root == null) return;

            // 기존 해상도 클래스 제거
            var resolutionClasses = new[]
            {
                "resolution-sd", "resolution-hd", "resolution-fhd",
                "resolution-wfhd", "resolution-qhd", "resolution-wqhd", "resolution-4k"
            };

            foreach (var cls in resolutionClasses)
            {
                root.RemoveFromClassList(cls);
            }

            // 새 해상도 클래스 추가
            string newClass = GetResolutionClass(resolutionName);
            if (!string.IsNullOrEmpty(newClass))
            {
                root.AddToClassList(newClass);
                Debug.Log($"[MainUIController] 해상도 클래스 적용: {newClass}");
            }
        }

        private string GetResolutionClass(string resolutionName)
        {
            return resolutionName switch
            {
                "SD (640x480)" => "resolution-sd",
                "HD (1280x720)" => "resolution-hd",
                "FHD (1920x1080)" => "resolution-fhd",
                "WFHD (2560x1080)" => "resolution-wfhd",
                "QHD (2560x1440)" => "resolution-qhd",
                "WQHD (3440x1440)" => "resolution-wqhd",
                "4K (3840x2160)" => "resolution-4k",
                _ => "resolution-fhd"
            };
        }

        private void ApplyScreenResolution(string resolution, bool isFullscreen)
        {
            var (width, height) = ParseResolution(resolution);
            Screen.SetResolution(width, height, isFullscreen);
            Debug.Log($"[MainUIController] 해상도 변경: {width}x{height}, 전체화면: {isFullscreen}");
        }

        private (int width, int height) ParseResolution(string resolution)
        {
            return resolution switch
            {
                "SD (640x480)" => (640, 480),
                "HD (1280x720)" => (1280, 720),
                "FHD (1920x1080)" => (1920, 1080),
                "WFHD (2560x1080)" => (2560, 1080),
                "QHD (2560x1440)" => (2560, 1440),
                "WQHD (3440x1440)" => (3440, 1440),
                "4K (3840x2160)" => (3840, 2160),
                _ => (1920, 1080)
            };
        }

        private void CleanupResources()
        {
            fontAppliedElements.Clear();
            screens?.Clear();
        }

        [ContextMenu("Check UI Setup")]
        private void CheckUISetup()
        {
            Debug.Log("=== UI Setup Check ===");
            Debug.Log($"UIDocument: {(uiDocument != null ? "✓" : "✗")}");
            Debug.Log($"Room Database: {(roomDatabase != null ? "✓" : "✗")}");
            Debug.Log($"Navigation Controller: {(navigationController != null ? "✓" : "✗")}");
            Debug.Log($"Room List Controller: {(roomListController != null ? "✓" : "✗")}");
            Debug.Log("======================");
        }
    }
}