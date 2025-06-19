using System;
using System.Collections.Generic;
using System.Linq;
using UI.Components;
using UI.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Controllers
{
    /// <summary>
    /// 왼쪽 사이드바 테마 선택을 제어하는 컨트롤러 (수정됨)
    /// </summary>
    public class SidebarController : MonoBehaviour
    {
        // UI 요소
        private VisualElement root;
        private VisualElement sidebar;
        private ScrollView themeContainer;
        private Label sidebarTitle;

        // 데이터
        private RoomDatabase roomDatabase;
        private List<ThemeData> themes;
        private List<ThemeButton> themeButtons;
        private string selectedTheme = null;

        // 이벤트
        public event Action<string> OnThemeSelected;
        public event Action OnAllThemesSelected;

        /// <summary>
        /// 현재 선택된 테마
        /// </summary>
        public string SelectedTheme => selectedTheme;

        /// <summary>
        /// 컨트롤러 초기화
        /// </summary>
        public void Initialize(VisualElement rootElement, RoomDatabase database)
        {
            root = rootElement;
            roomDatabase = database;
            themeButtons = new List<ThemeButton>();

            FindUIElements();
            LoadThemes();
            CreateThemeButtons();

            Debug.Log("[SidebarController] 초기화 완료");
        }

        /// <summary>
        /// UI 요소 찾기
        /// </summary>
        private void FindUIElements()
        {
            sidebar = root.Q<VisualElement>("sidebar");
            if (sidebar == null)
            {
                Debug.LogError("[SidebarController] sidebar를 찾을 수 없습니다!");
                return;
            }

            themeContainer = sidebar.Q<ScrollView>("theme-container");
            sidebarTitle = sidebar.Q<Label>("sidebar-title");

            // 타이틀 설정
            if (sidebarTitle != null)
            {
                sidebarTitle.text = "테마 선택";
            }

            // 스크롤 설정
            if (themeContainer != null)
            {
                // 가로 스크롤 비활성화
                themeContainer.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
                // 세로 스크롤바 숨기기
                themeContainer.verticalScrollerVisibility = ScrollerVisibility.Hidden;
                // 마우스 휠 스크롤은 허용
                themeContainer.mouseWheelScrollSize = 50;
            }
        }

        /// <summary>
        /// 테마 데이터 로드
        /// </summary>
        private void LoadThemes()
        {
            if (roomDatabase == null)
            {
                Debug.LogError("[SidebarController] RoomDatabase가 설정되지 않았습니다!");
                return;
            }

            themes = roomDatabase.GetAllThemes();
            Debug.Log($"[SidebarController] 로드된 테마 수: {themes.Count}");
        }

        /// <summary>
        /// 테마 버튼 생성
        /// </summary>
        private void CreateThemeButtons()
        {
            if (themeContainer == null) return;

            // 기존 버튼 제거
            themeContainer.Clear();
            themeButtons.Clear();

            // 스크롤 콘텐츠 컨테이너
            var contentContainer = new VisualElement();
            contentContainer.style.flexDirection = FlexDirection.Column;

            // "전체" 버튼 추가
            CreateAllThemesButton(contentContainer);

            // 구분선 추가
            var separator = new VisualElement();
            separator.AddToClassList("theme-separator");
            separator.style.height = 1;
            separator.style.backgroundColor = new Color(0.54f, 0.71f, 0.69f, 0.2f);
            separator.style.marginTop = 10;
            separator.style.marginBottom = 10;
            contentContainer.Add(separator);

            // 테마별 버튼 생성
            float animationDelay = 0.1f;
            for (int i = 0; i < themes.Count; i++)
            {
                var theme = themes[i];
                CreateThemeButton(theme, animationDelay * (i + 1), contentContainer);
            }

            themeContainer.Add(contentContainer);
        }

        /// <summary>
        /// "전체" 버튼 생성
        /// </summary>
        private void CreateAllThemesButton(VisualElement container)
        {
            var allButton = new ThemeButton();

            // 전체 테마 데이터
            var allTheme = new ThemeData
            {
                themeId = "all",
                themeName = "전체",
                iconEmoji = "ALL", // 이모지 대신 텍스트
                primaryColor = new Color(0f, 0.831f, 1f) // Cyan
            };

            allButton.SetThemeData(allTheme);
            allButton.IsSelected = true; // 기본 선택
            allButton.OnThemeSelected += OnThemeButtonClicked;

            container.Add(allButton);
            themeButtons.Add(allButton);

            // 진입 애니메이션
            allButton.PlayEnterAnimation(0.05f);
        }

        /// <summary>
        /// 개별 테마 버튼 생성
        /// </summary>
        private void CreateThemeButton(ThemeData theme, float animationDelay, VisualElement container)
        {
            var button = new ThemeButton();
            button.SetThemeData(theme);
            button.OnThemeSelected += OnThemeButtonClicked;

            container.Add(button);
            themeButtons.Add(button);

            // 진입 애니메이션
            button.PlayEnterAnimation(animationDelay);
        }

        /// <summary>
        /// 테마 버튼 클릭 처리
        /// </summary>
        private void OnThemeButtonClicked(ThemeData theme)
        {
            if (theme == null) return;

            Debug.Log($"[SidebarController] 테마 선택: {theme.themeName}");

            // 다른 버튼들의 선택 해제
            foreach (var button in themeButtons)
            {
                button.IsSelected = (button.Theme?.themeId == theme.themeId);
            }

            // 선택된 테마 저장
            selectedTheme = theme.themeId == "all" ? null : theme.themeName;

            // 이벤트 발생
            if (theme.themeId == "all")
            {
                OnAllThemesSelected?.Invoke();
                OnThemeSelected?.Invoke(null);
            }
            else
            {
                OnThemeSelected?.Invoke(theme.themeName);
            }

            // 사이드바 하이라이트 효과 제거 (개별 버튼만 하이라이트)
        }

        /// <summary>
        /// 특정 테마 선택
        /// </summary>
        public void SelectTheme(string themeName)
        {
            ThemeButton targetButton = null;

            if (string.IsNullOrEmpty(themeName))
            {
                // "전체" 선택
                targetButton = themeButtons.FirstOrDefault(b => b.Theme?.themeId == "all");
            }
            else
            {
                // 특정 테마 선택
                targetButton = themeButtons.FirstOrDefault(b => b.Theme?.themeName == themeName);
            }

            if (targetButton != null && targetButton.Theme != null)
            {
                OnThemeButtonClicked(targetButton.Theme);
            }
        }

        /// <summary>
        /// 테마별 방 개수 표시 업데이트
        /// </summary>
        public void UpdateRoomCounts()
        {
            if (roomDatabase == null) return;

            foreach (var button in themeButtons)
            {
                if (button.Theme == null) continue;

                int roomCount = 0;

                if (button.Theme.themeId == "all")
                {
                    roomCount = roomDatabase.GetAllRooms().Count;
                }
                else
                {
                    roomCount = roomDatabase.GetRoomsByTheme(button.Theme.themeName).Count;
                }

                // 방 개수를 버튼에 표시 (툴팁이나 배지로)
                button.tooltip = $"{button.Theme.themeName} ({roomCount}개)";
            }
        }

        /// <summary>
        /// 사이드바 표시/숨기기
        /// </summary>
        public void SetSidebarVisible(bool visible)
        {
            if (sidebar == null) return;

            if (visible)
            {
                sidebar.style.display = DisplayStyle.Flex;
                sidebar.style.opacity = 0;

                // 페이드인 애니메이션
                sidebar.schedule.Execute(() => { sidebar.style.opacity = 1; }).StartingIn(50);
            }
            else
            {
                // 페이드아웃 애니메이션
                sidebar.style.opacity = 0;

                sidebar.schedule.Execute(() => { sidebar.style.display = DisplayStyle.None; }).StartingIn(300);
            }
        }

        /// <summary>
        /// 사이드바 접기/펼치기
        /// </summary>
        public void ToggleSidebarCollapse()
        {
            if (sidebar == null) return;

            bool isCollapsed = sidebar.ClassListContains("collapsed");

            if (isCollapsed)
            {
                sidebar.RemoveFromClassList("collapsed");
                sidebar.AddToClassList("expanded");
            }
            else
            {
                sidebar.RemoveFromClassList("expanded");
                sidebar.AddToClassList("collapsed");
            }
        }

        /// <summary>
        /// 테마 필터 초기화
        /// </summary>
        public void ResetFilter()
        {
            SelectTheme(null);
        }
    }
}