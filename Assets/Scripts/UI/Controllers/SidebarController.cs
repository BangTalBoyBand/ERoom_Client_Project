using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UI.Components;
using UI.Data;
using UI.Utils;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Controllers
{
    /// <summary>
    /// 왼쪽 사이드바 테마 선택을 제어하는 컨트롤러 (안정성 개선)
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
            try
            {
                root = rootElement;
                roomDatabase = database;
                themeButtons = new List<ThemeButton>();

                FindUIElements();
                LoadThemes();
                CreateThemeButtons();

                Debug.Log("[SidebarController] 초기화 완료");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SidebarController] 초기화 오류: {e.Message}");
            }
        }

        /// <summary>
        /// UI 요소 찾기
        /// </summary>
        private void FindUIElements()
        {
            sidebar = root?.Q<VisualElement>("sidebar");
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
                themeContainer.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
                themeContainer.verticalScrollerVisibility = ScrollerVisibility.Hidden;
                themeContainer.mouseWheelScrollSize = 50;
            }
        }

        /// <summary>
        /// 테마 데이터 로드
        /// </summary>
        private void LoadThemes()
        {
            try
            {
                if (roomDatabase == null)
                {
                    Debug.LogError("[SidebarController] RoomDatabase가 설정되지 않았습니다!");
                    return;
                }

                themes = roomDatabase.GetAllThemes() ?? new List<ThemeData>();
                Debug.Log($"[SidebarController] 로드된 테마 수: {themes.Count}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SidebarController] 테마 로드 오류: {e.Message}");
                themes = new List<ThemeData>();
            }
        }

        /// <summary>
        /// 테마 버튼 생성
        /// </summary>
        private void CreateThemeButtons()
        {
            if (themeContainer == null) return;

            try
            {
                // 기존 버튼 제거
                themeContainer.Clear();
                ClearThemeButtons();

                // 스크롤 콘텐츠 컨테이너
                var contentContainer = new VisualElement();
                contentContainer.style.flexDirection = FlexDirection.Column;

                // "전체" 버튼 추가
                CreateAllThemesButton(contentContainer);

                // 구분선 추가
                CreateSeparator(contentContainer);

                // 테마별 버튼 생성
                float animationDelay = 0.1f;
                for (int i = 0; i < themes.Count; i++)
                {
                    var theme = themes[i];
                    if (theme != null)
                    {
                        CreateThemeButton(theme, animationDelay * (i + 1), contentContainer);
                    }
                }

                themeContainer.Add(contentContainer);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SidebarController] 테마 버튼 생성 오류: {e.Message}");
            }
        }

        private void ClearThemeButtons()
        {
            if (themeButtons != null)
            {
                foreach (var button in themeButtons)
                {
                    if (button != null)
                    {
                        button.OnThemeSelected -= OnThemeButtonClicked;
                        button.Cleanup();
                    }
                }

                themeButtons.Clear();
            }
        }

        private void CreateSeparator(VisualElement container)
        {
            var separator = new VisualElement();
            separator.AddToClassList("theme-separator");
            separator.style.height = 1;
            separator.style.backgroundColor = new Color(0.54f, 0.71f, 0.69f, 0.2f);
            separator.style.marginTop = 10;
            separator.style.marginBottom = 10;
            container.Add(separator);
        }

        /// <summary>
        /// "전체" 버튼 생성 (이모지 제거)
        /// </summary>
        private void CreateAllThemesButton(VisualElement container)
        {
            try
            {
                var allButton = new ThemeButton();
                allButton.SetParentController(this);

                // 전체 테마 데이터 (이모지 제거)
                var allTheme = new ThemeData
                {
                    themeId = "all",
                    themeName = "전체",
                    iconEmoji = "", // 이모지 제거
                    primaryColor = new Color(0f, 0.831f, 1f) // Cyan
                };

                allButton.SetThemeData(allTheme);
                allButton.IsSelected = true; // 기본 선택
                allButton.OnThemeSelected += OnThemeButtonClicked;

                container.Add(allButton);
                themeButtons.Add(allButton);

                // 안정적인 진입 애니메이션
                StartCoroutine(SafeEnterAnimation(allButton, 0.05f));
            }
            catch (Exception e)
            {
                Debug.LogError($"[SidebarController] 전체 버튼 생성 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 개별 테마 버튼 생성 (이모지 제거)
        /// </summary>
        private void CreateThemeButton(ThemeData theme, float animationDelay, VisualElement container)
        {
            if (theme == null) return;

            try
            {
                var button = new ThemeButton();
                button.SetParentController(this);

                // 이모지 제거
                var cleanTheme = new ThemeData
                {
                    themeId = theme.themeId,
                    themeName = theme.themeName,
                    themeDescription = theme.themeDescription,
                    iconEmoji = "", // 이모지 제거
                    primaryColor = theme.primaryColor,
                    secondaryColor = theme.secondaryColor,
                    category = theme.category,
                    isActive = theme.isActive
                };

                button.SetThemeData(cleanTheme);
                button.OnThemeSelected += OnThemeButtonClicked;

                container.Add(button);
                themeButtons.Add(button);

                // 안정적인 진입 애니메이션
                StartCoroutine(SafeEnterAnimation(button, animationDelay));
            }
            catch (Exception e)
            {
                Debug.LogError($"[SidebarController] 테마 버튼 생성 오류 ({theme.themeName}): {e.Message}");
            }
        }

        /// <summary>
        /// 안전한 진입 애니메이션 (위치 재조정 문제 해결)
        /// </summary>
        private IEnumerator SafeEnterAnimation(VisualElement element, float delay)
        {
            if (element == null) yield break;

            // 초기 상태 설정
            element.style.opacity = 0;
            element.style.translate = new Translate(-20, 0);

            // 지연 시간 대기
            if (delay > 0)
            {
                yield return new WaitForSeconds(delay);
            }

            // 요소가 여전히 존재하는지 확인
            if (element.parent == null) yield break;

            // 애니메이션 적용
            element.style.opacity = 1;
            element.style.translate = new Translate(0, 0);

            // 위치 고정을 위한 추가 프레임 대기
            yield return null;
            yield return null;

            // 최종 위치 확정
            element.style.translate = new Translate(0, 0);
        }

        /// <summary>
        /// 테마 버튼 클릭 처리
        /// </summary>
        private void OnThemeButtonClicked(ThemeData theme)
        {
            if (theme == null) return;

            try
            {
                Debug.Log($"[SidebarController] 테마 선택: {theme.themeName}");

                // 다른 버튼들의 선택 해제
                foreach (var button in themeButtons)
                {
                    if (button?.Theme != null)
                    {
                        button.IsSelected = (button.Theme.themeId == theme.themeId);
                    }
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
            }
            catch (Exception e)
            {
                Debug.LogError($"[SidebarController] 테마 버튼 클릭 처리 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 특정 테마 선택
        /// </summary>
        public void SelectTheme(string themeName)
        {
            try
            {
                ThemeButton targetButton = null;

                if (string.IsNullOrEmpty(themeName))
                {
                    // "전체" 선택
                    targetButton = themeButtons?.FirstOrDefault(b => b.Theme?.themeId == "all");
                }
                else
                {
                    // 특정 테마 선택
                    targetButton = themeButtons?.FirstOrDefault(b => b.Theme?.themeName == themeName);
                }

                if (targetButton?.Theme != null)
                {
                    OnThemeButtonClicked(targetButton.Theme);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[SidebarController] 테마 선택 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 테마별 방 개수 표시 업데이트
        /// </summary>
        public void UpdateRoomCounts()
        {
            if (roomDatabase == null || themeButtons == null) return;

            try
            {
                foreach (var button in themeButtons)
                {
                    if (button?.Theme == null) continue;

                    int roomCount = 0;

                    if (button.Theme.themeId == "all")
                    {
                        roomCount = roomDatabase.GetAllRooms()?.Count ?? 0;
                    }
                    else
                    {
                        roomCount = roomDatabase.GetRoomsByTheme(button.Theme.themeName)?.Count ?? 0;
                    }

                    // 방 개수를 버튼에 표시
                    button.SetTooltip($"{button.Theme.themeName} ({roomCount}개)");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[SidebarController] 방 개수 업데이트 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 사이드바 표시/숨기기
        /// </summary>
        public void SetSidebarVisible(bool visible)
        {
            if (sidebar == null) return;

            try
            {
                if (visible)
                {
                    sidebar.style.display = DisplayStyle.Flex;
                    sidebar.style.opacity = 0;
                    StartCoroutine(UIAnimationHelper.FadeIn(sidebar, 0.05f));
                }
                else
                {
                    StartCoroutine(FadeOutAndHide());
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[SidebarController] 사이드바 표시/숨기기 오류: {e.Message}");
            }
        }

        private IEnumerator FadeOutAndHide()
        {
            yield return StartCoroutine(UIAnimationHelper.FadeOut(sidebar, 0f, 0.3f));
            sidebar.style.display = DisplayStyle.None;
        }

        /// <summary>
        /// 사이드바 접기/펼치기
        /// </summary>
        public void ToggleSidebarCollapse()
        {
            if (sidebar == null) return;

            try
            {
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
            catch (Exception e)
            {
                Debug.LogError($"[SidebarController] 사이드바 토글 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 테마 필터 초기화
        /// </summary>
        public void ResetFilter()
        {
            SelectTheme(null);
        }

        /// <summary>
        /// 사이드바 너비 설정
        /// </summary>
        public void SetSidebarWidth(float width)
        {
            if (sidebar != null)
            {
                sidebar.style.width = width;
            }
        }

        /// <summary>
        /// 컴팩트 모드 토글
        /// </summary>
        public void SetCompactMode(bool isCompact)
        {
            if (sidebar == null) return;

            try
            {
                if (isCompact)
                {
                    sidebar.AddToClassList("compact-mode");

                    if (themeContainer != null)
                    {
                        themeContainer.AddToClassList("theme-container-horizontal");
                    }

                    foreach (var button in themeButtons)
                    {
                        button?.AddToClassList("theme-button-compact");
                    }
                }
                else
                {
                    sidebar.RemoveFromClassList("compact-mode");

                    if (themeContainer != null)
                    {
                        themeContainer.RemoveFromClassList("theme-container-horizontal");
                    }

                    foreach (var button in themeButtons)
                    {
                        button?.RemoveFromClassList("theme-button-compact");
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[SidebarController] 컴팩트 모드 설정 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 테마 버튼들에 진입 애니메이션 일괄 적용
        /// </summary>
        public void PlayEnterAnimations()
        {
            if (themeButtons == null) return;

            try
            {
                for (int i = 0; i < themeButtons.Count; i++)
                {
                    var button = themeButtons[i];
                    if (button != null)
                    {
                        float delay = i * 0.05f;
                        StartCoroutine(SafeEnterAnimation(button, delay));
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[SidebarController] 진입 애니메이션 재생 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 사이드바 테마 새로고침
        /// </summary>
        public void RefreshThemes()
        {
            try
            {
                Debug.Log("[SidebarController] 테마 목록 새로고침");

                LoadThemes();
                CreateThemeButtons();
                UpdateRoomCounts();
            }
            catch (Exception e)
            {
                Debug.LogError($"[SidebarController] 테마 새로고침 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 현재 선택된 테마 버튼 가져오기
        /// </summary>
        public ThemeButton GetSelectedThemeButton()
        {
            return themeButtons?.FirstOrDefault(b => b?.IsSelected == true);
        }

        /// <summary>
        /// 모든 테마 버튼 가져오기
        /// </summary>
        public List<ThemeButton> GetAllThemeButtons()
        {
            return new List<ThemeButton>(themeButtons ?? new List<ThemeButton>());
        }

        /// <summary>
        /// 특정 테마 버튼 찾기
        /// </summary>
        public ThemeButton FindThemeButton(string themeId)
        {
            return themeButtons?.FirstOrDefault(b => b.Theme?.themeId == themeId);
        }

        /// <summary>
        /// 사이드바 상태 정보 가져오기
        /// </summary>
        public bool IsSidebarVisible()
        {
            return sidebar != null && sidebar.style.display == DisplayStyle.Flex;
        }

        public bool IsSidebarCollapsed()
        {
            return sidebar != null && sidebar.ClassListContains("collapsed");
        }

        public bool IsCompactMode()
        {
            return sidebar != null && sidebar.ClassListContains("compact-mode");
        }

        /// <summary>
        /// 컴포넌트 정리
        /// </summary>
        private void OnDestroy()
        {
            try
            {
                // 이벤트 해제
                ClearThemeButtons();

                // 코루틴 정리
                StopAllCoroutines();
            }
            catch (Exception e)
            {
                Debug.LogError($"[SidebarController] 정리 오류: {e.Message}");
            }
        }
    }

    /// <summary>
    /// ThemeButton 컨트롤러 인터페이스
    /// </summary>
    public interface IThemeButtonController
    {
        void SetParentController(MonoBehaviour controller);
    }
}