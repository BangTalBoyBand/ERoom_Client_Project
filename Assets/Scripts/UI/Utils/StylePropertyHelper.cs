using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Utils
{
    /// <summary>
    /// Unity UI Toolkit에서 CSS 호환성 문제를 해결하기 위한 헬퍼 클래스
    /// </summary>
    public static class StylePropertyHelper
    {
        /// <summary>
        /// VisualElement에 테두리 스타일 적용 (CSS border 단축 속성 대체)
        /// </summary>
        /// <param name="element">대상 요소</param>
        /// <param name="width">테두리 두께</param>
        /// <param name="color">테두리 색상</param>
        public static void SetBorder(VisualElement element, float width, Color color)
        {
            if (element == null) return;

            element.style.borderTopWidth = width;
            element.style.borderRightWidth = width;
            element.style.borderBottomWidth = width;
            element.style.borderLeftWidth = width;

            element.style.borderTopColor = color;
            element.style.borderRightColor = color;
            element.style.borderBottomColor = color;
            element.style.borderLeftColor = color;
        }

        /// <summary>
        /// 특정 방향의 테두리만 설정
        /// </summary>
        /// <param name="element">대상 요소</param>
        /// <param name="width">테두리 두께</param>
        /// <param name="color">테두리 색상</param>
        /// <param name="direction">테두리 방향 (top, right, bottom, left)</param>
        public static void SetBorderSide(VisualElement element, float width, Color color, string direction)
        {
            if (element == null) return;

            switch (direction.ToLower())
            {
                case "top":
                    element.style.borderTopWidth = width;
                    element.style.borderTopColor = color;
                    break;
                case "right":
                    element.style.borderRightWidth = width;
                    element.style.borderRightColor = color;
                    break;
                case "bottom":
                    element.style.borderBottomWidth = width;
                    element.style.borderBottomColor = color;
                    break;
                case "left":
                    element.style.borderLeftWidth = width;
                    element.style.borderLeftColor = color;
                    break;
                default:
                    Debug.LogWarning($"[StylePropertyHelper] 알 수 없는 테두리 방향: {direction}");
                    break;
            }
        }

        /// <summary>
        /// 요소에 테두리를 제거합니다
        /// </summary>
        public static void RemoveBorder(VisualElement element)
        {
            if (element == null) return;

            element.style.borderTopWidth = 0;
            element.style.borderRightWidth = 0;
            element.style.borderBottomWidth = 0;
            element.style.borderLeftWidth = 0;
        }

        /// <summary>
        /// CSS 클래스를 통해 테두리 설정
        /// </summary>
        public static void ApplyBorderClasses(VisualElement element, bool isDefault = true, 
                                           string thickness = "", string color = "")
        {
            if (element == null) return;

            // 기본 테두리 클래스 추가
            if (isDefault) 
            {
                element.AddToClassList("border-default");
            }

            // 두께 클래스 추가
            if (!string.IsNullOrEmpty(thickness))
            {
                switch (thickness.ToLower())
                {
                    case "thin":
                        element.AddToClassList("border-thin");
                        break;
                    case "medium":
                        element.AddToClassList("border-medium");
                        break;
                    case "thick":
                        element.AddToClassList("border-thick");
                        break;
                }
            }

            // 색상 클래스 추가
            if (!string.IsNullOrEmpty(color))
            {
                switch (color.ToLower())
                {
                    case "primary":
                        element.AddToClassList("border-primary");
                        break;
                    case "secondary":
                        element.AddToClassList("border-secondary");
                        break;
                    case "accent":
                        element.AddToClassList("border-accent");
                        break;
                    case "warning":
                        element.AddToClassList("border-warning");
                        break;
                    case "error":
                        element.AddToClassList("border-error");
                        break;
                }
            }
        }
    }
}
