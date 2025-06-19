using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Utils
{
    /// <summary>
    /// 화면 크기에 따른 반응형 UI 동작을 제어하는 컨트롤러
    /// </summary>
    public class ResponsiveController : MonoBehaviour
    {
        [NonSerialized] public UIDocument uiDocument;

        // 메인 UI 요소
        private VisualElement root;
        private VisualElement sidebar;
        private VisualElement mainContent;
        private VisualElement roomsGrid;

        // 화면 크기 기준
        private const int MOBILE_WIDTH = 768;
        private const int TABLET_WIDTH = 1024;
        private const int SMALL_DESKTOP_WIDTH = 1366;

        // 마지막 화면 상태 저장
        private ScreenOrientation lastOrientation;
        private Vector2Int lastScreenSize = new Vector2Int(0, 0);

        private void Start()
        {
            if (uiDocument == null)
            {
                uiDocument = GetComponent<UIDocument>();
            }

            // UI Document가 초기화된 후 실행되도록 지연
            Invoke(nameof(Initialize), 0.2f);
        }

        private void Initialize()
        {
            if (uiDocument != null)
            {
                root = uiDocument.rootVisualElement;

                // 주요 UI 요소 찾기
                sidebar = root.Q<VisualElement>("sidebar");
                mainContent = root.Q<VisualElement>("main-content");
                roomsGrid = root.Q<VisualElement>("room-grid");

                // 초기 상태 적용
                ApplyResponsiveLayout();

                // 마지막 화면 상태 저장
                lastOrientation = Screen.orientation;
                lastScreenSize = new Vector2Int(Screen.width, Screen.height);

                Debug.Log("[ResponsiveController] 초기화 완료");
            }
        }

        private void Update()
        {
            // 화면 크기나 방향이 변경되었는지 확인 (Vector2Int 사용)
            Vector2Int currentSize = new Vector2Int(Screen.width, Screen.height);
            ScreenOrientation currentOrientation = Screen.orientation;

            if (currentOrientation != lastOrientation ||
                currentSize.x != lastScreenSize.x ||
                currentSize.y != lastScreenSize.y)
            {
                ApplyResponsiveLayout();

                lastOrientation = currentOrientation;
                lastScreenSize = currentSize;
                Debug.Log($"[ResponsiveController] 화면 크기 변경 감지: {currentSize.x}x{currentSize.y}");
            }
        }

        /// <summary>
        /// 현재 화면 크기에 맞는 레이아웃 적용
        /// </summary>
        private void ApplyResponsiveLayout()
        {
            if (root == null) return;

            int width = Screen.width;
            bool isMobile = width <= MOBILE_WIDTH;
            bool isTablet = width > MOBILE_WIDTH && width <= TABLET_WIDTH;
            bool isSmallDesktop = width > TABLET_WIDTH && width <= SMALL_DESKTOP_WIDTH;

            // 타입에 따른 루트 클래스 설정
            root.EnableInClassList("device-mobile", isMobile);
            root.EnableInClassList("device-tablet", isTablet);
            root.EnableInClassList("device-desktop", !isMobile && !isTablet);
            root.EnableInClassList("device-small-desktop", isSmallDesktop);

            // 레이아웃 방향 설정
            bool useVerticalLayout = isMobile || (isTablet && Screen.orientation == ScreenOrientation.Portrait);

            if (sidebar != null && mainContent != null)
            {
                // 모바일/태블릿 세로 모드에서는 세로 레이아웃 사용
                if (useVerticalLayout)
                {
                    sidebar.AddToClassList("game-sidebar-full-width");
                    mainContent.style.paddingLeft = 0;
                }
                else
                {
                    sidebar.RemoveFromClassList("game-sidebar-full-width");
                    // 화면 크기에 따른 사이드바 너비는 CSS 클래스로 처리됨
                }
            }

            // 그리드 열 수 조정
            if (roomsGrid != null)
            {
                // 기존 그리드 클래스 제거 (ClearClassList 대신 특정 클래스만 제거)
                roomsGrid.RemoveFromClassList("grid-1-column");
                roomsGrid.RemoveFromClassList("grid-2-columns");
                roomsGrid.RemoveFromClassList("grid-3-columns");
                roomsGrid.RemoveFromClassList("grid-4-columns");
                roomsGrid.RemoveFromClassList("grid-5-columns");
                roomsGrid.RemoveFromClassList("grid-6-columns");

                // rooms-grid 기본 클래스는 유지
                if (!roomsGrid.ClassListContains("rooms-grid"))
                {
                    roomsGrid.AddToClassList("rooms-grid");
                }

                // 화면 크기에 따라 적절한 그리드 클래스 적용
                if (isMobile)
                {
                    roomsGrid.AddToClassList("grid-1-column");
                }
                else if (isTablet)
                {
                    roomsGrid.AddToClassList("grid-2-columns");
                }
                else if (isSmallDesktop)
                {
                    roomsGrid.AddToClassList("grid-3-columns");
                }
                else if (width <= 1920)
                {
                    roomsGrid.AddToClassList("grid-4-columns");
                }
                else if (width <= 2560)
                {
                    roomsGrid.AddToClassList("grid-5-columns");
                }
                else
                {
                    roomsGrid.AddToClassList("grid-6-columns");
                }

                Debug.Log($"[ResponsiveController] 그리드 레이아웃 조정됨: {width}px 화면");
            }

            Debug.Log(
                $"[ResponsiveController] 반응형 레이아웃 적용됨: {Screen.width}x{Screen.height}, 모바일: {isMobile}, 태블릿: {isTablet}");
        }

        /// <summary>
        /// 수동으로 레이아웃 갱신
        /// </summary>
        public void RefreshLayout()
        {
            ApplyResponsiveLayout();
        }
    }
}