using UI.Extensions;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Utils
{
    /// <summary>
    /// UI 요소에 시각적 효과를 추가하는 유틸리티 클래스
    /// </summary>
    public static class UIEffects
    {
        /// <summary>
        /// 비주얼 요소에 글로우 효과 추가 (box-shadow 대체)
        /// </summary>
        /// <param name="element">효과를 적용할 요소</param>
        /// <param name="color">글로우 색상</param>
        /// <param name="intensity">강도 (0-1)</param>
        public static void AddGlowEffect(VisualElement element, Color color, float intensity = 0.5f)
        {
            if (element == null) return;

            // 글로우를 표현할 하위 요소 생성
            VisualElement glowElement = new VisualElement();
            glowElement.name = "glow-effect";
            glowElement.AddToClassList("glow-effect");

            // 스타일 설정
            glowElement.style.position = Position.Absolute;
            glowElement.style.left = 0;
            glowElement.style.right = 0;
            glowElement.style.top = 0;
            glowElement.style.bottom = 0;

            // 부모 요소보다 약간 크게 설정
            glowElement.style.marginLeft = -5;
            glowElement.style.marginRight = -5;
            glowElement.style.marginTop = -5;
            glowElement.style.marginBottom = -5;

            // 배경색을 통해 글로우 효과 생성
            glowElement.style.backgroundColor = new Color(color.r, color.g, color.b, 0.5f * intensity);

            // 블러 효과를 직접 지원하지 않으므로 border-radius를 크게 설정하여 흐릿함 시뮬레이션
            // 확장 메서드 사용 (using UI.Extensions; 추가 필요)
            glowElement.style.SetBorderRadius(50);

            // z-index 조정하여 뒤에 위치하도록
            glowElement.style.unitySliceLeft = -1;

            // 부모 요소에 추가 (가장 처음에 추가하여 뒤에 위치하도록)
            element.hierarchy.Insert(0, glowElement);

            Debug.Log($"[UIEffects] 글로우 효과 추가됨: {element.name}");
        }

        /// <summary>
        /// 글로우 효과 제거
        /// </summary>
        public static void RemoveGlowEffect(VisualElement element)
        {
            if (element == null) return;

            VisualElement glowElement = element.Q("glow-effect");
            if (glowElement != null)
            {
                element.Remove(glowElement);
            }
        }
    }
}