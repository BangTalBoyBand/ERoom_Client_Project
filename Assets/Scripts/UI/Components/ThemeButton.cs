using System;
using System.Collections;
using UI.Controllers;
using UI.Data;
using UI.Utils;
using UnityEngine;
using UnityEngine.UIElements;
using Scale = UnityEngine.UIElements.Scale;

namespace UI.Components
{
    /// <summary>
    /// 테마 선택 버튼 커스텀 UI 컴포넌트 (이모지 제거, 안정성 개선)
    /// </summary>
    [UxmlElement]
    public partial class ThemeButton : Button, IThemeButtonController
    {
        // UI 요소
        private Label iconLabel;
        private Label nameLabel;

        // 데이터
        private ThemeData themeData;
        private bool isSelected = false;
        private MonoBehaviour parentController;

        // 이벤트
        public event Action<ThemeData> OnThemeSelected;

        /// <summary>
        /// 현재 선택 상태
        /// </summary>
        public bool IsSelected
        {
            get => isSelected;
            set
            {
                if (isSelected != value)
                {
                    isSelected = value;
                    UpdateSelectionState();
                }
            }
        }

        /// <summary>
        /// 테마 데이터
        /// </summary>
        public ThemeData Theme => themeData;

        /// <summary>
        /// 부모 컨트롤러 설정
        /// </summary>
        public void SetParentController(MonoBehaviour controller)
        {
            parentController = controller;
        }

        /// <summary>
        /// 기본 생성자
        /// </summary>
        public ThemeButton() : base()
        {
            try
            {
                AddToClassList("theme-button");
                SetupEventHandlers();
                SetupAccessibility();
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeButton] 생성자 오류: {e.Message}");
            }
        }

        private void SetupEventHandlers()
        {
            // 클릭 이벤트 등록
            clicked += OnButtonClicked;

            // 호버 및 포커스 이벤트 등록
            RegisterCallback<MouseEnterEvent>(OnMouseEnter);
            RegisterCallback<MouseLeaveEvent>(OnMouseLeave);
            RegisterCallback<FocusInEvent>(OnFocusIn);
            RegisterCallback<FocusOutEvent>(OnFocusOut);
        }

        private void SetupAccessibility()
        {
            // 접근성 설정
            focusable = true;
            tabIndex = -1; // Tab 네비게이션 비활성화 (사이드바는 보조 요소)
        }

