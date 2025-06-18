using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Collections;

namespace EscapeGames.Utilities
{
    /// <summary>
    /// UI 전환 애니메이션을 위한 유틸리티 클래스 - Mystery Theme
    /// </summary>
    public static class UITransitions
    {
        /// <summary>
        /// 전환 애니메이션 타입
        /// </summary>
        public enum TransitionType
        {
            Fade,
            SlideLeft,
            SlideRight,
            SlideUp,
            SlideDown,
            Scale,
            ScaleFade,       // 미스터리 테마용
            GhostFade,       // 유령같은 페이드
            Dissolve,        // 디졸브 효과
            Reveal           // 서서히 드러남
        }
        
        /// <summary>
        /// 이징 함수 타입
        /// </summary>
        public enum EaseType
        {
            Linear,
            EaseIn,
            EaseOut,
            EaseInOut,
            EaseInSine,      // 더 부드러운 이징
            EaseOutSine,
            EaseInOutSine,
            EaseInQuad,
            EaseOutQuad,
            EaseInOutQuad
        }
        
        /// <summary>
        /// 요소 표시 애니메이션 - Mystery Theme
        /// </summary>
        public static IVisualElementScheduledItem Show(
            VisualElement element, 
            TransitionType transition = TransitionType.Fade, 
            float duration = 400f,
            EaseType easing = EaseType.EaseOutSine,
            Action onComplete = null)
        {
            if (element == null) return null;
            
            // 초기 상태 설정
            element.style.display = DisplayStyle.Flex;
            SetInitialState(element, transition, true);
            
            // 애니메이션 시작
            return element.schedule.Execute(() =>
            {
                SetFinalState(element, transition, true);
                
                // 완료 콜백
                if (onComplete != null)
                {
                    element.schedule.Execute(onComplete).StartingIn((long)duration);
                }
            }).StartingIn(20); // 미스터리 테마는 조금 더 느리게
        }
        
        /// <summary>
        /// 요소 숨기기 애니메이션 - Mystery Theme
        /// </summary>
        public static IVisualElementScheduledItem Hide(
            VisualElement element, 
            TransitionType transition = TransitionType.Fade, 
            float duration = 400f,
            EaseType easing = EaseType.EaseInSine,
            Action onComplete = null)
        {
            if (element == null) return null;
            
            // 초기 상태 설정
            SetInitialState(element, transition, false);
            
            // 애니메이션 시작
            return element.schedule.Execute(() =>
            {
                SetFinalState(element, transition, false);
                
                // 완료 후 숨기기
                element.schedule.Execute(() =>
                {
                    element.style.display = DisplayStyle.None;
                    onComplete?.Invoke();
                }).StartingIn((long)duration);
            }).StartingIn(20);
        }
        
        /// <summary>
        /// 화면 전환 애니메이션 - Mystery Theme
        /// </summary>
        public static void TransitionScreens(
            VisualElement fromScreen,
            VisualElement toScreen,
            TransitionType outTransition = TransitionType.GhostFade,
            TransitionType inTransition = TransitionType.Reveal,
            float duration = 600f,
            Action onComplete = null)
        {
            if (fromScreen == null || toScreen == null) return;
            
            // 나가는 화면 애니메이션
            Hide(fromScreen, outTransition, duration / 2);
            
            // 들어오는 화면 애니메이션
            fromScreen.schedule.Execute(() =>
            {
                Show(toScreen, inTransition, duration / 2, EaseType.EaseOutSine, onComplete);
            }).StartingIn((long)(duration / 2 + 100)); // 약간의 갭 추가
        }
        
        /// <summary>
        /// 초기 상태 설정 - Mystery Theme
        /// </summary>
        private static void SetInitialState(VisualElement element, TransitionType transition, bool isShowing)
        {
            // 전환 스타일 추가
            AddTransitionStyles(element);
            
            switch (transition)
            {
                case TransitionType.Fade:
                case TransitionType.GhostFade:
                    element.style.opacity = isShowing ? 0 : 1;
                    break;
                    
                case TransitionType.SlideLeft:
                    if (isShowing)
                        element.style.translate = new Translate(Length.Percent(50), 0, 0);
                    else
                        element.style.translate = new Translate(0, 0, 0);
                    break;
                    
                case TransitionType.SlideRight:
                    if (isShowing)
                        element.style.translate = new Translate(Length.Percent(-50), 0, 0);
                    else
                        element.style.translate = new Translate(0, 0, 0);
                    break;
                    
                case TransitionType.SlideUp:
                    if (isShowing)
                        element.style.translate = new Translate(0, Length.Percent(50), 0);
                    else
                        element.style.translate = new Translate(0, 0, 0);
                    break;
                    
                case TransitionType.SlideDown:
                    if (isShowing)
                        element.style.translate = new Translate(0, Length.Percent(-50), 0);
                    else
                        element.style.translate = new Translate(0, 0, 0);
                    break;
                    
                case TransitionType.Scale:
                    element.style.scale = isShowing ? new Scale(new Vector3(0.8f, 0.8f, 1f)) : new Scale(Vector3.one);
                    break;
                    
                case TransitionType.ScaleFade:
                    element.style.opacity = isShowing ? 0 : 1;
                    element.style.scale = isShowing ? new Scale(new Vector3(0.95f, 0.95f, 1f)) : new Scale(Vector3.one);
                    break;
                    
                case TransitionType.Dissolve:
                    element.style.opacity = isShowing ? 0 : 1;
                    if (isShowing)
                        element.style.unityBackgroundImageTintColor = new StyleColor(new Color(1f, 1f, 1f, 0f));
                    break;
                    
                case TransitionType.Reveal:
                    element.style.opacity = isShowing ? 0 : 1;
                    element.style.scale = isShowing ? new Scale(new Vector3(1.02f, 1.02f, 1f)) : new Scale(Vector3.one);
                    break;
            }
        }
        
