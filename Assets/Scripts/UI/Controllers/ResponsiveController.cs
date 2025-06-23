using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Controllers
{
    /// <summary>
    /// 화면 크기에 따른 반응형 UI 처리를 담당하는 컨트롤러
    /// </summary>
    public class ResponsiveController : MonoBehaviour
    {
        private VisualElement root;
        private int lastScreenWidth;
        private int lastScreenHeight;

        public enum ScreenSize
        {
            Small, // < 1366
            HD, // 1366x768
            FHD, // 1920x1080
            QHD, // 2560x1440
            UHD4K // 3840x2160+
        }

        /// <summary>
        /// 초기화
        /// </summary>
        public void Initialize(VisualElement rootElement)
        {
            root = rootElement;
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;

            // 초기 반응형 클래스 적용
            ApplyResponsiveClasses();
        }

        /// <summary>
        /// 매 프레임 화면 크기 체크 (Update에서 호출)
        /// </summary>
        public void CheckScreenSizeChange()
        {
            if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
            {
                lastScreenWidth = Screen.width;
                lastScreenHeight = Screen.height;
                ApplyResponsiveClasses();
            }
        }

        /// <summary>
        /// 현재 화면 크기 가져오기
        /// </summary>
        private ScreenSize GetCurrentScreenSize()
        {
            int width = Screen.width;

            if (width < 1366) return ScreenSize.Small;
            if (width < 1920) return ScreenSize.HD;
            if (width < 2560) return ScreenSize.FHD;
            if (width < 3840) return ScreenSize.QHD;
            return ScreenSize.UHD4K;
        }

        /// <summary>
        /// 반응형 클래스 적용
        /// </summary>
        private void ApplyResponsiveClasses()
        {
            if (root == null) return;

            // 기존 화면 크기 클래스 제거
            RemoveScreenSizeClasses();

            // 현재 화면 크기에 맞는 클래스 추가
            ScreenSize currentSize = GetCurrentScreenSize();
            switch (currentSize)
            {
                case ScreenSize.Small:
                    root.AddToClassList("screen-small");
                    root.AddToClassList("screen-sd");
                    break;
                case ScreenSize.HD:
                    root.AddToClassList("screen-hd");
                    break;
                case ScreenSize.FHD:
                    root.AddToClassList("screen-fhd");
                    break;
                case ScreenSize.QHD:
                    root.AddToClassList("screen-qhd");
                    break;
                case ScreenSize.UHD4K:
                    root.AddToClassList("screen-4k");
                    break;
            }

            // 그리드 컬럼 수 계산 및 적용
            ApplyGridColumns();

            // High DPI 체크
            if (Screen.dpi > 200)
            {
                root.AddToClassList("high-dpi");
            }

            Debug.Log($"[ResponsiveController] 화면 크기: {Screen.width}x{Screen.height}, 적용된 클래스: {currentSize}");
        }

        /// <summary>
        /// 기존 화면 크기 클래스 제거
        /// </summary>
        private void RemoveScreenSizeClasses()
        {
            root.RemoveFromClassList("screen-small");
            root.RemoveFromClassList("screen-sd");
            root.RemoveFromClassList("screen-hd");
            root.RemoveFromClassList("screen-fhd");
            root.RemoveFromClassList("screen-qhd");
            root.RemoveFromClassList("screen-4k");

            // 그리드 클래스도 제거
            root.RemoveFromClassList("grid-1-column");
            root.RemoveFromClassList("grid-2-columns");
            root.RemoveFromClassList("grid-3-columns");
            root.RemoveFromClassList("grid-4-columns");
            root.RemoveFromClassList("grid-5-columns");
            root.RemoveFromClassList("grid-6-columns");
        }

        /// <summary>
        /// 그리드 컬럼 수 계산 및 적용
        /// </summary>
        private void ApplyGridColumns()
        {
            // 사이드바 너비를 고려한 실제 컨텐츠 영역 너비 계산
            int contentWidth = Screen.width - 240 - 70; // 사이드바 - 패딩

            // 카드 너비에 따른 컬럼 수 계산
            int columns = 4; // 기본값

            if (contentWidth < 600)
                columns = 1;
            else if (contentWidth < 900)
                columns = 2;
            else if (contentWidth < 1200)
                columns = 3;
            else if (contentWidth < 1600)
                columns = 4;
            else if (contentWidth < 2000)
                columns = 5;
            else
                columns = 6;

            root.AddToClassList($"grid-{columns}-column{(columns > 1 ? "s" : "")}");

            Debug.Log($"[ResponsiveController] 그리드 컬럼: {columns}개");
        }

        /// <summary>
        /// 특정 요소에 반응형 클래스 적용
        /// </summary>
        public void ApplyResponsiveToElement(VisualElement element, string baseClass)
        {
            if (element == null) return;

            ScreenSize currentSize = GetCurrentScreenSize();

            // 기본 클래스 적용
            element.AddToClassList(baseClass);

            // 화면 크기별 변형 클래스 적용
            switch (currentSize)
            {
                case ScreenSize.Small:
                    element.AddToClassList($"{baseClass}-small");
                    break;
                case ScreenSize.UHD4K:
                    element.AddToClassList($"{baseClass}-4k");
                    break;
            }
        }

        /// <summary>
        /// 텍스트 크기 조정
        /// </summary>
        public void AdjustTextSizes()
        {
            ScreenSize currentSize = GetCurrentScreenSize();

            // 화면 크기에 따른 텍스트 스케일
            float textScale = 1.0f;

            switch (currentSize)
            {
                case ScreenSize.Small:
                    textScale = 0.9f;
                    break;
                case ScreenSize.UHD4K:
                    textScale = 1.2f;
                    break;
            }

            // 텍스트 크기 클래스 적용
            if (textScale < 1.0f)
            {
                root.AddToClassList("text-size-small");
            }
            else if (textScale > 1.0f)
            {
                root.AddToClassList("text-size-4k");
            }
        }
    }
}