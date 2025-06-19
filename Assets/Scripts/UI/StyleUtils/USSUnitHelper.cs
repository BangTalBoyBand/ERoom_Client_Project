using UnityEngine;
using UnityEngine.UIElements;

namespace UI.StyleUtils
{
    /// <summary>
    /// Unity UI Toolkit에서 CSS 단위를 다루기 위한 유틸리티 클래스
    /// </summary>
    public static class USSUnitHelper
    {
        /// <summary>
        /// 소수점 값을 가진 픽셀 값을 안전하게 설정합니다.
        /// Unity UI Toolkit에서는 소수점 픽셀 값이 일관되게 렌더링되지 않을 수 있습니다.
        /// </summary>
        /// <param name="element">대상 요소</param>
        /// <param name="property">스타일 속성 (예: borderWidth)</param>
        /// <param name="value">설정할 값</param>
        public static void SetSafePixelValue(this VisualElement element, StyleEnum<StylePropertyName> property, float value)
        {
            if (element == null) return;

            // 픽셀 값이 1보다 작으면 1로 설정 (최소값 보장)
            int safeValue = value < 1 ? 1 : Mathf.RoundToInt(value);

            // StylePropertyName에 따라 적절한 스타일 속성 설정
            switch (property.value)
            {
                case StylePropertyName.BorderWidth:
                    element.style.borderLeftWidth = safeValue;
                    element.style.borderRightWidth = safeValue;
                    element.style.borderTopWidth = safeValue;
                    element.style.borderBottomWidth = safeValue;
                    break;

                case StylePropertyName.BorderRadius:
                    element.style.borderTopLeftRadius = safeValue;
                    element.style.borderTopRightRadius = safeValue;
                    element.style.borderBottomLeftRadius = safeValue;
                    element.style.borderBottomRightRadius = safeValue;
                    break;

                case StylePropertyName.Padding:
                    element.style.paddingLeft = safeValue;
                    element.style.paddingRight = safeValue;
                    element.style.paddingTop = safeValue;
                    element.style.paddingBottom = safeValue;
                    break;

                case StylePropertyName.Margin:
                    element.style.marginLeft = safeValue;
                    element.style.marginRight = safeValue;
                    element.style.marginTop = safeValue;
                    element.style.marginBottom = safeValue;
                    break;

                default:
                    Debug.LogWarning("지원되지 않는 StylePropertyName: " + property.value);
                    break;
            }
        }
    }

    /// <summary>
    /// 스타일 속성 이름 열거형
    /// </summary>
    public enum StylePropertyName
    {
        BorderWidth,
        BorderRadius,
        Padding,
        Margin
    }
}