        /// <summary>
        /// 최종 상태 설정 - Mystery Theme
        /// </summary>
        private static void SetFinalState(VisualElement element, TransitionType transition, bool isShowing)
        {
            switch (transition)
            {
                case TransitionType.Fade:
                case TransitionType.GhostFade:
                    element.style.opacity = isShowing ? 1 : 0;
                    break;
                    
                case TransitionType.SlideLeft:
                    if (isShowing)
                        element.style.translate = new Translate(0, 0, 0);
                    else
                        element.style.translate = new Translate(Length.Percent(-50), 0, 0);
                    break;
                    
                case TransitionType.SlideRight:
                    if (isShowing)
                        element.style.translate = new Translate(0, 0, 0);
                    else
                        element.style.translate = new Translate(Length.Percent(50), 0, 0);
                    break;
                    
                case TransitionType.SlideUp:
                    if (isShowing)
                        element.style.translate = new Translate(0, 0, 0);
                    else
                        element.style.translate = new Translate(0, Length.Percent(-50), 0);
                    break;
                    
                case TransitionType.SlideDown:
                    if (isShowing)
                        element.style.translate = new Translate(0, 0, 0);
                    else
                        element.style.translate = new Translate(0, Length.Percent(50), 0);
                    break;
                    
                case TransitionType.Scale:
                    element.style.scale = isShowing ? new Scale(Vector3.one) : new Scale(new Vector3(0.8f, 0.8f, 1f));
                    break;
                    
                case TransitionType.ScaleFade:
                    element.style.opacity = isShowing ? 1 : 0;
                    element.style.scale = isShowing ? new Scale(Vector3.one) : new Scale(new Vector3(1.05f, 1.05f, 1f));
                    break;
                    
                case TransitionType.Dissolve:
                    element.style.opacity = isShowing ? 1 : 0;
                    if (isShowing)
                        element.style.unityBackgroundImageTintColor = new StyleColor(Color.white);
                    break;
                    
                case TransitionType.Reveal:
                    element.style.opacity = isShowing ? 1 : 0;
                    element.style.scale = isShowing ? new Scale(Vector3.one) : new Scale(new Vector3(0.98f, 0.98f, 1f));
                    break;
            }
        }
        
        /// <summary>
        /// 전환 스타일 추가 - Mystery Theme
        /// </summary>
        private static void AddTransitionStyles(VisualElement element)
        {
            // CSS 전환 효과 추가 (UI Toolkit의 전환 시스템 사용)
            element.AddToClassList("ui-transition");
        }
        
        /// <summary>
        /// 페이드 인/아웃 - Mystery Theme
        /// </summary>
        public static void FadeIn(VisualElement element, float duration = 400f, Action onComplete = null)
        {
            Show(element, TransitionType.GhostFade, duration, EaseType.EaseOutSine, onComplete);
        }
        
        public static void FadeOut(VisualElement element, float duration = 400f, Action onComplete = null)
        {
            Hide(element, TransitionType.GhostFade, duration, EaseType.EaseInSine, onComplete);
        }
        
        /// <summary>
        /// 미스터리한 등장 효과
        /// </summary>
        public static void MysteryReveal(VisualElement element, float duration = 600f, Action onComplete = null)
        {
            if (element == null) return;
            
            element.style.display = DisplayStyle.Flex;
            element.style.opacity = 0;
            element.style.scale = new Scale(new Vector3(0.98f, 0.98f, 1f));
            element.style.rotate = new Rotate(Angle.Degrees(-1));
            
            AddTransitionStyles(element);
            
            element.schedule.Execute(() =>
            {
                element.style.opacity = 1;
                element.style.scale = new Scale(Vector3.one);
                element.style.rotate = new Rotate(Angle.Degrees(0));
                
                if (onComplete != null)
                {
                    element.schedule.Execute(onComplete).StartingIn((long)duration);
                }
            }).StartingIn(50);
        }
        