        /// <summary>
        /// 테마 데이터 설정
        /// </summary>
        public void SetThemeData(ThemeData data)
        {
            if (data == null)
            {
                Debug.LogWarning("[ThemeButton] 테마 데이터가 null입니다.");
                return;
            }

            try
            {
                themeData = data;

                // UI 요소 쿼리
                if (iconLabel == null || nameLabel == null)
                {
                    QueryUIElements();
                }

                // UI 업데이트
                UpdateUI();
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeButton] 테마 데이터 설정 오류: {e.Message}");
            }
        }

        /// <summary>
        /// UI 요소 찾기
        /// </summary>
        private void QueryUIElements()
        {
            iconLabel = this.Q<Label>("theme-icon");
            nameLabel = this.Q<Label>("theme-name");

            // 요소가 없으면 생성
            if (iconLabel == null || nameLabel == null)
            {
                CreateUIElements();
            }
        }

        private void CreateUIElements()
        {
            try
            {
                Clear();

                // 아이콘 (이모지 제거 - 표시하지 않음)
                iconLabel = new Label();
                iconLabel.name = "theme-icon";
                iconLabel.AddToClassList("theme-icon");
                iconLabel.style.display = DisplayStyle.None; // 이모지 제거로 숨김
                Add(iconLabel);

                // 이름
                nameLabel = new Label();
                nameLabel.name = "theme-name";
                nameLabel.AddToClassList("theme-name");
                Add(nameLabel);
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeButton] UI 요소 생성 오류: {e.Message}");
            }
        }

        /// <summary>
        /// UI 업데이트 (이모지 제거)
        /// </summary>
        private void UpdateUI()
        {
            if (themeData == null) return;

            try
            {
                // 아이콘 설정 (이모지 제거 - 빈 문자열로 설정)
                if (iconLabel != null)
                {
                    iconLabel.text = ""; // 이모지 제거
                    iconLabel.style.display = DisplayStyle.None; // 완전히 숨김
                }

                // 이름 설정
                if (nameLabel != null)
                {
                    nameLabel.text = themeData.themeName ?? "Unknown Theme";
                }

                // 테마별 고유 클래스 추가
                if (!string.IsNullOrEmpty(themeData.themeId))
                {
                    AddToClassList($"theme-{themeData.themeId}");
                }

                // 색상 적용
                ApplyThemeColors();
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeButton] UI 업데이트 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 선택 상태 업데이트
        /// </summary>
        private void UpdateSelectionState()
        {
            try
            {
                if (isSelected)
                {
                    AddToClassList("selected");
                }
                else
                {
                    RemoveFromClassList("selected");
                }

                // 색상 적용
                ApplyThemeColors();
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeButton] 선택 상태 업데이트 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 버튼 클릭 처리
        /// </summary>
        private void OnButtonClicked()
        {
            try
            {
                Debug.Log($"[ThemeButton] 클릭됨: {themeData?.themeName}");

                // 이벤트 발생
                OnThemeSelected?.Invoke(themeData);

                // 클릭 애니메이션
                PlayClickAnimation();
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeButton] 클릭 처리 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 클릭 애니메이션 (안정성 개선)
        /// </summary>
        private void PlayClickAnimation()
        {
            if (parentController != null)
            {
                try
                {
                    var fromScale = new Vector3(0.98f, 0.98f, 1f);
                    var toScale = Vector3.one;
                    parentController.StartCoroutine(SafeScaleAnimation(fromScale, toScale, 0.1f));
                }
                catch (Exception e)
                {
                    Debug.LogError($"[ThemeButton] 클릭 애니메이션 오류: {e.Message}");
                    // 폴백 처리
                    FallbackClickAnimation();
                }
            }
            else
            {
                FallbackClickAnimation();
            }
        }

        private void FallbackClickAnimation()
        {
            // 간단한 폴백 애니메이션
            AddToClassList("clicked");
            schedule.Execute(() => RemoveFromClassList("clicked")).StartingIn(100);
        }

        private IEnumerator SafeScaleAnimation(Vector3 fromScale, Vector3 toScale, float duration)
        {
            if (parent == null) yield break;

            style.scale = new Scale(fromScale);
            yield return new WaitForSeconds(duration);

            if (parent != null)
            {
                style.scale = new Scale(toScale);
            }
        }

        /// <summary>
        /// 마우스 진입 이벤트
        /// </summary>
        private void OnMouseEnter(MouseEnterEvent evt)
        {
            try
            {
                AddToClassList("hovered");
                PlayHoverAnimation(true);
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeButton] 마우스 진입 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 마우스 이탈 이벤트
        /// </summary>
        private void OnMouseLeave(MouseLeaveEvent evt)
        {
            try
            {
                RemoveFromClassList("hovered");
                PlayHoverAnimation(false);
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeButton] 마우스 이탈 오류: {e.Message}");
            }
        }

        private void PlayHoverAnimation(bool isEntering)
        {
            if (parentController != null)
            {
                try
                {
                    var fromScale = isEntering ? Vector3.one : new Vector3(1.02f, 1.02f, 1f);
                    var toScale = isEntering ? new Vector3(1.02f, 1.02f, 1f) : Vector3.one;
                    parentController.StartCoroutine(SafeScaleAnimation(fromScale, toScale, 0.2f));
                }
                catch (Exception e)
                {
                    Debug.LogError($"[ThemeButton] 호버 애니메이션 오류: {e.Message}");
                }
            }
        }

        /// <summary>
        /// 포커스 인 이벤트
        /// </summary>
        private void OnFocusIn(FocusInEvent evt)
        {
            AddToClassList("focused");
        }

        /// <summary>
        /// 포커스 아웃 이벤트
        /// </summary>
        private void OnFocusOut(FocusOutEvent evt)
        {
            RemoveFromClassList("focused");
        }

        /// <summary>
        /// 진입 애니메이션 (안정성 개선)
        /// </summary>
        public void PlayEnterAnimation(float delay = 0f)
        {
            if (parentController != null)
            {
                try
                {
                    parentController.StartCoroutine(SafeEnterAnimation(delay));
                }
                catch (Exception e)
                {
                    Debug.LogError($"[ThemeButton] 진입 애니메이션 오류: {e.Message}");
                    FallbackEnterAnimation(delay);
                }
            }
            else
            {
                FallbackEnterAnimation(delay);
            }
        }

        private IEnumerator SafeEnterAnimation(float delay)
        {
            if (parent == null) yield break;

            style.opacity = 0;
            style.translate = new Translate(-20, 0);

            if (delay > 0)
            {
                yield return new WaitForSeconds(delay);
            }

            if (parent != null)
            {
                style.opacity = 1;
                style.translate = new Translate(0, 0);
            }
        }

        private void FallbackEnterAnimation(float delay)
        {
            schedule.Execute(() =>
            {
                style.opacity = 0;
                style.translate = new Translate(-20, 0);
            }).StartingIn(0);

            schedule.Execute(() =>
            {
                style.opacity = 1;
                style.translate = new Translate(0, 0);
            }).StartingIn((long)(delay * 1000));
        }

        /// <summary>
        /// 테마 색상 적용 (선택 상태에서만)
        /// </summary>
        public void ApplyThemeColors()
        {
            if (themeData == null) return;

            try
            {
                if (isSelected && nameLabel != null)
                {
                    nameLabel.style.color = new StyleColor(themeData.primaryColor);
                }
                else if (nameLabel != null)
                {
                    nameLabel.style.color = StyleKeyword.Null; // 기본 색상으로 복원
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeButton] 테마 색상 적용 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 방 개수 배지 업데이트
        /// </summary>
        public void UpdateRoomCount(int count)
        {
            try
            {
                var roomCountLabel = this.Q<Label>("room-count");
                if (roomCountLabel != null)
                {
                    roomCountLabel.text = $"({count})";
                    roomCountLabel.style.display = count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeButton] 방 개수 업데이트 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 선택 애니메이션
        /// </summary>
        public void PlaySelectAnimation()
        {
            if (parentController != null)
            {
                try
                {
                    var fromScale = Vector3.one;
                    var toScale = new Vector3(1.05f, 1.05f, 1f);
                    parentController.StartCoroutine(PulseAnimationCoroutine(fromScale, toScale));
                }
                catch (Exception e)
                {
                    Debug.LogError($"[ThemeButton] 선택 애니메이션 오류: {e.Message}");
                }
            }
        }

        private IEnumerator PulseAnimationCoroutine(Vector3 fromScale, Vector3 toScale)
        {
            if (parent == null) yield break;

            // 확대
            yield return parentController.StartCoroutine(SafeScaleAnimation(fromScale, toScale, 0.15f));
            // 축소
            yield return parentController.StartCoroutine(SafeScaleAnimation(toScale, fromScale, 0.15f));
        }

        /// <summary>
        /// 활성화/비활성화 상태 설정
        /// </summary>
        public new void SetEnabled(bool enabled)
        {
            try
            {
                this.SetEnabled(enabled);

                if (enabled)
                {
                    RemoveFromClassList("disabled");
                    style.opacity = 1f;
                }
                else
                {
                    AddToClassList("disabled");
                    style.opacity = 0.5f;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeButton] 활성화 상태 설정 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 하이라이트 효과
        /// </summary>
        public void SetHighlighted(bool highlighted)
        {
            try
            {
                if (highlighted)
                {
                    AddToClassList("highlighted");
                }
                else
                {
                    RemoveFromClassList("highlighted");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeButton] 하이라이트 설정 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 테마 데이터 유효성 검사
        /// </summary>
        public bool IsValidTheme()
        {
            return themeData != null &&
                   !string.IsNullOrEmpty(themeData.themeId) &&
                   !string.IsNullOrEmpty(themeData.themeName);
        }

        /// <summary>
        /// 툴팁 설정
        /// </summary>
        public void SetTooltip(string tooltipText)
        {
            tooltip = tooltipText ?? "";
        }

        /// <summary>
        /// 컴포넌트 정리
        /// </summary>
        public void Cleanup()
        {
            try
            {
                // 이벤트 해제
                OnThemeSelected = null;

                // 참조 해제
                parentController = null;
                themeData = null;
                iconLabel = null;
                nameLabel = null;
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeButton] 정리 오류: {e.Message}");
            }
        }
    }
}