using System;
using System.Collections;
using System.Collections.Generic;
using UI.Utils;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Controllers
{
    /// <summary>
    /// 상단 네비게이션 바를 제어하는 컨트롤러 (크레딧 전체 표시)
    /// </summary>
    public class NavigationController : MonoBehaviour
    {
        // UI 요소
        private VisualElement root;
        private VisualElement navigationBar;
        private Button playButton;
        private Button createButton;
        private Label coinsLabel;
        private Button addCoinsButton;
        private Button profileButton;
        private Button helpButton;
        private Button settingsButton;
        private TextField searchField;
        private Button searchButton;
        private Button resetButton;

        // 설정 팝업 관련
        private VisualElement settingsPopup;
        private Slider resolutionSlider;
        private Label resolutionDisplay;
        private VisualElement resolutionMarkers;
        private RadioButtonGroup screenModeGroup;
        private Slider mouseSensitivity;
        private Slider bgmVolume;
        private Slider sfxVolume;
        private Label sensitivityValue;
        private Label bgmValue;
        private Label sfxValue;

        // 상태
        private string currentTab = "room-list";
        private int playerCoins = 1250;
        private SettingsData tempSettings;
        private SettingsData currentSettings;

        // 이벤트
        public event Action<string> OnMenuSelected;
        public event Action<string> OnSearchSubmitted;
        public event Action OnProfileClicked;
        public event Action OnShopClicked;
        public event Action OnHelpClicked;
        public event Action<SettingsData> OnSettingsApplied;

        // 메인 컨트롤러 참조
        private MainUIController mainController;

        /// <summary>
        /// 설정 데이터
        /// </summary>
        public class SettingsData
        {
            public string resolution = "FHD (1920x1080)";
            public bool isFullscreen = true;
            public float mouseSensitivity = 1.0f;
            public float bgmVolume = 50f;
            public float sfxVolume = 50f;

            public SettingsData Clone()
            {
                return new SettingsData
                {
                    resolution = this.resolution,
                    isFullscreen = this.isFullscreen,
                    mouseSensitivity = this.mouseSensitivity,
                    bgmVolume = this.bgmVolume,
                    sfxVolume = this.sfxVolume
                };
            }
        }

        /// <summary>
        /// 컨트롤러 초기화
        /// </summary>
        public void Initialize(VisualElement rootElement, MainUIController main)
        {
            try
            {
                root = rootElement;
                mainController = main;

                // 현재 설정 초기화
                currentSettings = new SettingsData();

                FindUIElements();
                SetupEventHandlers();
                SetupSettingsPopup();
                UpdateUI();

                Debug.Log("[NavigationController] 초기화 완료");
            }
            catch (Exception e)
            {
                Debug.LogError($"[NavigationController] 초기화 오류: {e.Message}");
            }
        }

        /// <summary>
        /// UI 요소 찾기
        /// </summary>
        private void FindUIElements()
        {
            navigationBar = root?.Q<VisualElement>("navigation-bar");
            if (navigationBar == null)
            {
                Debug.LogError("[NavigationController] navigation-bar를 찾을 수 없습니다!");
                return;
            }

            // 플레이, 방 만들기 버튼
            playButton = navigationBar.Q<Button>("btn-play");
            createButton = navigationBar.Q<Button>("btn-create");

            // 도움말, 프로필, 설정 버튼
            helpButton = navigationBar.Q<Button>("btn-help");
            profileButton = navigationBar.Q<Button>("profile-btn");
            settingsButton = navigationBar.Q<Button>("settings-btn");

            // 코인 관련
            coinsLabel = navigationBar.Q<Label>("coins-amount");
            addCoinsButton = navigationBar.Q<Button>("add-coins-btn");

            // 검색 관련
            searchField = navigationBar.Q<TextField>("search-field");
            searchButton = navigationBar.Q<Button>("search-button");
            resetButton = navigationBar.Q<Button>("reset-button");

            // 설정 팝업
            settingsPopup = root?.Q<VisualElement>("settings-popup");
        }

        /// <summary>
        /// 이벤트 핸들러 설정
        /// </summary>
        private void SetupEventHandlers()
        {
            try
            {
                // 플레이 버튼
                if (playButton != null)
                {
                    playButton.clicked += () =>
                    {
                        SelectMenu("room-list");
                        OnMenuSelected?.Invoke("room-list");
                    };
                }

                // 방 만들기 버튼
                if (createButton != null)
                {
                    createButton.clicked += () =>
                    {
                        SelectMenu("room-creation");
                        OnMenuSelected?.Invoke("room-creation");
                    };
                }

                // 도움말 버튼
                if (helpButton != null)
                {
                    helpButton.clicked += () =>
                    {
                        Debug.Log("[NavigationController] 도움말 버튼 클릭");
                        OnHelpClicked?.Invoke();
                        OnMenuSelected?.Invoke("help");
                    };
                }

                // 프로필 버튼
                if (profileButton != null)
                {
                    profileButton.clicked += () =>
                    {
                        Debug.Log("[NavigationController] 프로필 버튼 클릭");
                        OnProfileClicked?.Invoke();
                        OnMenuSelected?.Invoke("profile");
                    };
                }

                // 코인 추가 버튼
                if (addCoinsButton != null)
                {
                    addCoinsButton.clicked += () =>
                    {
                        Debug.Log("[NavigationController] 코인 추가 버튼 클릭");
                        OnShopClicked?.Invoke();
                        OnMenuSelected?.Invoke("shop");
                    };
                }

                // 설정 버튼
                if (settingsButton != null)
                {
                    settingsButton.clicked += ShowSettingsPopup;
                }

                // 검색 관련
                SetupSearchHandlers();
            }
            catch (Exception e)
            {
                Debug.LogError($"[NavigationController] 이벤트 핸들러 설정 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 검색 핸들러 설정
        /// </summary>
        private void SetupSearchHandlers()
        {
            if (searchField != null)
            {
                // 텍스트 변경 시 길이 체크
                searchField.RegisterValueChangedCallback(evt =>
                {
                    if (evt.newValue?.Length > 20)
                    {
                        searchField.value = evt.previousValue;
                        ShowSearchLimitPopup();
                    }
                });

                // Enter 키 처리
                searchField.RegisterCallback<KeyDownEvent>(evt =>
                {
                    if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
                    {
                        OnSearchButtonClicked();
                        evt.StopPropagation();
                    }
                });
            }

            // 검색 버튼
            if (searchButton != null)
            {
                searchButton.clicked += OnSearchButtonClicked;
            }

            // 초기화 버튼
            if (resetButton != null)
            {
                resetButton.clicked += OnResetButtonClicked;
            }
        }

        /// <summary>
        /// 검색 버튼 클릭
        /// </summary>
        private void OnSearchButtonClicked()
        {
            if (searchField == null) return;

            string query = searchField.value?.Trim() ?? "";

            if (query.Length < 1)
            {
                // 빈 검색어는 전체 목록 표시
                OnSearchSubmitted?.Invoke("");
                return;
            }

            if (query.Length > 20)
            {
                ShowSearchLimitPopup();
                return;
            }

            Debug.Log($"[NavigationController] 검색: {query}");
            OnSearchSubmitted?.Invoke(query);
        }

        /// <summary>
        /// 초기화 버튼 클릭
        /// </summary>
        private void OnResetButtonClicked()
        {
            if (searchField != null)
            {
                searchField.value = "";
            }

            Debug.Log("[NavigationController] 검색 초기화");
            OnSearchSubmitted?.Invoke("");
        }

        /// <summary>
        /// 검색 길이 제한 팝업
        /// </summary>
        private void ShowSearchLimitPopup()
        {
            var modalContainer = root?.Q<VisualElement>("modal-container");
            if (modalContainer == null) return;

            try
            {
                modalContainer.Clear();
                modalContainer.style.display = DisplayStyle.Flex;

                var modal = new VisualElement();
                modal.AddToClassList("modal-content");
                modal.style.width = 400;
                modal.style.paddingTop = 30;
                modal.style.paddingBottom = 30;
                modal.style.paddingLeft = 30;
                modal.style.paddingRight = 30;

                var message = new Label("검색어는 20글자까지만 입력 가능합니다.");
                message.AddToClassList("modal-text");
                modal.Add(message);

                var okButton = new Button(() => { StartCoroutine(HideModalWithAnimation(modalContainer)); });
                okButton.text = "확인";
                okButton.AddToClassList("btn-primary");
                modal.Add(okButton);

                modalContainer.Add(modal);

                // 모달 페이드인 애니메이션
                StartCoroutine(UIAnimationHelper.FadeIn(modalContainer));
            }
            catch (Exception e)
            {
                Debug.LogError($"[NavigationController] 검색 제한 팝업 오류: {e.Message}");
            }
        }

        private IEnumerator HideModalWithAnimation(VisualElement modalContainer)
        {
            yield return StartCoroutine(UIAnimationHelper.FadeOut(modalContainer, 0f, 0.2f));
            modalContainer.style.display = DisplayStyle.None;
        }

        /// <summary>
        /// 설정 팝업 설정
        /// </summary>
        private void SetupSettingsPopup()
        {
            if (settingsPopup == null) return;

            try
            {
                // UI 요소 찾기
                resolutionSlider = settingsPopup.Q<Slider>("resolution-slider");
                resolutionDisplay = settingsPopup.Q<Label>("resolution-display");
                resolutionMarkers = settingsPopup.Q<VisualElement>("resolution-markers");
                screenModeGroup = settingsPopup.Q<RadioButtonGroup>("screen-mode-group");
                mouseSensitivity = settingsPopup.Q<Slider>("mouse-sensitivity");
                bgmVolume = settingsPopup.Q<Slider>("bgm-volume");
                sfxVolume = settingsPopup.Q<Slider>("sfx-volume");
                sensitivityValue = settingsPopup.Q<Label>("sensitivity-value");
                bgmValue = settingsPopup.Q<Label>("bgm-value");
                sfxValue = settingsPopup.Q<Label>("sfx-value");

                SetupResolutionSlider();
                SetupScreenModeGroup();
                SetupVolumeSliders();
                SetupSettingsButtons();

                // 해상도 슬라이더 라벨 숨기기
                HideSliderLabel(resolutionSlider);
            }
            catch (Exception e)
            {
                Debug.LogError($"[NavigationController] 설정 팝업 설정 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 슬라이더 라벨 숨기기
        /// </summary>
        private void HideSliderLabel(Slider slider)
        {
            if (slider == null) return;

            var label = slider.Q<Label>();
            if (label != null)
            {
                label.style.display = DisplayStyle.None;
            }
        }

        private void SetupResolutionSlider()
        {
            if (resolutionSlider == null) return;

            var resolutions = new string[]
            {
                "SD (640x480)",
                "HD (1280x720)",
                "FHD (1920x1080)",
                "WFHD (2560x1080)",
                "QHD (2560x1440)",
                "WQHD (3440x1440)",
                "4K (3840x2160)"
            };

            resolutionSlider.RegisterValueChangedCallback(evt =>
            {
                int snapValue = Mathf.RoundToInt(evt.newValue);
                resolutionSlider.SetValueWithoutNotify(snapValue);

                if (resolutionDisplay != null && snapValue >= 0 && snapValue < resolutions.Length)
                {
                    resolutionDisplay.text = resolutions[snapValue];

                    if (tempSettings != null)
                    {
                        tempSettings.resolution = resolutions[snapValue];
                    }
                }
            });

            // 초기값 설정
            int currentIndex = Array.IndexOf(resolutions, currentSettings.resolution);
            if (currentIndex >= 0)
            {
                resolutionSlider.value = currentIndex;
            }
            else
            {
                resolutionSlider.value = 2; // FHD
            }
        }

        private void SetupScreenModeGroup()
        {
            if (screenModeGroup == null) return;

            var screenModeChoices = new List<string> { "전체화면", "창 모드" };
            screenModeGroup.choices = screenModeChoices;
            screenModeGroup.value = currentSettings.isFullscreen ? 0 : 1;

            screenModeGroup.RegisterValueChangedCallback(evt =>
            {
                if (tempSettings != null)
                {
                    tempSettings.isFullscreen = evt.newValue == 0;
                }
            });

            // 라벨 색상 개선
            var radioButtons = screenModeGroup.Query<RadioButton>().ToList();
            foreach (var radioButton in radioButtons)
            {
                var label = radioButton.Q<Label>();
                if (label != null)
                {
                    label.style.color = new StyleColor(new Color(0.9f, 0.9f, 0.9f)); // 밝은 회색
                }
            }
        }

        private void SetupVolumeSliders()
        {
            // 마우스 감도 슬라이더
            if (mouseSensitivity != null)
            {
                mouseSensitivity.value = currentSettings.mouseSensitivity;
                mouseSensitivity.RegisterValueChangedCallback(evt =>
                {
                    if (sensitivityValue != null)
                        sensitivityValue.text = evt.newValue.ToString("F1");

                    if (tempSettings != null)
                        tempSettings.mouseSensitivity = evt.newValue;
                });
            }

            // BGM 볼륨 슬라이더
            if (bgmVolume != null)
            {
                bgmVolume.value = currentSettings.bgmVolume;
                bgmVolume.RegisterValueChangedCallback(evt =>
                {
                    if (bgmValue != null)
                        bgmValue.text = $"{(int)evt.newValue}%";

                    if (tempSettings != null)
                        tempSettings.bgmVolume = evt.newValue;
                });
            }

            // SFX 볼륨 슬라이더
            if (sfxVolume != null)
            {
                sfxVolume.value = currentSettings.sfxVolume;
                sfxVolume.RegisterValueChangedCallback(evt =>
                {
                    if (sfxValue != null)
                        sfxValue.text = $"{(int)evt.newValue}%";

                    if (tempSettings != null)
                        tempSettings.sfxVolume = evt.newValue;
                });
            }
        }

        private void SetupSettingsButtons()
        {
            // 적용 버튼
            var applyButton = settingsPopup?.Q<Button>("apply-settings");
            if (applyButton != null)
            {
                applyButton.clicked += ApplySettings;
            }

            // 닫기 버튼
            var closeButton = settingsPopup?.Q<Button>("close-settings");
            if (closeButton != null)
            {
                closeButton.clicked += HideSettingsPopup;
            }
        }

        /// <summary>
        /// 설정 팝업 표시
        /// </summary>
        private void ShowSettingsPopup()
        {
            if (settingsPopup == null) return;

            try
            {
                // 임시 설정을 현재 설정으로 초기화
                tempSettings = currentSettings.Clone();

                // UI 값 업데이트
                UpdateSettingsUI();

                settingsPopup.style.display = DisplayStyle.Flex;

                // 애니메이션 헬퍼 사용
                StartCoroutine(UIAnimationHelper.FadeIn(settingsPopup, 0.01f));
            }
            catch (Exception e)
            {
                Debug.LogError($"[NavigationController] 설정 팝업 표시 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 설정 UI 업데이트
        /// </summary>
        private void UpdateSettingsUI()
        {
            if (tempSettings == null) return;

            try
            {
                // 해상도
                if (resolutionSlider != null && resolutionDisplay != null)
                {
                    var resolutions = new string[]
                    {
                        "SD (640x480)",
                        "HD (1280x720)",
                        "FHD (1920x1080)",
                        "WFHD (2560x1080)",
                        "QHD (2560x1440)",
                        "WQHD (3440x1440)",
                        "4K (3840x2160)"
                    };

                    int index = Array.IndexOf(resolutions, tempSettings.resolution);
                    if (index >= 0)
                    {
                        resolutionSlider.value = index;
                        resolutionDisplay.text = tempSettings.resolution;
                    }
                }

                // 화면 모드
                if (screenModeGroup != null)
                {
                    screenModeGroup.value = tempSettings.isFullscreen ? 0 : 1;
                }

                // 슬라이더 값들
                UpdateSliderValues();
            }
            catch (Exception e)
            {
                Debug.LogError($"[NavigationController] 설정 UI 업데이트 오류: {e.Message}");
            }
        }

        private void UpdateSliderValues()
        {
            if (mouseSensitivity != null)
            {
                mouseSensitivity.value = tempSettings.mouseSensitivity;
                if (sensitivityValue != null)
                    sensitivityValue.text = tempSettings.mouseSensitivity.ToString("F1");
            }

            if (bgmVolume != null)
            {
                bgmVolume.value = tempSettings.bgmVolume;
                if (bgmValue != null)
                    bgmValue.text = $"{(int)tempSettings.bgmVolume}%";
            }

            if (sfxVolume != null)
            {
                sfxVolume.value = tempSettings.sfxVolume;
                if (sfxValue != null)
                    sfxValue.text = $"{(int)tempSettings.sfxVolume}%";
            }
        }

        /// <summary>
        /// 설정 팝업 숨기기
        /// </summary>
        private void HideSettingsPopup()
        {
            if (settingsPopup != null)
            {
                StartCoroutine(HideSettingsWithAnimation());
            }
        }

        private IEnumerator HideSettingsWithAnimation()
        {
            yield return StartCoroutine(UIAnimationHelper.FadeOut(settingsPopup, 0f, 0.3f));
            settingsPopup.style.display = DisplayStyle.None;
        }

        /// <summary>
        /// 설정 적용
        /// </summary>
        private void ApplySettings()
        {
            if (tempSettings == null) return;

            try
            {
                // 현재 설정을 임시 설정으로 업데이트
                currentSettings = tempSettings.Clone();

                Debug.Log(
                    $"[NavigationController] 설정 적용됨: 해상도={currentSettings.resolution}");

                // 이벤트 발생
                OnSettingsApplied?.Invoke(currentSettings);

                HideSettingsPopup();
            }
            catch (Exception e)
            {
                Debug.LogError($"[NavigationController] 설정 적용 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 메뉴 선택
        /// </summary>
        public void SelectMenu(string menuName)
        {
            currentTab = menuName;
            UpdateMenuStates();
        }

        /// <summary>
        /// 메뉴 상태 업데이트
        /// </summary>
        private void UpdateMenuStates()
        {
            // 플레이 버튼
            if (playButton != null)
            {
                if (currentTab == "room-list")
                {
                    playButton.AddToClassList("active");
                }
                else
                {
                    playButton.RemoveFromClassList("active");
                }
            }

            // 방 만들기 버튼
            if (createButton != null)
            {
                if (currentTab == "room-creation")
                {
                    createButton.AddToClassList("active");
                }
                else
                {
                    createButton.RemoveFromClassList("active");
                }
            }
        }

        /// <summary>
        /// UI 업데이트
        /// </summary>
        private void UpdateUI()
        {
            UpdateCoinsDisplay();
            UpdateMenuStates();
        }

        /// <summary>
        /// 코인 표시 업데이트 - 전체 숫자 표시
        /// </summary>
        public void UpdateCoinsDisplay()
        {
            if (coinsLabel != null)
            {
                coinsLabel.text = FormatCoins(playerCoins);
            }
        }

        /// <summary>
        /// 코인 수 포맷팅 - K, M 사용하지 않고 전체 표시
        /// </summary>
        private string FormatCoins(int coins)
        {
            return coins.ToString("#,##0");
        }

        /// <summary>
        /// 코인 추가/차감
        /// </summary>
        public void AddCoins(int amount)
        {
            playerCoins += amount;
            UpdateCoinsDisplay();

            if (coinsLabel != null && amount != 0)
            {
                PlayCoinChangeAnimation(amount > 0);
            }
        }

        /// <summary>
        /// 코인 변경 애니메이션
        /// </summary>
        private void PlayCoinChangeAnimation(bool isIncrease)
        {
            if (coinsLabel == null) return;

            StartCoroutine(CoinChangeAnimationCoroutine(isIncrease));
        }

        private IEnumerator CoinChangeAnimationCoroutine(bool isIncrease)
        {
            // 색상 변경
            Color animColor = isIncrease ? Color.green : Color.red;
            coinsLabel.style.color = new StyleColor(animColor);

            // 스케일 애니메이션
            var fromScale = Vector3.one;
            var toScale = new Vector3(1.2f, 1.2f, 1f);

            yield return StartCoroutine(UIAnimationHelper.ScaleAnimation(coinsLabel, fromScale, toScale, 0.25f));

            yield return new WaitForSeconds(0.25f);

            yield return StartCoroutine(UIAnimationHelper.ScaleAnimation(coinsLabel, toScale, fromScale, 0.25f));

            // 색상 복원
            coinsLabel.style.color = StyleKeyword.Null;
        }

        /// <summary>
        /// 검색 필드 포커스
        /// </summary>
        public void FocusSearchField()
        {
            searchField?.Focus();
        }

        /// <summary>
        /// 검색 필드 값 가져오기
        /// </summary>
        public string GetSearchQuery()
        {
            return searchField?.value ?? "";
        }

        /// <summary>
        /// 현재 설정 가져오기
        /// </summary>
        public SettingsData GetCurrentSettings()
        {
            return currentSettings?.Clone();
        }

        /// <summary>
        /// 설정 강제 적용
        /// </summary>
        public void ForceApplySettings(SettingsData settings)
        {
            if (settings == null) return;

            currentSettings = settings.Clone();
            tempSettings = settings.Clone();
            UpdateSettingsUI();
        }

        private void OnDestroy()
        {
            // 리소스 정리
            StopAllCoroutines();
        }
    }
}