        /// <summary>
        /// 부드러운 슬라이드 - Mystery Theme
        /// </summary>
        public static void GentleSlide(VisualElement element, Vector2 from, float duration = 500f, Action onComplete = null)
        {
            if (element == null) return;
            
            element.style.display = DisplayStyle.Flex;
            element.style.translate = new Translate(from.x * 0.5f, from.y * 0.5f, 0); // 더 작은 움직임
            element.style.opacity = 0.3f;
            
            AddTransitionStyles(element);
            
            element.schedule.Execute(() =>
            {
                element.style.translate = new Translate(0, 0, 0);
                element.style.opacity = 1;
                
                if (onComplete != null)
                {
                    element.schedule.Execute(onComplete).StartingIn((long)duration);
                }
            }).StartingIn(30);
        }
        
        /// <summary>
        /// 미묘한 펄스 애니메이션 - Mystery Theme
        /// </summary>
        public static IVisualElementScheduledItem SubtlePulse(VisualElement element, float scale = 1.02f, float duration = 2000f)
        {
            if (element == null) return null;
            
            bool isScalingUp = true;
            
            return element.schedule.Execute(() =>
            {
                if (isScalingUp)
                {
                    element.style.scale = new Scale(new Vector3(scale, scale, 1));
                    element.style.opacity = 0.95f;
                }
                else
                {
                    element.style.scale = new Scale(Vector3.one);
                    element.style.opacity = 1f;
                }
                isScalingUp = !isScalingUp;
            }).Every((long)(duration / 2));
        }
        
        /// <summary>
        /// 미스터리한 흔들기 - Mystery Theme
        /// </summary>
        public static void MysteryShake(VisualElement element, float intensity = 3f, float duration = 400f)
        {
            if (element == null) return;
            
            var originalPosition = element.style.translate.value;
            int shakeCount = 6; // 덜 흔들리게
            float shakeDuration = duration / shakeCount;
            
            for (int i = 0; i < shakeCount; i++)
            {
                float offsetX = UnityEngine.Random.Range(-intensity, intensity) * (1f - (float)i / shakeCount);
                float offsetY = UnityEngine.Random.Range(-intensity * 0.5f, intensity * 0.5f) * (1f - (float)i / shakeCount);
                
                element.schedule.Execute(() =>
                {
                    element.style.translate = new Translate(offsetX, offsetY, 0);
                }).StartingIn((long)(i * shakeDuration));
            }
            
            // 원래 위치로 복귀
            element.schedule.Execute(() =>
            {
                element.style.translate = originalPosition;
            }).StartingIn((long)duration);
        }
        
        /// <summary>
        /// 은은한 색상 변화 - Mystery Theme
        /// </summary>
        public static void SubtleColorShift(VisualElement element, Color fromColor, Color toColor, float duration = 800f)
        {
            if (element == null) return;
            
            element.style.backgroundColor = fromColor;
            
            element.schedule.Execute(() =>
            {
                element.style.backgroundColor = toColor;
            }).StartingIn(50);
        }
        
        /// <summary>
        /// 순차적 미스터리 애니메이션 - Mystery Theme
        /// </summary>
        public static void MysterySequence(
            VisualElement[] elements, 
            float duration = 400f, 
            float delay = 100f,
            Action onComplete = null)
        {
            if (elements == null || elements.Length == 0) return;
            
            for (int i = 0; i < elements.Length; i++)
            {
                int index = i;
                elements[i].schedule.Execute(() =>
                {
                    MysteryReveal(elements[index], duration);
                }).StartingIn((long)(i * delay));
            }
            
            if (onComplete != null)
            {
                elements[0].schedule.Execute(onComplete)
                    .StartingIn((long)((elements.Length - 1) * delay + duration));
            }
        }
        
        /// <summary>
        /// 희미한 글로우 효과 - Mystery Theme
        /// </summary>
        public static void SoftGlow(VisualElement element, float duration = 1500f)
        {
            if (element == null) return;
            
            // 부드러운 그림자 효과를 위한 테두리 애니메이션
            element.style.borderBottomWidth = 0;
            element.style.borderTopWidth = 0;
            element.style.borderLeftWidth = 0;
            element.style.borderRightWidth = 0;
            element.style.borderBottomColor = new Color(0.54f, 0.71f, 0.69f, 0.3f); // 미스터리 테마 색상
            element.style.borderTopColor = new Color(0.54f, 0.71f, 0.69f, 0.3f);
            element.style.borderLeftColor = new Color(0.54f, 0.71f, 0.69f, 0.3f);
            element.style.borderRightColor = new Color(0.54f, 0.71f, 0.69f, 0.3f);
            
            element.schedule.Execute(() =>
            {
                element.style.borderBottomWidth = 2;
                element.style.borderTopWidth = 2;
                element.style.borderLeftWidth = 2;
                element.style.borderRightWidth = 2;
            }).StartingIn(50);
            
            element.schedule.Execute(() =>
            {
                element.style.borderBottomWidth = 0;
                element.style.borderTopWidth = 0;
                element.style.borderLeftWidth = 0;
                element.style.borderRightWidth = 0;
            }).StartingIn((long)(duration / 2));
        }
    }
}