using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace UI.Utils
{
    /// <summary>
    /// Unity UI Toolkit 애니메이션 헬퍼 클래스 (수정됨)
    /// schedule.Execute() 대신 코루틴 기반 애니메이션 제공
    /// </summary>
    public static class UIAnimationHelper
    {
        /// <summary>
        /// 요소를 지연 후 페이드 인
        /// </summary>
        /// <param name="element">애니메이션할 요소</param>
        /// <param name="delay">시작 지연시간 (초)</param>
        /// <param name="duration">애니메이션 지속시간 (초)</param>
        public static IEnumerator FadeIn(VisualElement element, float delay = 0f, float duration = 0.3f)
        {
            if (element == null) yield break;

            if (delay > 0)
                yield return new WaitForSeconds(delay);

            element.style.opacity = 0;

            float elapsedTime = 0;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float alpha = Mathf.Lerp(0, 1, elapsedTime / duration);
                element.style.opacity = alpha;
                yield return null;
            }

            element.style.opacity = 1;
        }

        /// <summary>
        /// 요소를 지연 후 페이드 아웃
        /// </summary>
        /// <param name="element">애니메이션할 요소</param>
        /// <param name="delay">시작 지연시간 (초)</param>
        /// <param name="duration">애니메이션 지속시간 (초)</param>
        public static IEnumerator FadeOut(VisualElement element, float delay = 0f, float duration = 0.3f)
        {
            if (element == null) yield break;

            if (delay > 0)
                yield return new WaitForSeconds(delay);

            element.style.opacity = 1;

            float elapsedTime = 0;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float alpha = Mathf.Lerp(1, 0, elapsedTime / duration);
                element.style.opacity = alpha;
                yield return null;
            }

            element.style.opacity = 0;
        }

        /// <summary>
        /// 슬라이드 인 애니메이션 (위에서 아래로)
        /// </summary>
        /// <param name="element">애니메이션할 요소</param>
        /// <param name="delay">시작 지연시간 (초)</param>
        /// <param name="distance">슬라이드 거리 (픽셀)</param>
        public static IEnumerator SlideInFromTop(VisualElement element, float delay = 0f, float distance = 20f)
        {
            if (element == null) yield break;

            if (delay > 0)
                yield return new WaitForSeconds(delay);

            element.style.opacity = 0;
            element.style.translate = new Translate(0, -distance);

            float elapsedTime = 0;
            float duration = 0.4f;

            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, elapsedTime / duration);

                element.style.opacity = progress;
                element.style.translate = new Translate(0, Mathf.Lerp(-distance, 0, progress));

                yield return null;
            }

            element.style.opacity = 1;
            element.style.translate = new Translate(0, 0);
        }

        /// <summary>
        /// 슬라이드 인 애니메이션 (아래에서 위로)
        /// </summary>
        /// <param name="element">애니메이션할 요소</param>
        /// <param name="delay">시작 지연시간 (초)</param>
        /// <param name="distance">슬라이드 거리 (픽셀)</param>
        public static IEnumerator SlideInFromBottom(VisualElement element, float delay = 0f, float distance = 20f)
        {
            if (element == null) yield break;

            if (delay > 0)
                yield return new WaitForSeconds(delay);

            element.style.opacity = 0;
            element.style.translate = new Translate(0, distance);

            float elapsedTime = 0;
            float duration = 0.4f;

            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, elapsedTime / duration);

                element.style.opacity = progress;
                element.style.translate = new Translate(0, Mathf.Lerp(distance, 0, progress));

                yield return null;
            }

            element.style.opacity = 1;
            element.style.translate = new Translate(0, 0);
        }

        /// <summary>
        /// 슬라이드 인 애니메이션 (왼쪽에서 오른쪽으로)
        /// </summary>
        /// <param name="element">애니메이션할 요소</param>
        /// <param name="delay">시작 지연시간 (초)</param>
        /// <param name="distance">슬라이드 거리 (픽셀)</param>
        public static IEnumerator SlideInFromLeft(VisualElement element, float delay = 0f, float distance = 20f)
        {
            if (element == null) yield break;

            if (delay > 0)
                yield return new WaitForSeconds(delay);

            element.style.opacity = 0;
            element.style.translate = new Translate(-distance, 0);

            float elapsedTime = 0;
            float duration = 0.4f;

            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, elapsedTime / duration);

                element.style.opacity = progress;
                element.style.translate = new Translate(Mathf.Lerp(-distance, 0, progress), 0);

                yield return null;
            }

            element.style.opacity = 1;
            element.style.translate = new Translate(0, 0);
        }

        /// <summary>
        /// 슬라이드 인 애니메이션 (오른쪽에서 왼쪽으로)
        /// </summary>
        /// <param name="element">애니메이션할 요소</param>
        /// <param name="delay">시작 지연시간 (초)</param>
        /// <param name="distance">슬라이드 거리 (픽셀)</param>
        public static IEnumerator SlideInFromRight(VisualElement element, float delay = 0f, float distance = 20f)
        {
            if (element == null) yield break;

            if (delay > 0)
                yield return new WaitForSeconds(delay);

            element.style.opacity = 0;
            element.style.translate = new Translate(distance, 0);

            float elapsedTime = 0;
            float duration = 0.4f;

            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, elapsedTime / duration);

                element.style.opacity = progress;
                element.style.translate = new Translate(Mathf.Lerp(distance, 0, progress), 0);

                yield return null;
            }

            element.style.opacity = 1;
            element.style.translate = new Translate(0, 0);
        }

        /// <summary>
        /// 스케일 애니메이션
        /// </summary>
        /// <param name="element">애니메이션할 요소</param>
        /// <param name="fromScale">시작 스케일</param>
        /// <param name="toScale">종료 스케일</param>
        /// <param name="duration">애니메이션 지속시간 (초)</param>
        public static IEnumerator ScaleAnimation(VisualElement element, Vector3 fromScale, Vector3 toScale,
            float duration = 0.2f)
        {
            if (element == null) yield break;

            element.style.scale = new Scale(fromScale);

            float elapsedTime = 0;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, elapsedTime / duration);

                Vector3 currentScale = Vector3.Lerp(fromScale, toScale, progress);
                element.style.scale = new Scale(currentScale);

                yield return null;
            }

            element.style.scale = new Scale(toScale);
        }

        /// <summary>
        /// 펄스 애니메이션 (크기 변화 반복)
        /// </summary>
        /// <param name="element">애니메이션할 요소</param>
        /// <param name="pulseScale">펄스 시 최대 스케일</param>
        /// <param name="duration">한 번의 펄스 지속시간 (초)</param>
        /// <param name="cycles">펄스 반복 횟수</param>
        public static IEnumerator PulseAnimation(VisualElement element, float pulseScale = 1.1f, float duration = 0.5f,
            int cycles = 1)
        {
            if (element == null) yield break;

            Vector3 originalScale = Vector3.one;
            Vector3 targetScale = new Vector3(pulseScale, pulseScale, 1f);

            for (int i = 0; i < cycles; i++)
            {
                // 확대
                yield return ScaleAnimation(element, originalScale, targetScale, duration * 0.5f);
                // 축소
                yield return ScaleAnimation(element, targetScale, originalScale, duration * 0.5f);
            }
        }

        /// <summary>
        /// 진입 애니메이션 (페이드 + 슬라이드)
        /// </summary>
        /// <param name="element">애니메이션할 요소</param>
        /// <param name="delay">시작 지연시간 (초)</param>
        /// <param name="direction">슬라이드 방향</param>
        public static IEnumerator EnterAnimation(VisualElement element, float delay = 0f,
            SlideDirection direction = SlideDirection.Bottom)
        {
            if (element == null) yield break;

            switch (direction)
            {
                case SlideDirection.Top:
                    yield return SlideInFromTop(element, delay);
                    break;
                case SlideDirection.Bottom:
                    yield return SlideInFromBottom(element, delay);
                    break;
                case SlideDirection.Left:
                    yield return SlideInFromLeft(element, delay);
                    break;
                case SlideDirection.Right:
                    yield return SlideInFromRight(element, delay);
                    break;
                default:
                    yield return SlideInFromBottom(element, delay);
                    break;
            }
        }

        /// <summary>
        /// 회전 애니메이션
        /// </summary>
        /// <param name="element">애니메이션할 요소</param>
        /// <param name="fromAngle">시작 각도 (도)</param>
        /// <param name="toAngle">종료 각도 (도)</param>
        /// <param name="duration">애니메이션 지속시간 (초)</param>
        public static IEnumerator RotateAnimation(VisualElement element, float fromAngle, float toAngle,
            float duration = 0.5f)
        {
            if (element == null) yield break;

            element.style.rotate = new Rotate(Angle.Degrees(fromAngle));

            float elapsedTime = 0;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, elapsedTime / duration);

                float currentAngle = Mathf.Lerp(fromAngle, toAngle, progress);
                element.style.rotate = new Rotate(Angle.Degrees(currentAngle));

                yield return null;
            }

            element.style.rotate = new Rotate(Angle.Degrees(toAngle));
        }

        /// <summary>
        /// 색상 변화 애니메이션
        /// </summary>
        /// <param name="element">애니메이션할 요소</param>
        /// <param name="fromColor">시작 색상</param>
        /// <param name="toColor">종료 색상</param>
        /// <param name="duration">애니메이션 지속시간 (초)</param>
        public static IEnumerator ColorAnimation(VisualElement element, Color fromColor, Color toColor,
            float duration = 0.3f)
        {
            if (element == null) yield break;

            element.style.backgroundColor = new StyleColor(fromColor);

            float elapsedTime = 0;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, elapsedTime / duration);

                Color currentColor = Color.Lerp(fromColor, toColor, progress);
                element.style.backgroundColor = new StyleColor(currentColor);

                yield return null;
            }

            element.style.backgroundColor = new StyleColor(toColor);
        }

        /// <summary>
        /// 쉐이크 애니메이션 (진동 효과)
        /// </summary>
        /// <param name="element">애니메이션할 요소</param>
        /// <param name="intensity">진동 강도 (픽셀)</param>
        /// <param name="duration">애니메이션 지속시간 (초)</param>
        public static IEnumerator ShakeAnimation(VisualElement element, float intensity = 5f, float duration = 0.5f)
        {
            if (element == null) yield break;

            Translate originalPosition = new Translate(0, 0);

            float elapsedTime = 0;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;

                float x = Random.Range(-intensity, intensity);
                float y = Random.Range(-intensity, intensity);

                element.style.translate = new Translate(x, y);

                yield return null;
            }

            element.style.translate = originalPosition;
        }

        /// <summary>
        /// 바운스 애니메이션
        /// </summary>
        /// <param name="element">애니메이션할 요소</param>
        /// <param name="bounceHeight">바운스 높이 (픽셀)</param>
        /// <param name="duration">애니메이션 지속시간 (초)</param>
        public static IEnumerator BounceAnimation(VisualElement element, float bounceHeight = 10f,
            float duration = 0.6f)
        {
            if (element == null) yield break;

            float elapsedTime = 0;
            while (elapsedTime < duration)
            {
                elapsedTime += Time.deltaTime;
                float progress = elapsedTime / duration;

                // 바운스 이펙트 계산 (사인파 기반)
                float bounceValue = Mathf.Sin(progress * Mathf.PI * 2) * bounceHeight * (1 - progress);

                element.style.translate = new Translate(0, -bounceValue);

                yield return null;
            }

            element.style.translate = new Translate(0, 0);
        }

        /// <summary>
        /// 타이핑 애니메이션 (텍스트가 점진적으로 나타남)
        /// </summary>
        /// <param name="label">텍스트 레이블</param>
        /// <param name="fullText">전체 텍스트</param>
        /// <param name="charactersPerSecond">초당 문자 수</param>
        public static IEnumerator TypingAnimation(Label label, string fullText, float charactersPerSecond = 30f)
        {
            if (label == null || string.IsNullOrEmpty(fullText)) yield break;

            label.text = "";
            float charDelay = 1f / charactersPerSecond;

            for (int i = 0; i <= fullText.Length; i++)
            {
                label.text = fullText.Substring(0, i);
                yield return new WaitForSeconds(charDelay);
            }
        }

        /// <summary>
        /// 복합 애니메이션 (여러 애니메이션 동시 실행)
        /// </summary>
        /// <param name="element">애니메이션할 요소</param>
        /// <param name="animations">실행할 애니메이션 코루틴들</param>
        public static IEnumerator CombinedAnimation(VisualElement element,
            params Func<VisualElement, IEnumerator>[] animations)
        {
            if (element == null || animations == null) yield break;

            var coroutines = new Coroutine[animations.Length];
            var controller = Object.FindObjectOfType<MonoBehaviour>();

            if (controller == null) yield break;

            // 모든 애니메이션 동시 시작
            for (int i = 0; i < animations.Length; i++)
            {
                coroutines[i] = controller.StartCoroutine(animations[i](element));
            }

            // 모든 애니메이션 완료 대기
            foreach (var coroutine in coroutines)
            {
                yield return coroutine;
            }
        }

        /// <summary>
        /// 지연 실행
        /// </summary>
        /// <param name="delay">지연시간 (초)</param>
        /// <param name="action">실행할 액션</param>
        public static IEnumerator DelayedAction(float delay, Action action)
        {
            yield return new WaitForSeconds(delay);
            action?.Invoke();
        }
    }

    /// <summary>
    /// 슬라이드 방향 열거형
    /// </summary>
    public enum SlideDirection
    {
        Top,
        Bottom,
        Left,
        Right
    }

    /// <summary>
    /// MonoBehaviour 확장 메서드들
    /// </summary>
    public static class MonoBehaviourAnimationExtensions
    {
        /// <summary>
        /// 지연 후 액션 실행
        /// </summary>
        public static void ExecuteDelayed(this MonoBehaviour controller, Action action, float delay)
        {
            controller.StartCoroutine(UIAnimationHelper.DelayedAction(delay, action));
        }

        /// <summary>
        /// 요소 애니메이션 시작
        /// </summary>
        public static void AnimateElement(this MonoBehaviour controller, VisualElement element,
            Func<VisualElement, IEnumerator> animation)
        {
            if (element != null && animation != null)
            {
                controller.StartCoroutine(animation(element));
            }
        }

        /// <summary>
        /// 페이드 인 시작
        /// </summary>
        public static void FadeIn(this MonoBehaviour controller, VisualElement element, float delay = 0f,
            float duration = 0.3f)
        {
            controller.StartCoroutine(UIAnimationHelper.FadeIn(element, delay, duration));
        }

        /// <summary>
        /// 페이드 아웃 시작
        /// </summary>
        public static void FadeOut(this MonoBehaviour controller, VisualElement element, float delay = 0f,
            float duration = 0.3f)
        {
            controller.StartCoroutine(UIAnimationHelper.FadeOut(element, delay, duration));
        }

        /// <summary>
        /// 스케일 애니메이션 시작
        /// </summary>
        public static void ScaleElement(this MonoBehaviour controller, VisualElement element, Vector3 fromScale,
            Vector3 toScale, float duration = 0.2f)
        {
            controller.StartCoroutine(UIAnimationHelper.ScaleAnimation(element, fromScale, toScale, duration));
        }

        /// <summary>
        /// 진입 애니메이션 시작
        /// </summary>
        public static void PlayEnterAnimation(this MonoBehaviour controller, VisualElement element, float delay = 0f,
            SlideDirection direction = SlideDirection.Bottom)
        {
            controller.StartCoroutine(UIAnimationHelper.EnterAnimation(element, delay, direction));
        }
    }
}