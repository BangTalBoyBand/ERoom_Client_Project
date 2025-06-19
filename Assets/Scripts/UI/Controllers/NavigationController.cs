using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Controllers
{
    /// <summary>
    /// 네비게이션 바 컨트롤러 (리디자인된 UI)
    /// </summary>
    public class NavigationController : MonoBehaviour
    {
        // UI 요소
        private VisualElement root;
        private VisualElement navigationBar;

        // 왼쪽 섹션
        private Label gameLogoLabel;
        private Button helpButton;

        // 중앙 섹션
        private Button playTab;
        private Button createTab;

        // 오른쪽 섹션
        private VisualElement userSection;
        private TextField searchField;
        private Button searchButton;
        private Label creditsAmountLabel;
        private Button addCreditsButton;
        private Button profileAvatar;
        private Button settingsButton;

        // 설정 팝업
        private VisualElement settingsPopupOverlay;
        private DropdownField resolutionDropdown;
        private RadioButtonGroup screenModeRadio;
        private ResolutionController resolutionController;
        private Slider mouseSensitivitySlider;
        private Slider bgmVolumeSlider;
        private Slider sfxVolumeSlider;
        private Label mouseSensitivityValue;
        private Label bgmVolumeValue;
        private Label sfxVolumeValue;

        // 검증 팝업
        private VisualElement validationPopupOverlay;
        private Label validationMessage;
        private Button validationOkButton;

        // 메인 컨트롤러 참조
        private MainUIController mainController;

        // 현재 선택된 탭
        private string currentTab = "play";

        // 크레딧 관련
        private int currentCredits = 1250;

        // 이벤트
        public event Action<string> OnTabSelected;
        public event Action<string> OnSearchSubmitted;
        public event Action OnAddCreditsClicked;
        public event Action OnProfileClicked;
        public event Action OnHelpClicked;
        public event Action OnSettingsClicked;

        /// <summary>
        /// 컨트롤러 초기화
        /// </summary>
        public void Initialize(VisualElement rootElement, MainUIController controller)
        {
            root = rootElement;
            mainController = controller;

            FindUIElements();
            SetupEventHandlers();
            UpdateCreditsDisplay();

            Debug.Log("[NavigationController] 초기화 완료");
        }

        /// <summary>
        /// UI 요소 찾기
        /// </summary>
        private void FindUIElements()
        {
            navigationBar = root.Q<VisualElement>("navigation-bar");
            if (navigationBar == null)
            {
                Debug.LogError("[NavigationController] navigation-bar를 찾을 수 없습니다!");
                return;
            }

            // 왼쪽 섹션
            gameLogoLabel = navigationBar.Q<Label>("game-logo");
            helpButton = navigationBar.Q<Button>("help-button");

            // 중앙 섹션
            playTab = navigationBar.Q<Button>("btn-play");
            createTab = navigationBar.Q<Button>("btn-create");

            // 오른쪽 섹션
            userSection = navigationBar.Q<VisualElement>("user-section");
            if (userSection != null)
            {
                searchField = userSection.Q<TextField>("search-field");
                searchButton = userSection.Q<Button>("search-button");
                creditsAmountLabel = userSection.Q<Label>("credits-amount");
                addCreditsButton = userSection.Q<Button>("add-credits-button");
                profileAvatar = userSection.Q<Button>("profile-avatar");
                settingsButton = userSection.Q<Button>("settings-button");
            }

            // 설정 팝업 요소들
            settingsPopupOverlay = root.Q<VisualElement>("settings-popup-overlay");
            if (settingsPopupOverlay != null)
            {
                resolutionDropdown = settingsPopupOverlay.Q<DropdownField>("resolution-dropdown");
                screenModeRadio = settingsPopupOverlay.Q<RadioButtonGroup>("screen-mode-radio");
                mouseSensitivitySlider = settingsPopupOverlay.Q<Slider>("mouse-sensitivity-slider");
                bgmVolumeSlider = settingsPopupOverlay.Q<Slider>("bgm-volume-slider");
                sfxVolumeSlider = settingsPopupOverlay.Q<Slider>("sfx-volume-slider");
                mouseSensitivityValue = settingsPopupOverlay.Q<Label>("mouse-sensitivity-value");
                bgmVolumeValue = settingsPopupOverlay.Q<Label>("bgm-volume-value");
                sfxVolumeValue = settingsPopupOverlay.Q<Label>("sfx-volume-value");

                var closeButton = settingsPopupOverlay.Q<Button>("settings-close-button");
                var applyButton = settingsPopupOverlay.Q<Button>("settings-apply-button");

                if (closeButton != null) closeButton.clicked += CloseSettings;
                if (applyButton != null) applyButton.clicked += ApplySettings;

                // 오버레이 클릭 시 닫기
                settingsPopupOverlay.RegisterCallback<ClickEvent>(evt =>
                {
                    if (evt.target == settingsPopupOverlay)
                    {
                        CloseSettings();
                    }
                });

                // 해상도 옵션 설정
                if (resolutionDropdown != null)
                {
                    resolutionDropdown.choices = new List<string>
                    {
                        "SD (640x480)",
                        "HD (1280x720)",
                        "FHD (1920x1080)",
                        "WFHD (2560x1080)",
                        "WQHD (2560x1440)",
                        "UHD (3840x2160)",
                        "WUHD (5120x2160)",
                        "4K (4096x2160)"
                    };
                    resolutionDropdown.value = "FHD (1920x1080)";
                }

                // 화면 모드 옵션
                if (screenModeRadio != null)
                {
                    screenModeRadio.choices = new List<string> { "전체화면", "창 모드" };
                    screenModeRadio.value = 0;
                }

                // 슬라이더 이벤트
                if (mouseSensitivitySlider != null)
                {
                    mouseSensitivitySlider.RegisterValueChangedCallback(evt =>
                    {
                        if (mouseSensitivityValue != null)
                            mouseSensitivityValue.text = evt.newValue.ToString("F1");
                    });
                }

                if (bgmVolumeSlider != null)
                {
                    bgmVolumeSlider.RegisterValueChangedCallback(evt =>
                    {
                        if (bgmVolumeValue != null)
                            bgmVolumeValue.text = ((int)evt.newValue).ToString();
                    });
                }

                if (sfxVolumeSlider != null)
                {
                    sfxVolumeSlider.RegisterValueChangedCallback(evt =>
                    {
                        if (sfxVolumeValue != null)
                            sfxVolumeValue.text = ((int)evt.newValue).ToString();
                    });
                }
            }

            // 검증 팝업
            validationPopupOverlay = root.Q<VisualElement>("validation-popup-overlay");
            if (validationPopupOverlay != null)
            {
                validationMessage = validationPopupOverlay.Q<Label>("validation-message");
                validationOkButton = validationPopupOverlay.Q<Button>("validation-ok-button");

                if (validationOkButton != null)
                    validationOkButton.clicked += CloseValidationPopup;
            }
        }

        /// <summary>
        /// 이벤트 핸들러 설정
        /// </summary>
        private void SetupEventHandlers()
        {
            // 로고 클릭 시 홈으로
            if (gameLogoLabel != null)
            {
                gameLogoLabel.RegisterCallback<ClickEvent>(evt => OnTabClicked("play"));
                gameLogoLabel.style.cursor = StyleKeyword.Auto;
            }

            // 도움말 버튼
            if (helpButton != null)
            {
                helpButton.clicked += () =>
                {
                    OnHelpClicked?.Invoke();
                    mainController?.ShowScreen("help");
                };
            }

            // 탭 버튼들
            if (playTab != null)
            {
                playTab.clicked += () => OnTabClicked("play");
            }

            if (createTab != null)
            {
                createTab.clicked += () => OnTabClicked("create");
            }

            // 검색
            if (searchField != null)
            {
                searchField.RegisterCallback<KeyDownEvent>(OnSearchKeyDown);
                // 최대 글자수 제한
                searchField.maxLength = 10;

                // 입력 변경 시 검증
                searchField.RegisterValueChangedCallback(evt =>
                {
                    if (evt.newValue.Length > 10)
                    {
                        searchField.value = evt.previousValue;
                        ShowValidationPopup("10글자까지만 검색 가능합니다.");
                    }
                });
            }

            // 해상도 컨트롤러 초기화
            resolutionController = GetComponent<ResolutionController>();
            if (resolutionController == null)
            {
                resolutionController = gameObject.AddComponent<ResolutionController>();
            }
            resolutionController.Initialize(root);

            if (searchButton != null)
            {
                searchButton.clicked += OnSearchButtonClicked;
            }

            // 크레딧 추가 버튼
            if (addCreditsButton != null)
            {
                addCreditsButton.clicked += () =>
                {
                    OnAddCreditsClicked?.Invoke();
                    mainController?.ShowScreen("shop");
                };
            }

            // 프로필 아바타
            if (profileAvatar != null)
            {
                profileAvatar.clicked += () =>
                {
                    OnProfileClicked?.Invoke();
                    mainController?.ShowScreen("profile");
                };

                // 아바타 텍스트
                profileAvatar.text = "P";
            }

            // 설정 버튼
            if (settingsButton != null)
            {
                settingsButton.clicked += () =>
                {
                    OnSettingsClicked?.Invoke();
                    ShowSettings();
                };
            }
        }

        /// <summary>
        /// 탭 클릭 처리
        /// </summary>
        private void OnTabClicked(string tabKey)
        {
            Debug.Log($"[NavigationController] 탭 선택: {tabKey}");

            // 이전 선택 해제
            if (currentTab == "play" && playTab != null)
            {
                playTab.RemoveFromClassList("active");
            }
            else if (currentTab == "create" && createTab != null)
            {
                createTab.RemoveFromClassList("active");
            }

            // 새 선택
            currentTab = tabKey;
            if (tabKey == "play" && playTab != null)
            {
                playTab.AddToClassList("active");
                mainController?.ShowScreen("room-list");
            }
            else if (tabKey == "create" && createTab != null)
            {
                createTab.AddToClassList("active");
                mainController?.ShowScreen("room-creation");
            }

            // 이벤트 발생
            OnTabSelected?.Invoke(tabKey);
        }

        /// <summary>
        /// 검색 키 입력 처리
        /// </summary>
        private void OnSearchKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
            {
                PerformSearch();
            }
        }

        /// <summary>
        /// 검색 버튼 클릭
        /// </summary>
        private void OnSearchButtonClicked()
        {
            PerformSearch();
        }

        /// <summary>
        /// 검색 수행
        /// </summary>
        private void PerformSearch()
        {
            if (searchField == null) return;

            string query = searchField.value.Trim();

            // 최소 2글자 검증
            if (!string.IsNullOrWhiteSpace(query) && query.Length < 2)
            {
                ShowValidationPopup("최소 2글자 이상 입력해주세요.");
                return;
            }

            if (!string.IsNullOrWhiteSpace(query))
            {
                Debug.Log($"[NavigationController] 검색: {query}");
                OnSearchSubmitted?.Invoke(query);

                // 검색 후 플레이 화면으로 이동
                OnTabClicked("play");
            }
        }

        /// <summary>
        /// 검증 팝업 표시
        /// </summary>
        private void ShowValidationPopup(string message)
        {
            if (validationPopupOverlay == null || validationMessage == null) return;

            validationMessage.text = message;
            validationPopupOverlay.style.display = DisplayStyle.Flex;
            validationPopupOverlay.style.opacity = 0;

            validationPopupOverlay.schedule.Execute(() => { validationPopupOverlay.style.opacity = 1; }).StartingIn(10);
        }

        /// <summary>
        /// 검증 팝업 닫기
        /// </summary>
        private void CloseValidationPopup()
        {
            if (validationPopupOverlay == null) return;

            validationPopupOverlay.style.opacity = 0;

            validationPopupOverlay.schedule.Execute(() => { validationPopupOverlay.style.display = DisplayStyle.None; })
                .StartingIn(300);
        }

        /// <summary>
        /// 설정 창 표시
        /// </summary>
        private void ShowSettings()
        {
            if (settingsPopupOverlay == null) return;

            settingsPopupOverlay.style.display = DisplayStyle.Flex;
            settingsPopupOverlay.style.opacity = 0;

            settingsPopupOverlay.schedule.Execute(() => { settingsPopupOverlay.style.opacity = 1; }).StartingIn(10);
        }

        /// <summary>
        /// 설정 창 닫기
        /// </summary>
        private void CloseSettings()
        {
            if (settingsPopupOverlay == null) return;

            settingsPopupOverlay.style.opacity = 0;

            settingsPopupOverlay.schedule.Execute(() => { settingsPopupOverlay.style.display = DisplayStyle.None; })
                .StartingIn(300);
        }

        /// <summary>
        /// 설정 적용
        /// </summary>
        private void ApplySettings()
        {
            // 해상도 적용
            if (resolutionDropdown != null)
            {
                Debug.Log($"[NavigationController] 해상도 변경: {resolutionDropdown.value}");
                // TODO: 실제 해상도 변경 로직
            }

            // 화면 모드 적용
            if (screenModeRadio != null)
            {
                Debug.Log($"[NavigationController] 화면 모드: {(screenModeRadio.value == 0 ? "전체화면" : "창 모드")}");
                // TODO: 실제 화면 모드 변경 로직
            }

            // 게임 설정 적용
            if (mouseSensitivitySlider != null)
            {
                Debug.Log($"[NavigationController] 마우스 감도: {mouseSensitivitySlider.value}");
                // TODO: 실제 마우스 감도 적용
            }

            if (bgmVolumeSlider != null)
            {
                Debug.Log($"[NavigationController] 배경음악 볼륨: {bgmVolumeSlider.value}");
                // TODO: 실제 BGM 볼륨 적용
            }

            if (sfxVolumeSlider != null)
            {
                Debug.Log($"[NavigationController] 효과음 볼륨: {sfxVolumeSlider.value}");
                // TODO: 실제 SFX 볼륨 적용
            }

            // 설정 창 닫기
            CloseSettings();
        }

        /// <summary>
        /// 특정 탭 선택
        /// </summary>
        public void SelectTab(string tabKey)
        {
            OnTabClicked(tabKey);
        }

        /// <summary>
        /// 크레딧 업데이트
        /// </summary>
        public void UpdateCredits(int amount)
        {
            currentCredits = amount;
            UpdateCreditsDisplay();
        }

        /// <summary>
        /// 크레딧 추가
        /// </summary>
        public void AddCredits(int amount)
        {
            currentCredits += amount;
            UpdateCreditsDisplay();

            // 증가 애니메이션
            AnimateCreditsChange(amount);
        }

        /// <summary>
        /// 크레딧 차감
        /// </summary>
        public bool SpendCredits(int amount)
        {
            if (currentCredits >= amount)
            {
                currentCredits -= amount;
                UpdateCreditsDisplay();

                // 감소 애니메이션
                AnimateCreditsChange(-amount);
                return true;
            }

            // 잔액 부족
            ShakeCredits();
            return false;
        }

        /// <summary>
        /// 크레딧 표시 업데이트
        /// </summary>
        private void UpdateCreditsDisplay()
        {
            if (creditsAmountLabel != null)
            {
                // 숫자를 3자리마다 콤마로 구분
                string formattedCredits = string.Format("{0:N0}", currentCredits);
                creditsAmountLabel.text = formattedCredits;
            }
        }

        /// <summary>
        /// 크레딧 변경 애니메이션
        /// </summary>
        private void AnimateCreditsChange(int change)
        {
            if (creditsAmountLabel == null) return;

            // 색상 변경
            Color originalColor = creditsAmountLabel.style.color.value;
            Color changeColor = change > 0 ? new Color(0.54f, 0.71f, 0.69f) : new Color(0.71f, 0.42f, 0.42f);

            creditsAmountLabel.style.color = changeColor;
            creditsAmountLabel.style.scale = new Scale(new Vector3(1.1f, 1.1f, 1f));

            // 원래 상태로 복구
            creditsAmountLabel.schedule.Execute(() =>
            {
                creditsAmountLabel.style.color = originalColor;
                creditsAmountLabel.style.scale = new Scale(Vector3.one);
            }).StartingIn(500);
        }

        /// <summary>
        /// 크레딧 부족 시 흔들기 효과
        /// </summary>
        private void ShakeCredits()
        {
            if (creditsAmountLabel == null) return;

            // 흔들기 애니메이션
            float shakeAmount = 5f;
            var originalTranslate = creditsAmountLabel.style.translate.value;

            creditsAmountLabel.schedule.Execute(() =>
            {
                creditsAmountLabel.style.translate = new Translate(shakeAmount, 0, 0);
            }).ExecuteLater(0);

            creditsAmountLabel.schedule.Execute(() =>
            {
                creditsAmountLabel.style.translate = new Translate(-shakeAmount, 0, 0);
            }).ExecuteLater(50);

            creditsAmountLabel.schedule.Execute(() =>
            {
                creditsAmountLabel.style.translate = new Translate(shakeAmount, 0, 0);
            }).ExecuteLater(100);

            creditsAmountLabel.schedule.Execute(() => { creditsAmountLabel.style.translate = originalTranslate; })
                .ExecuteLater(150);

            // 빨간색 플래시
            creditsAmountLabel.style.color = new Color(0.71f, 0.42f, 0.42f);
            creditsAmountLabel.schedule.Execute(() =>
            {
                creditsAmountLabel.style.color = new Color(0.71f, 0.53f, 0.42f);
            }).ExecuteLater(500);
        }

        /// <summary>
        /// 검색창 초기화
        /// </summary>
        public void ClearSearch()
        {
            if (searchField != null)
            {
                searchField.value = "";
            }
        }

        /// <summary>
        /// 네비게이션 바 숨기기/표시
        /// </summary>
        public void SetNavigationVisible(bool visible)
        {
            if (navigationBar == null) return;

            if (visible)
            {
                navigationBar.style.display = DisplayStyle.Flex;
                navigationBar.style.opacity = 0;

                // 페이드인
                navigationBar.schedule.Execute(() => { navigationBar.style.opacity = 1; }).StartingIn(50);
            }
            else
            {
                // 페이드아웃
                navigationBar.style.opacity = 0;

                navigationBar.schedule.Execute(() => { navigationBar.style.display = DisplayStyle.None; })
                    .StartingIn(300);
            }
        }

        /// <summary>
        /// 현재 크레딧 가져오기
        /// </summary>
        public int GetCurrentCredits()
        {
            return currentCredits;
        }
    }
}