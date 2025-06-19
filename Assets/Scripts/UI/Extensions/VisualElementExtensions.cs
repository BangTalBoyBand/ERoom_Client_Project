using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Extensions
{
    /// <summary>
    /// VisualElement 클래스를 확장하는 유틸리티 메서드
    /// </summary>
    public static class VisualElementExtensions
    {
        /// <summary>
        /// VisualElement에 테두리를 적용합니다 (CSS border 단축 속성 대체)
        /// </summary>
        /// <param name="element">대상 요소</param>
        /// <param name="width">테두리 두께</param>
        /// <param name="color">테두리 색상</param>
        /// <returns>테두리가 적용된 요소 (메서드 체이닝용)</returns>
        public static VisualElement WithBorder(this VisualElement element, float width, Color color)
        {
            UI.Utils.StylePropertyHelper.SetBorder(element, width, color);
            return element;
        }

        /// <summary>
        /// VisualElement에 특정 방향 테두리를 적용합니다 (CSS border-{side} 단축 속성 대체)
        /// </summary>
        /// <param name="element">대상 요소</param>
        /// <param name="width">테두리 두께</param>
        /// <param name="color">테두리 색상</param>
        /// <param name="direction">테두리 방향 (top, right, bottom, left)</param>
        /// <returns>테두리가 적용된 요소 (메서드 체이닝용)</returns>
        public static VisualElement WithBorderSide(this VisualElement element, float width, Color color, string direction)
        {
            UI.Utils.StylePropertyHelper.SetBorderSide(element, width, color, direction);
            return element;
        }

        /// <summary>
        /// VisualElement에 테두리 클래스를 적용합니다
        /// </summary>
        /// <param name="element">대상 요소</param>
        /// <param name="isDefault">기본 테두리 클래스 추가 여부</param>
        /// <param name="thickness">두께 (thin, medium, thick)</param>
        /// <param name="color">색상 (primary, secondary, accent, warning, error)</param>
        /// <returns>테두리 클래스가 적용된 요소 (메서드 체이닝용)</returns>
        public static VisualElement WithBorderClass(this VisualElement element, bool isDefault = true, 
                                                 string thickness = "", string color = "")
        {
            UI.Utils.StylePropertyHelper.ApplyBorderClasses(element, isDefault, thickness, color);
            return element;
        }
    }
}
