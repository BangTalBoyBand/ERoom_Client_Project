using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Input;
using TMPro;
using UI.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Controllers
{
    /// <summary>
    /// 메인 UI 시스템 전체를 관리하는 컨트롤러 (개선된 네비게이션)
    /// </summary>
    public class MainUIController : MonoBehaviour
    {
        [Header("UI Document")] [SerializeField]
        private UIDocument uiDocument;

        [Header("데이터베이스")] [SerializeField] private RoomDatabase roomDatabase;

        [Header("TMP Font 설정")] [SerializeField]
        private TMP_FontAsset defaultTMPFont;

        [SerializeField] private float defaultFontSize = 18f;

        [Header("이모지 폰트 설정")] [SerializeField] private Font emojiFont; // 이모지용 TTF 폰트 직접 사용
        [SerializeField] private float emojiFontScale = 1.2f; // 이모지 크기 스케일

        [Header("UI 설정")] [SerializeField] private float uiScaleMultiplier = 1.0f;
        [SerializeField] private bool useEmojiImages = false; // 이모지를 이미지로 대체할지 여부

        [Header("하위 컨트롤러")] private NavigationController navigationController;
        private SidebarController sidebarController;
        private RoomListController roomListController;
        private RoomCreationController roomCreationController;
        private ShopController shopController;
        private HelpController helpController;
        private UIInputHandler inputHandler;

        // UI 상태
        private VisualElement root;
        private Dictionary<string, VisualElement> screens;
        private string currentScreen = "room-list";

        /// <summary>
        /// 현재 활성화된 화면
        /// </summary>
        public string CurrentScreen => currentScreen;

        /// <summary>
        /// 전역 TMP 폰트 (다른 컨트롤러에서 참조용)
        /// </summary>
        public static TMP_FontAsset GlobalTMPFont { get; private set; }

        /// <summary>
        /// 전역 이모지 폰트 (다른 컨트롤러에서 참조용)
        /// </summary>
        public static Font GlobalEmojiFont { get; private set; }

        /// <summary>
        /// 이모지 이미지 사용 여부
        /// </summary>
        public static bool UseEmojiImages { get; private set; }

        private void Awake()
        {
            // UI Document 확인
            if (uiDocument == null)
            {
                uiDocument = GetComponent<UIDocument>();
            }

            // 전역 폰트 설정
            if (defaultTMPFont != null)
            {
                GlobalTMPFont = defaultTMPFont;
            }

            // 이모지 폰트 설정 (없으면 리소스에서 로드)
            if (emojiFont == null)
            {
                emojiFont = Resources.Load<Font>("Fonts/NotoColorEmoji");
            }

            if (emojiFont != null)
            {
                GlobalEmojiFont = emojiFont;
            }

            UseEmojiImages = useEmojiImages;

            // 하위 컨트롤러 생성
            CreateControllers();
        }

        private void OnEnable()
        {
            // UI 초기화
            InitializeUI();

            // 이벤트 등록
            RegisterEvents();
        }

        private void OnDisable()
        {
            // 이벤트 해제
            UnregisterEvents();
        }

        private void Start()
        {
            // 디버깅 정보 출력
            Debug.Log($"[MainUIController] Root Element: {root != null}");
            Debug.Log($"[MainUIController] Room Database: {roomDatabase != null}");
            if (roomDatabase != null)
            {
                Debug.Log($"[MainUIController] Total Rooms: {roomDatabase.GetAllRooms().Count}");
            }
        }

        /// <summary>
        /// 하위 컨트롤러 생성
        /// </summary>
        private void CreateControllers()
        {
            // 기존 컴포넌트가 있는지 확인하고 없으면 추가
            navigationController =
                GetComponent<NavigationController>() ?? gameObject.AddComponent<NavigationController>();
            sidebarController = GetComponent<SidebarController>() ?? gameObject.AddComponent<SidebarController>();
            roomListController = GetComponent<RoomListController>() ?? gameObject.AddComponent<RoomListController>();
            roomCreationController = GetComponent<RoomCreationController>() ??
                                     gameObject.AddComponent<RoomCreationController>();
            shopController = GetComponent<ShopController>() ?? gameObject.AddComponent<ShopController>();
            helpController = GetComponent<HelpController>() ?? gameObject.AddComponent<HelpController>();
            inputHandler = GetComponent<UIInputHandler>() ?? gameObject.AddComponent<UIInputHandler>();
        }

        /// <summary>
        /// UI 초기화
        /// </summary>
        private void InitializeUI()
        {
            if (uiDocument == null || uiDocument.rootVisualElement == null)
            {
                Debug.LogError("[MainUIController] UIDocument가 설정되지 않았습니다!");
                return;
            }

            root = uiDocument.rootVisualElement;

            // 이모지 지원 설정
            SetupEmojiSupport();

            // TMP 폰트 적용 (이모지는 별도 처리)
            ApplyFontsToAllElements();

            // 반응형 스케일 적용
            ApplyResponsiveScale();

            // 화면 요소 찾기
            FindScreenElements();

            // 하위 컨트롤러 초기화
            InitializeControllers();

            // 초기 화면 설정 (플레이 화면)
            ShowScreen("room-list");

            Debug.Log("[MainUIController] UI 초기화 완료");
        }

        /// <summary>
        /// UI Toolkit에서 이모지를 올바르게 표시하기 위한 설정
        /// </summary>
        private void SetupEmojiSupport()
        {
            // 이모지를 사용하는 특정 클래스들에 스타일 적용
            ApplyEmojiStyleToAllLabels();

            Debug.Log("[MainUIController] 이모지 지원 설정 완료");
        }

        /// <summary>
        /// 모든 이모지 레이블에 스타일 적용
        /// </summary>
        private void ApplyEmojiStyleToAllLabels()
        {
            // 이모지를 주로 사용하는 클래스들
            string[] emojiClasses = new[]
            {
                "theme-icon", "stat-icon", "empty-icon",
                "room-thumbnail-icon", "search-icon",
                "game-logo", "sidebar-title", "page-title",
                "help-title", "screen-title"
            };

            foreach (var className in emojiClasses)
            {
                root.Query<Label>(className: className).ForEach(label => { ApplyEmojiFont(label); });
            }

            // 모든 레이블 검사하여 이모지 포함된 것에 폰트 적용
            root.Query<Label>().ForEach(label =>
            {
                if (ContainsEmoji(label.text))
                {
                    ApplyEmojiFont(label);
                }
            });
        }

        /// <summary>
        /// 개별 레이블에 이모지 폰트 적용
        /// </summary>
        private void ApplyEmojiFont(Label label)
        {
            if (label == null || emojiFont == null) return;

            label.style.unityFont = emojiFont;
            label.style.unityFontStyleAndWeight = FontStyle.Normal;
            label.style.fontSize = label.style.fontSize.value.value * emojiFontScale;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.style.unityTextOutlineWidth = 0;
            label.style.textOverflow = TextOverflow.Clip;
        }

        /// <summary>
        /// 모든 UI 요소에 폰트 적용 (이모지와 일반 텍스트 분리)
        /// </summary>
        private void ApplyFontsToAllElements()
        {
            if (defaultTMPFont == null)
            {
                Debug.LogWarning("[MainUIController] TMP Font Asset이 할당되지 않았습니다!");
                return;
            }

            // 모든 TextElement에 폰트 적용
            ApplyFontToElement(root);

            Debug.Log($"[MainUIController] 폰트 적용 완료: {defaultTMPFont.name}");
        }

        /// <summary>
        /// 재귀적으로 모든 텍스트 요소에 폰트 적용
        /// </summary>
        private void ApplyFontToElement(VisualElement element)
        {
            if (element == null) return;

            // Label인 경우
            if (element is Label label)
            {
                ApplyFontToLabel(label);
            }
            // TextField인 경우
            else if (element is TextField textField)
            {
                // TextField의 라벨
                var textFieldLabel = textField.Q<Label>();
                if (textFieldLabel != null)
                {
                    ApplyFontToLabel(textFieldLabel);
                }

                // TextField의 입력 영역
                var textInput = textField.Q<TextElement>();
                if (textInput != null)
                {
                    ApplyFontToTextElement(textInput);
                }
            }
            // Button인 경우
            else if (element is Button button)
            {
                var buttonLabel = button.Q<Label>();
                if (buttonLabel != null)
                {
                    ApplyFontToLabel(buttonLabel);
                }
            }

            // 자식 요소들도 재귀적으로 처리
            foreach (var child in element.Children())
            {
                ApplyFontToElement(child);
            }
        }

        /// <summary>
        /// Label에 폰트 적용 (이모지 여부에 따라 다른 폰트 사용)
        /// </summary>
        private void ApplyFontToLabel(Label label)
        {
            if (label == null) return;

            // 이모지가 포함된 경우 이모지 폰트 사용
            if (ContainsEmoji(label.text))
            {
                if (emojiFont != null)
                {
                    label.style.unityFont = emojiFont;
                    label.style.fontSize = defaultFontSize * emojiFontScale;
                }
            }
            else
            {
                // 일반 텍스트는 TMP 폰트 사용
                if (defaultTMPFont != null && defaultTMPFont.sourceFontFile != null)
                {
                    label.style.unityFont = defaultTMPFont.sourceFontFile;
                }

                if (label.style.fontSize.value.value == 0)
                {
                    label.style.fontSize = defaultFontSize;
                }
            }
        }

        /// <summary>
        /// TextElement에 폰트 적용
        /// </summary>
        private void ApplyFontToTextElement(TextElement textElement)
        {
            if (textElement == null || defaultTMPFont == null) return;

            if (defaultTMPFont.sourceFontFile != null)
            {
                textElement.style.unityFont = defaultTMPFont.sourceFontFile;
            }

            if (textElement.style.fontSize.value.value == 0)
            {
                textElement.style.fontSize = defaultFontSize;
            }
        }

        /// <summary>
        /// 이모지 포함 여부 확인
        /// </summary>
        private bool ContainsEmoji(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];

                // 기본 이모지 범위 (BMP 내)
                if ((c >= 0x2600 && c <= 0x26FF) || // 기타 기호
                    (c >= 0x2700 && c <= 0x27BF) || // Dingbats
                    (c >= 0x2B50 && c <= 0x2B55)) // 별 등
                {
                    return true;
                }

                // 서로게이트 페어 확인
                if (char.IsHighSurrogate(c) && i + 1 < text.Length)
                {
                    char lowSurrogate = text[i + 1];
                    if (char.IsLowSurrogate(lowSurrogate))
                    {
                        int codePoint = char.ConvertToUtf32(c, lowSurrogate);

                        // 주요 이모지 범위만 확인 (0x1F300 ~ 0x1F9FF)
                        if (codePoint >= 0x1F300 && codePoint <= 0x1F9FF)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// 동적 요소의 이모지 처리
        /// </summary>
        public void ProcessDynamicEmojiElement(VisualElement element)
        {
            element.Query<Label>().ForEach(label =>
            {
                if (ContainsEmoji(label.text))
                {
                    ApplyEmojiFont(label);
                }
                else
                {
                    ApplyFontToLabel(label);
                }
            });
        }

        /// <summary>
        /// 반응형 스케일 적용
        /// </summary>
        private void ApplyResponsiveScale()
        {
            // 현재 해상도에 따른 스케일 계산
            float baseWidth = 1920f;
            float currentWidth = Screen.width;
            float scale = (currentWidth / baseWidth) * uiScaleMultiplier;

            // 최소/최대 스케일 제한
            scale = Mathf.Clamp(scale, 0.8f, 1.5f);

            root.transform.scale = new Vector3(scale, scale, 1f);

            Debug.Log($"[MainUIController] UI 스케일 적용: {scale:F2}x (해상도: {currentWidth}x{Screen.height})");
        }

        /// <summary>
        /// 화면 요소 찾기
        /// </summary>
        private void FindScreenElements()
        {
            screens = new Dictionary<string, VisualElement>();

            // 각 화면 찾기
            screens["room-list"] = root.Q<VisualElement>("room-list-screen");
            screens["room-creation"] = root.Q<VisualElement>("room-creation-screen");
            screens["shop"] = root.Q<VisualElement>("shop-screen");
            screens["help"] = root.Q<VisualElement>("help-screen");
            screens["profile"] = root.Q<VisualElement>("profile-screen");

            // 없는 화면은 경고
            foreach (var kvp in screens)
            {
                if (kvp.Value == null)
                {
                    Debug.LogWarning($"[MainUIController] {kvp.Key} 화면을 찾을 수 없습니다!");
                }
            }
        }

        /// <summary>
        /// 하위 컨트롤러 초기화
        /// </summary>
        private void InitializeControllers()
        {
            // 각 컨트롤러에 필요한 요소 전달
            navigationController.Initialize(root, this);
            sidebarController.Initialize(root, roomDatabase);
            roomListController.Initialize(root, roomDatabase);
            roomCreationController.Initialize(root, roomDatabase);
            shopController.Initialize(root);
            helpController.Initialize(root);

            // 컨트롤러 간 연결 설정
            sidebarController.OnThemeSelected += roomListController.FilterByTheme;
            navigationController.OnTabSelected += OnTabSelected;
            navigationController.OnSearchSubmitted += roomListController.SearchRooms;
        }

        /// <summary>
        /// 이벤트 등록
        /// </summary>
        private void RegisterEvents()
        {
            // 방 카드 클릭 이벤트
            if (roomListController != null)
                roomListController.OnRoomSelected += OnRoomSelected;

            // 방 생성 완료 이벤트
            if (roomCreationController != null)
            {
                roomCreationController.OnRoomCreated += OnRoomCreated;
                roomCreationController.OnCreationCancelled += OnRoomCreationCancelled;
            }

            // 상점 구매 이벤트
            if (shopController != null)
                shopController.OnItemPurchased += OnItemPurchased;
        }

        /// <summary>
        /// 이벤트 해제
        /// </summary>
        private void UnregisterEvents()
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
                navigationController.OnTabSelected -= OnTabSelected;
                navigationController.OnSearchSubmitted -= roomListController.SearchRooms;
            }
        }

        /// <summary>
        /// 탭 선택 처리
        /// </summary>
        private void OnTabSelected(string tabKey)
        {
            switch (tabKey)
            {
                case "play":
                    ShowScreen("room-list");
                    break;
                case "create":
                    ShowScreen("room-creation");
                    break;
            }
        }

        /// <summary>
        /// 화면 전환
        /// </summary>
        public void ShowScreen(string screenName)
        {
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

                // 새 화면에도 폰트 적용 (동적으로 생성된 요소를 위해)
                ApplyFontToElement(screens[screenName]);

                // Input Handler에 화면 변경 알림
                if (inputHandler != null)
                {
                    inputHandler.OnScreenChanged(screenName);
                }

                // 화면별 초기화
                OnScreenChanged(screenName);
            }
            else
            {
                Debug.LogWarning($"[MainUIController] {screenName} 화면을 찾을 수 없습니다!");
            }
        }

        /// <summary>
        /// 화면 변경 시 처리
        /// </summary>
        private void OnScreenChanged(string screenName)
        {
            switch (screenName)
            {
                case "room-list":
                    roomListController.RefreshRoomList();
                    // 방 카드 목록 업데이트
                    StartCoroutine(UpdateRoomCardsDelayed());
                    break;
                case "room-creation":
                    roomCreationController.ResetForm();
                    break;
                case "shop":
                    shopController.RefreshItems();
                    break;
                case "help":
                    helpController.ShowFirstPage();
                    break;
            }
        }

        /// <summary>
        /// 방 카드 업데이트 지연 처리
        /// </summary>
        private IEnumerator UpdateRoomCardsDelayed()
        {
            // UI가 완전히 렌더링될 때까지 대기
            yield return null;
            yield return null;

            if (inputHandler != null)
            {
                inputHandler.UpdateRoomCards();
            }
        }

        // 이벤트 핸들러
        private void OnRoomSelected(RoomData room)
        {
            Debug.Log($"[MainUIController] 방 선택됨: {room.roomTitle}");
            // TODO: 방 상세 정보 화면으로 전환 또는 게임 입장
        }

        private void OnRoomCreated(RoomData newRoom)
        {
            Debug.Log($"[MainUIController] 새 방 생성됨: {newRoom.roomTitle}");

            // 화면 전환
            ShowScreen("room-list");

            // 네비게이션 탭을 "플레이"로 업데이트
            if (navigationController != null)
            {
                navigationController.SelectTab("play");
            }

            // 방 목록 새로고침
            roomListController.RefreshRoomList();
        }

        private void OnRoomCreationCancelled()
        {
            Debug.Log($"[MainUIController] 방 생성 취소됨");

            // 화면 전환
            ShowScreen("room-list");

            // 네비게이션 탭을 "플레이"로 업데이트
            if (navigationController != null)
            {
                navigationController.SelectTab("play");
            }
        }

        private void OnItemPurchased(string itemId)
        {
            Debug.Log($"[MainUIController] 아이템 구매됨: {itemId}");
            // TODO: 크레딧 차감 및 아이템 지급
        }

        // 화면 크기 변경 감지
        private void Update()
        {
            // 화면 크기가 변경되었는지 확인
            if (Mathf.Abs(Screen.width - lastScreenWidth) > 1f)
            {
                ApplyResponsiveScale();
                lastScreenWidth = Screen.width;

                // 화면 크기 변경 시 폰트도 다시 적용
                ApplyFontsToAllElements();
            }
        }

        private float lastScreenWidth;

        /// <summary>
        /// 런타임에서 동적으로 생성된 요소에 폰트 적용
        /// </summary>
        public void ApplyFontToDynamicElement(VisualElement element)
        {
            if (element != null)
            {
                ApplyFontToElement(element);
                ProcessDynamicEmojiElement(element);
            }
        }

        /// <summary>
        /// TMP 폰트 설정 가져오기 (다른 컨트롤러에서 사용)
        /// </summary>
        public TMP_FontAsset GetDefaultTMPFont()
        {
            return defaultTMPFont;
        }

        /// <summary>
        /// 이모지 폰트 가져오기 (다른 컨트롤러에서 사용)
        /// </summary>
        public Font GetEmojiFont()
        {
            return emojiFont;
        }

        /// <summary>
        /// 기본 폰트 크기 가져오기
        /// </summary>
        public float GetDefaultFontSize()
        {
            return defaultFontSize;
        }

        /// <summary>
        /// UI 설정 확인 (Context Menu)
        /// </summary>
        [ContextMenu("Check UI Setup")]
        private void CheckUISetup()
        {
            Debug.Log("=== UI Setup Check ===");

            // UIDocument 확인
            if (uiDocument == null)
            {
                Debug.LogError("✗ UIDocument is null!");
            }

            // Font 확인
            if (defaultTMPFont != null)
            {
                Debug.Log($"✓ Default TMP Font: {defaultTMPFont.name}");
            }
            else
            {
                Debug.LogError("✗ Default TMP Font is null!");
            }

            // Emoji Font 확인
            if (emojiFont != null)
            {
                Debug.Log($"✓ Emoji Font: {emojiFont.name}");
            }
            else
            {
                Debug.LogError("✗ Emoji Font is null!");
            }

            // Database 확인
            if (roomDatabase != null)
            {
                Debug.Log($"✓ Room Database: {roomDatabase.name}");
                Debug.Log($"  - Rooms: {roomDatabase.GetAllRooms().Count}");
                Debug.Log($"  - Themes: {roomDatabase.GetAllThemes().Count}");
            }
            else
            {
                Debug.LogError("✗ Room Database is null!");
            }

            Debug.Log("======================");
        }
    }
}