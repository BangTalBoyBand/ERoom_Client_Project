using System;
using UI.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Components
{
    /// <summary>
    /// 방 카드 커스텀 UI 컴포넌트 (프리팹 생성 문제 해결, 안정성 개선)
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
            try
            {
                // 카드 스타일 클래스 추가
                AddToClassList("room-card");

                // 접근성 설정
                SetupAccessibility();

                // 초기화는 AttachToPanelEvent에서 수행
                RegisterCallback<AttachToPanelEvent>(OnAttachToPanel);
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCard] 생성자 오류: {e.Message}");
            }
        }

        private void SetupAccessibility()
        {
            // 포커스 가능하게 설정 (키보드/게임패드 네비게이션용)
            focusable = true;
            // Tab 네비게이션 비활성화 (방 카드는 많으므로 Tab으로 이동하지 않음)
            tabIndex = -1;
        }

        /// <summary>
        /// 패널에 연결될 때 초기화
        /// </summary>
        private void OnAttachToPanel(AttachToPanelEvent evt)
        {
            if (!isInitialized)
            {
                try
                {
                    Initialize();
                    isInitialized = true;
                }
                catch (Exception e)
                {
                    Debug.LogError($"[RoomCard] 패널 연결 초기화 오류: {e.Message}");
                }
            }
        }

        /// <summary>
        /// 초기화 메서드
        /// </summary>
        private void Initialize()
        {
            // 이벤트 등록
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
            if (data == null)
            {
                Debug.LogWarning("[RoomCard] 방 데이터가 null입니다.");
                return;
            }

            try
            {
                roomData = data;

                // UI 요소 쿼리 (처음 한 번만)
                if (thumbnail == null)
                {
                    QueryUIElements();
                }

                // 데이터 바인딩
                UpdateUI();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCard] 방 데이터 설정 오류: {e.Message}");
            }
        }

        /// <summary>
        /// UI 요소 찾기
        /// </summary>
        private void QueryUIElements()
        {
            try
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
            catch (Exception e)
            {
                Debug.LogError($"[RoomCard] UI 요소 쿼리 오류: {e.Message}");
            }
        }

        /// <summary>
        /// UI 업데이트
        /// </summary>
        private void UpdateUI()
        {
            if (roomData == null) return;

            try
            {
                // 썸네일 설정
                UpdateThumbnailInternal();

                // 텍스트 설정
                UpdateTextElements();

                // 통계 설정
                UpdateStatistics();

                // 난이도 배지 설정
                UpdateDifficultyBadge();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCard] UI 업데이트 오류: {e.Message}");
            }
        }

        private void UpdateThumbnailInternal()
        {
            if (thumbnail != null && roomData.thumbnail != null)
            {
                thumbnail.style.backgroundImage = new StyleBackground(roomData.thumbnail);
            }
        }

        private void UpdateTextElements()
        {
            SetLabelText(titleLabel, roomData.roomTitle);
            SetLabelText(descriptionLabel, roomData.GetTruncatedDescription(2, 30));
            SetLabelText(creatorLabel, roomData.creatorName);
        }

        private void UpdateStatistics()
        {
            SetLabelText(likeCountLabel, roomData.GetFormattedLikeCount());
            SetLabelText(playCountLabel, roomData.GetFormattedPlayCount());
            SetLabelText(commentCountLabel, roomData.GetFormattedCommentCount());
            SetLabelText(playerCountLabel, $"{roomData.currentPlayers} 플레이 중");
        }

        private void UpdateDifficultyBadge()
        {
            if (difficultyBadge == null) return;

            // 기존 난이도 클래스 제거
            RemoveDifficultyClasses();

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

        private void RemoveDifficultyClasses()
        {
            difficultyBadge.RemoveFromClassList("difficulty-easy");
            difficultyBadge.RemoveFromClassList("difficulty-medium");
            difficultyBadge.RemoveFromClassList("difficulty-hard");
            difficultyBadge.RemoveFromClassList("difficulty-extreme");
        }

        private void SetLabelText(Label label, string text)
        {
            if (label != null)
            {
                label.text = text ?? "";
            }
        }

        /// <summary>
        /// 난이도 텍스트 변환
        /// </summary>
        private string GetDifficultyText(Difficulty difficulty)
        {
            return difficulty switch
            {
                Difficulty.Easy => "쉬움",
                Difficulty.Medium => "보통",
                Difficulty.Hard => "어려움",
                _ => "보통"
            };
        }

        /// <summary>
        /// 클릭 이벤트 처리
        /// </summary>
        private void OnClick(ClickEvent evt)
        {
            try
            {
                Debug.Log($"[RoomCard] 클릭됨: {roomData?.roomTitle}");
                OnCardClicked?.Invoke(roomData);

                // 클릭 애니메이션 (schedule 사용)
                PlayClickAnimation();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCard] 클릭 이벤트 오류: {e.Message}");
            }
        }

        private void PlayClickAnimation()
        {
            AddToClassList("clicked");
            schedule.Execute(() =>
            {
                if (ClassListContains("clicked"))
                {
                    RemoveFromClassList("clicked");
                }
            }).StartingIn(200);
        }

        /// <summary>
        /// 마우스 진입 이벤트
        /// </summary>
        private void OnMouseEnter(MouseEnterEvent evt)
        {
            try
            {
                AddToClassList("hovered");
                OnCardHovered?.Invoke(roomData);
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCard] 마우스 진입 오류: {e.Message}");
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
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCard] 마우스 이탈 오류: {e.Message}");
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
        /// 카드 애니메이션 재생 (schedule 사용)
        /// </summary>
        public void PlayEnterAnimation(float delay = 0f)
        {
            try
            {
                // 초기 상태
                style.opacity = 0;
                style.translate = new Translate(0, 20);

                // 애니메이션 (schedule 사용)
                schedule.Execute(() =>
                {
                    if (parent != null) // 요소가 아직 존재하는지 확인
                    {
                        style.opacity = 1;
                        style.translate = new Translate(0, 0);
                    }
                }).StartingIn((long)(delay * 1000));
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCard] 진입 애니메이션 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 카드 데이터 가져오기
        /// </summary>
        public RoomData GetRoomData()
        {
            return roomData;
        }

        /// <summary>
        /// 카드 하이라이트 설정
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
                Debug.LogError($"[RoomCard] 하이라이트 설정 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 카드 활성화/비활성화
        /// </summary>
        public new void SetEnabled(bool enabled)
        {
            try
            {
                if (enabled)
                {
                    RemoveFromClassList("disabled");
                    style.opacity = 1f;
                    pickingMode = PickingMode.Position;
                }
                else
                {
                    AddToClassList("disabled");
                    style.opacity = 0.5f;
                    pickingMode = PickingMode.Ignore;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCard] 활성화 설정 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 통계 업데이트 (실시간으로 변경될 때 사용)
        /// </summary>
        public void UpdateStats(int likes, int plays, int comments, int currentPlayers)
        {
            if (roomData == null) return;

            try
            {
                roomData.likeCount = likes;
                roomData.playCount = plays;
                roomData.commentCount = comments;
                roomData.currentPlayers = currentPlayers;

                // UI 업데이트
                UpdateStatistics();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCard] 통계 업데이트 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 썸네일 이미지 업데이트
        /// </summary>
        public void UpdateThumbnail(Texture2D newThumbnail)
        {
            if (roomData == null) return;

            try
            {
                roomData.thumbnail = newThumbnail;
                UpdateThumbnailInternal();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCard] 썸네일 업데이트 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 카드 정보 유효성 검사
        /// </summary>
        public bool IsValidCard()
        {
            return roomData != null &&
                   !string.IsNullOrEmpty(roomData.roomId) &&
                   !string.IsNullOrEmpty(roomData.roomTitle);
        }

        /// <summary>
        /// 컴포넌트 정리
        /// </summary>
        public void Cleanup()
        {
            try
            {
                // 이벤트 해제
                OnCardClicked = null;
                OnCardHovered = null;

                // 참조 해제
                roomData = null;
                thumbnail = null;
                titleLabel = null;
                descriptionLabel = null;
                creatorLabel = null;
                likeCountLabel = null;
                playCountLabel = null;
                commentCountLabel = null;
                playerCountLabel = null;
                difficultyBadge = null;

                // 스케줄된 작업 취소
                schedule.Execute(() => { }).StartingIn(0); // 스케줄 클리어
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCard] 정리 오류: {e.Message}");
            }
        }
    }
}