using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Controllers
{
    /// <summary>
    /// 상단 네비게이션 바를 제어하는 컨트롤러
    /// </summary>
    public class NavigationController : MonoBehaviour
    {
        // UI 요소
        private VisualElement root;
        private VisualElement navigationBar;
        private Dictionary<string, Button> menuButtons;
        private Label coinsLabel;
        private Button profileButton;
        private TextField searchField;

        // 상태
        private string currentMenu = "room-list";
        private int playerCoins = 1250; // 예시 값

        // 이벤트
        public event Action<string> OnMenuSelected;
        public event Action<string> OnSearchSubmitted;
        public event Action OnProfileClicked;

        // 메인 컨트롤러 참조
        private MainUIController mainController;

        /// <summary>
        /// 컨트롤러 초기화
        /// </summary>
        public void Initialize(VisualElement rootElement, MainUIController main)
        {
            root = rootElement;
            mainController = main;

            FindUIElements();
            SetupEventHandlers();
            UpdateUI();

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

            // 메뉴 버튼들 찾기
            menuButtons = new Dictionary<string, Button>();

            var profileBtn = navigationBar.Q<Button>("btn-profile");
            if (profileBtn != null) menuButtons["profile"] = profileBtn;

            var roomListBtn = navigationBar.Q<Button>("btn-room-list");
            if (roomListBtn != null) menuButtons["room-list"] = roomListBtn;

            var createBtn = navigationBar.Q<Button>("btn-create");
            if (createBtn != null) menuButtons["room-creation"] = createBtn;

            var shopBtn = navigationBar.Q<Button>("btn-shop");
            if (shopBtn != null) menuButtons["shop"] = shopBtn;

            var helpBtn = navigationBar.Q<Button>("btn-help");
            if (helpBtn != null) menuButtons["help"] = helpBtn;

            // 기타 UI 요소
            coinsLabel = navigationBar.Q<Label>("coins-amount");
            profileButton = navigationBar.Q<Button>("profile-avatar");
            searchField = navigationBar.Q<TextField>("search-field");

            // 디버그 출력
            Debug.Log($"[NavigationController] 찾은 메뉴 버튼 수: {menuButtons.Count}");
        }

        /// <summary>
        /// 이벤트 핸들러 설정
        /// </summary>
        private void SetupEventHandlers()
        {
            // 메뉴 버튼 클릭 이벤트
            foreach (var kvp in menuButtons)
            {
                var menuName = kvp.Key;
                var button = kvp.Value;

                button.clicked += () => OnMenuButtonClicked(menuName);

                // 호버 효과
                button.RegisterCallback<MouseEnterEvent>(evt => OnButtonHover(button, true));
                button.RegisterCallback<MouseLeaveEvent>(evt => OnButtonHover(button, false));
            }

            // 프로필 버튼
            if (profileButton != null)
            {
                profileButton.clicked += () =>
                {
                    Debug.Log("[NavigationController] 프로필 버튼 클릭됨");
                    OnProfileClicked?.Invoke();
                };
            }

            // 검색 필드
            if (searchField != null)
            {
                searchField.RegisterValueChangedCallback(evt =>
                {
                    if (evt.newValue.EndsWith("\n"))
                    {
                        var searchQuery = evt.newValue.TrimEnd('\n');
                        OnSearchSubmit(searchQuery);
                    }
                });

                // Enter 키 처리
                searchField.RegisterCallback<KeyDownEvent>(evt =>
                {
                    if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
                    {
                        OnSearchSubmit(searchField.value);
                        evt.StopPropagation();
                    }
                });
            }
        }

        /// <summary>
        /// 메뉴 버튼 클릭 처리
        /// </summary>
        private void OnMenuButtonClicked(string menuName)
        {
            Debug.Log($"[NavigationController] 메뉴 클릭: {menuName}");

            if (currentMenu == menuName) return;

            // 이전 메뉴 저장
            string previousMenu = currentMenu;
            currentMenu = menuName;

            // 버튼 상태 업데이트
            UpdateButtonStates(menuName);

            // 이벤트 발생
            OnMenuSelected?.Invoke(menuName);

            // 클릭 애니메이션
            if (menuButtons.ContainsKey(menuName))
            {
                PlayButtonClickAnimation(menuButtons[menuName]);
            }
        }

        /// <summary>
        /// 프로그램적으로 메뉴를 선택하는 public 메서드
        /// </summary>
        public void SelectMenu(string menuName)
        {
            if (menuButtons.ContainsKey(menuName))
            {
                // 내부 메뉴 클릭 처리 메서드 호출
                OnMenuButtonClicked(menuName);
            }
            else
            {
                Debug.LogWarning($"[NavigationController] 메뉴 '{menuName}'을 찾을 수 없습니다.");
            }
        }

        /// <summary>
        /// 버튼 상태 업데이트
        /// </summary>
        private void UpdateButtonStates(string activeMenu)
        {
            foreach (var kvp in menuButtons)
            {
                var button = kvp.Value;

                if (kvp.Key == activeMenu)
                {
                    button.AddToClassList("active");
                    button.RemoveFromClassList("inactive");
                }
                else
                {
                    button.RemoveFromClassList("active");
                    button.AddToClassList("inactive");
                }
            }
        }

        /// <summary>
        /// 검색 제출 처리
        /// </summary>
        private void OnSearchSubmit(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return;

            Debug.Log($"[NavigationController] 검색: {query}");
            OnSearchSubmitted?.Invoke(query);

            // 검색 필드 초기화
            if (searchField != null)
            {
                searchField.value = "";
                searchField.Blur();
            }
        }

        /// <summary>
        /// UI 업데이트
        /// </summary>
        private void UpdateUI()
        {
            // 코인 표시 업데이트
            UpdateCoinsDisplay();

            // 초기 버튼 상태 설정
            UpdateButtonStates(currentMenu);
        }

        /// <summary>
        /// 코인 표시 업데이트
        /// </summary>
        public void UpdateCoinsDisplay()
        {
            if (coinsLabel != null)
            {
                coinsLabel.text = FormatCoins(playerCoins);
            }
        }

        /// <summary>
        /// 코인 수 포맷팅
        /// </summary>
        private string FormatCoins(int coins)
        {
            if (coins >= 1000000)
                return $"{coins / 1000000f:F1}M";
            else if (coins >= 1000)
                return $"{coins / 1000f:F1}K";
            else
                return coins.ToString();
        }

        /// <summary>
        /// 코인 추가/차감
        /// </summary>
        public void AddCoins(int amount)
        {
            playerCoins += amount;
            UpdateCoinsDisplay();

            // 코인 변경 애니메이션
            if (coinsLabel != null)
            {
                PlayCoinChangeAnimation(amount > 0);
            }
        }

        /// <summary>
        /// 버튼 호버 효과
        /// </summary>
        private void OnButtonHover(Button button, bool isHovering)
        {
            if (isHovering)
            {
                button.style.scale = new Scale(new Vector3(1.05f, 1.05f, 1f));
            }
            else
            {
                button.style.scale = new Scale(Vector3.one);
            }
        }

        /// <summary>
        /// 버튼 클릭 애니메이션
        /// </summary>
        private void PlayButtonClickAnimation(Button button)
        {
            // 스케일 다운
            button.style.scale = new Scale(new Vector3(0.95f, 0.95f, 1f));

            // 스케일 복원
            button.schedule.Execute(() => { button.style.scale = new Scale(Vector3.one); }).StartingIn(100);
        }

        /// <summary>
        /// 코인 변경 애니메이션
        /// </summary>
        private void PlayCoinChangeAnimation(bool isIncrease)
        {
            if (coinsLabel == null) return;

            // 색상 변경
            Color animColor = isIncrease ? Color.green : Color.red;
            coinsLabel.style.color = new StyleColor(animColor);

            // 스케일 애니메이션
            coinsLabel.style.scale = new Scale(new Vector3(1.2f, 1.2f, 1f));

            // 복원
            coinsLabel.schedule.Execute(() =>
            {
                coinsLabel.style.color = StyleKeyword.Null;
                coinsLabel.style.scale = new Scale(Vector3.one);
            }).StartingIn(500);
        }

        /// <summary>
        /// 현재 선택된 메뉴 가져오기
        /// </summary>
        public string GetCurrentMenu()
        {
            return currentMenu;
        }

        /// <summary>
        /// 메뉴 활성화/비활성화
        /// </summary>
        public void SetMenuEnabled(string menuName, bool enabled)
        {
            if (menuButtons.ContainsKey(menuName))
            {
                menuButtons[menuName].SetEnabled(enabled);
            }
        }

        /// <summary>
        /// 검색 필드 포커스
        /// </summary>
        public void FocusSearchField()
        {
            searchField?.Focus();
        }
    }
}