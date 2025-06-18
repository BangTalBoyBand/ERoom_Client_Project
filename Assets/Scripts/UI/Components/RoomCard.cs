using System;
using UI.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Components
{
    /// <summary>
    /// 방 카드 커스텀 UI 컴포넌트 (수정된 호버 효과)
    /// </summary>
    [UxmlElement]
    public partial class RoomCard : VisualElement
    {
        // UI 요소 참조
        private VisualElement thumbnail;
        private Label titleLabel;
        private Label descriptionLabel;
        private Label creatorLabel;
        private Label likeCountLabel;
        private Label playCountLabel;
        private Label commentCountLabel;
        private Label playerCountLabel;
        private VisualElement difficultyBadge;

        // 데이터
        private RoomData roomData;

        // 이벤트
        public event Action<RoomData> OnCardClicked;
        public event Action<RoomData> OnCardHovered;

        // 초기화 플래그
        private bool isInitialized = false;

        /// <summary>
        /// 기본 생성자
        /// </summary>
        public RoomCard()
        {
            // 카드 스타일 클래스 추가
            AddToClassList("room-card");

            // 포커스 가능하게 설정 (키보드/게임패드 네비게이션용)
            focusable = true;
            // Tab 네비게이션 비활성화
            tabIndex = -1;

            // 초기화는 AttachToPanelEvent에서 수행
            RegisterCallback<AttachToPanelEvent>(OnAttachToPanel);
        }

        /// <summary>
        /// 패널에 연결될 때 초기화
        /// </summary>
        private void OnAttachToPanel(AttachToPanelEvent evt)
        {
            if (!isInitialized)
            {
                Initialize();
                isInitialized = true;
            }
        }

        /// <summary>
        /// 초기화 메서드
        /// </summary>
        private void Initialize()
        {
            // 클릭 이벤트 등록
            RegisterCallback<ClickEvent>(OnClick);
            RegisterCallback<MouseEnterEvent>(OnMouseEnter);
            RegisterCallback<MouseLeaveEvent>(OnMouseLeave);
            RegisterCallback<FocusInEvent>(OnFocusIn);
            RegisterCallback<FocusOutEvent>(OnFocusOut);
        }

        /// <summary>
        /// 방 데이터 설정 및 UI 업데이트
        /// </summary>
        public void SetRoomData(RoomData data)
        {
            if (data == null) return;

            roomData = data;

            // UI 요소 쿼리 (처음 한 번만)
            if (thumbnail == null)
            {
                QueryUIElements();
            }

            // 데이터 바인딩
            UpdateUI();
        }

        /// <summary>
        /// UI 요소 찾기
        /// </summary>
        private void QueryUIElements()
        {
            thumbnail = this.Q<VisualElement>("thumbnail");
            titleLabel = this.Q<Label>("room-title");
            descriptionLabel = this.Q<Label>("room-description");
            creatorLabel = this.Q<Label>("creator-name");
            likeCountLabel = this.Q<Label>("like-count");
            playCountLabel = this.Q<Label>("play-count");
            commentCountLabel = this.Q<Label>("comment-count");
            playerCountLabel = this.Q<Label>("player-count");
            difficultyBadge = this.Q<VisualElement>("difficulty-badge");
        }

        /// <summary>
        /// UI 업데이트
        /// </summary>
        private void UpdateUI()
        {
            if (roomData == null) return;

            // 썸네일 설정
            if (thumbnail != null && roomData.thumbnail != null)
            {
                thumbnail.style.backgroundImage = new StyleBackground(roomData.thumbnail);
            }

            // 텍스트 설정
            if (titleLabel != null)
                titleLabel.text = roomData.roomTitle;

            if (descriptionLabel != null)
                descriptionLabel.text = roomData.GetTruncatedDescription(2, 30);

            if (creatorLabel != null)
                creatorLabel.text = roomData.creatorName;

            // 통계 설정
            if (likeCountLabel != null)
                likeCountLabel.text = roomData.GetFormattedLikeCount();

            if (playCountLabel != null)
                playCountLabel.text = roomData.GetFormattedPlayCount();

            if (commentCountLabel != null)
                commentCountLabel.text = roomData.GetFormattedCommentCount();

            if (playerCountLabel != null)
                playerCountLabel.text = $"{roomData.currentPlayers} 플레이 중";

            // 난이도 배지
            if (difficultyBadge != null)
            {
                // 기존 난이도 클래스 제거
                difficultyBadge.RemoveFromClassList("difficulty-easy");
                difficultyBadge.RemoveFromClassList("difficulty-medium");
                difficultyBadge.RemoveFromClassList("difficulty-hard");
                difficultyBadge.RemoveFromClassList("difficulty-extreme");

                // 새 난이도 클래스 추가
                string difficultyClass = $"difficulty-{roomData.difficulty.ToString().ToLower()}";
                difficultyBadge.AddToClassList(difficultyClass);

                // 난이도 텍스트
                var difficultyLabel = difficultyBadge.Q<Label>();
                if (difficultyLabel != null)
                {
                    difficultyLabel.text = GetDifficultyText(roomData.difficulty);
                }
            }
        }

        /// <summary>
        /// 난이도 텍스트 변환
        /// </summary>
        private string GetDifficultyText(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return "쉬움";
                case Difficulty.Medium: return "보통";
                case Difficulty.Hard: return "어려움";
                default: return "보통";
            }
        }

        /// <summary>
        /// 클릭 이벤트 처리
        /// </summary>
        private void OnClick(ClickEvent evt)
        {
            Debug.Log($"[RoomCard] 클릭됨: {roomData?.roomTitle}");
            OnCardClicked?.Invoke(roomData);

            // 클릭 애니메이션
            AddToClassList("clicked");
            schedule.Execute(() => RemoveFromClassList("clicked")).StartingIn(200);
        }

        /// <summary>
        /// 마우스 진입 이벤트
        /// </summary>
        private void OnMouseEnter(MouseEnterEvent evt)
        {
            AddToClassList("hovered");
            OnCardHovered?.Invoke(roomData);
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
        /// 카드 애니메이션 재생
        /// </summary>
        public void PlayEnterAnimation(float delay = 0f)
        {
            // 초기 상태
            style.opacity = 0;
            style.translate = new Translate(0, 20, 0);

            // 애니메이션
            schedule.Execute(() =>
            {
                style.opacity = 1;
                style.translate = new Translate(0, 0, 0);
            }).StartingIn((long)(delay * 1000));
        }
    }
}