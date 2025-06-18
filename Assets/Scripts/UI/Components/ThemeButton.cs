using System;
using UI.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Components
{
    /// <summary>
    /// 테마 선택 버튼 커스텀 UI 컴포넌트 (개선된 호버/선택 효과)
    /// </summary>
    [UxmlElement]
    public partial class ThemeButton : Button
    {
        // UI 요소
        private Label iconLabel;
        private Label nameLabel;

        // 데이터
        private ThemeData themeData;
        private bool isSelected = false;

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
                isSelected = value;
                UpdateSelectionState();
            }
        }

        /// <summary>
        /// 테마 데이터
        /// </summary>
        public ThemeData Theme => themeData;

        /// <summary>
        /// 기본 생성자
        /// </summary>
        public ThemeButton() : base()
        {
            // 스타일 클래스 추가
            AddToClassList("theme-button");

            // 클릭 이벤트 등록
            clicked += OnButtonClicked;

            // 호버 이벤트 등록
            RegisterCallback<MouseEnterEvent>(OnMouseEnter);
            RegisterCallback<MouseLeaveEvent>(OnMouseLeave);
            RegisterCallback<FocusInEvent>(OnFocusIn);
            RegisterCallback<FocusOutEvent>(OnFocusOut);

            // 포커스 가능하게 설정 (Tab 네비게이션은 비활성화)
            focusable = true;
            tabIndex = -1; // Tab 네비게이션 비활성화
        }

        /// <summary>
        /// 테마 데이터 설정
        /// </summary>
        public void SetThemeData(ThemeData data)
        {
            if (data == null) return;

            themeData = data;

            // UI 요소 쿼리
            if (iconLabel == null)
            {
                QueryUIElements();
            }

            // UI 업데이트
            UpdateUI();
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
                Clear();

                // 아이콘
                iconLabel = new Label();
                iconLabel.name = "theme-icon";
                iconLabel.AddToClassList("theme-icon");
                Add(iconLabel);

                // 이름
                nameLabel = new Label();
                nameLabel.name = "theme-name";
                nameLabel.AddToClassList("theme-name");
                Add(nameLabel);
            }
        }

        /// <summary>
        /// UI 업데이트
        /// </summary>
        private void UpdateUI()
        {
            if (themeData == null) return;

            // 아이콘 설정
            if (iconLabel != null)
            {
                iconLabel.text = themeData.iconEmoji;
            }

            // 이름 설정
            if (nameLabel != null)
            {
                nameLabel.text = themeData.themeName;
            }

            // 테두리는 CSS에서 제거됨
            // 테마별 고유 클래스 추가
            if (!string.IsNullOrEmpty(themeData.themeId))
            {
                AddToClassList($"theme-{themeData.themeId}");
            }
        }

        /// <summary>
        /// 선택 상태 업데이트
        /// </summary>
        private void UpdateSelectionState()
        {
            if (isSelected)
            {
                AddToClassList("selected");
            }
            else
            {
                RemoveFromClassList("selected");
            }
        }

        /// <summary>
        /// 버튼 클릭 처리
        /// </summary>
        private void OnButtonClicked()
        {
            Debug.Log($"[ThemeButton] 클릭됨: {themeData?.themeName}");

            // 이벤트 발생 (선택 상태는 외부에서 제어)
            OnThemeSelected?.Invoke(themeData);

            // 클릭 애니메이션
            PlayClickAnimation();
        }

        /// <summary>
        /// 클릭 애니메이션
        /// </summary>
        private void PlayClickAnimation()
        {
            // 스케일 애니메이션
            style.scale = new Scale(new Vector3(0.98f, 0.98f, 1f));

            schedule.Execute(() => { style.scale = new Scale(Vector3.one); }).StartingIn(100);
        }

        /// <summary>
        /// 마우스 진입 이벤트
        /// </summary>
        private void OnMouseEnter(MouseEnterEvent evt)
        {
            AddToClassList("hovered");
            // 호버 시 크기 변화 없음 (CSS에서 처리)
        }

        /// <summary>
        /// 마우스 이탈 이벤트
        /// </summary>
        private void OnMouseLeave(MouseLeaveEvent evt)
        {
            RemoveFromClassList("hovered");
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
        /// 진입 애니메이션
        /// </summary>
        public void PlayEnterAnimation(float delay = 0f)
        {
            // 초기 상태
            style.opacity = 0;
            style.translate = new Translate(-20, 0, 0);

            // 애니메이션
            schedule.Execute(() =>
            {
                style.opacity = 1;
                style.translate = new Translate(0, 0, 0);
            }).StartingIn((long)(delay * 1000));
        }
    }
}