using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Extensions
{
    /// <summary>
    /// IStyle 인터페이스를 확장하는 유틸리티 메서드
    /// </summary>
    public static class StyleExtensions
    {
        /// <summary>
        /// 모든 모서리에 동일한 border-radius 값을 설정합니다 (CSS border-radius 단축 속성 대체)
        /// </summary>
        /// <param name="style">대상 스타일</param>
        /// <param name="value">border-radius 값</param>
        public static void SetBorderRadius(this IStyle style, float value)
        {
            if (style == null) return;

            // 소수점 값이 있을 경우 정수로 변환하여 일관된 렌더링 보장
            int safeValue = value < 1 ? 1 : Mathf.RoundToInt(value);

            style.borderTopLeftRadius = safeValue;
            style.borderTopRightRadius = safeValue;
            style.borderBottomLeftRadius = safeValue;
            style.borderBottomRightRadius = safeValue;
        }

        /// <summary>
        /// 개별 모서리에 서로 다른 border-radius 값을 설정합니다
        /// </summary>
        /// <param name="style">대상 스타일</param>
        /// <param name="topLeft">좌측 상단 모서리 값</param>
        /// <param name="topRight">우측 상단 모서리 값</param>
        /// <param name="bottomRight">우측 하단 모서리 값</param>
        /// <param name="bottomLeft">좌측 하단 모서리 값</param>
        public static void SetBorderRadius(this IStyle style, float topLeft, float topRight, float bottomRight, float bottomLeft)
        {
            if (style == null) return;

            style.borderTopLeftRadius = topLeft;
            style.borderTopRightRadius = topRight;
            style.borderBottomRightRadius = bottomRight;
            style.borderBottomLeftRadius = bottomLeft;
        }
    }
}
