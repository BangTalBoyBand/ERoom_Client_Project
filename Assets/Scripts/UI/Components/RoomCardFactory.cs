using UnityEngine.UIElements;
using Data.Models;

namespace UI.Components
{
    /// <summary>
    /// 방 카드 UI 요소를 생성하는 팩토리 클래스
    /// </summary>
    public static class RoomCardFactory
    {
        /// <summary>
        /// 방 데이터로부터 방 카드 VisualElement를 생성합니다.
        /// </summary>
        /// <param name="roomData">방 데이터</param>
        /// <returns>생성된 방 카드 UI 요소</returns>
        public static VisualElement CreateRoomCard(RoomData roomData)
        {
            // 방 카드의 루트 컨테이너
            var card = new VisualElement();
            card.name = $"room-card-{roomData.id}";
            card.AddToClassList("room-card");

            // 썸네일 영역
            var thumbnail = new VisualElement();
            thumbnail.AddToClassList("room-thumbnail");
            thumbnail.AddToClassList(roomData.thumbnailStyle); // style1, style2, 등 추가 스타일
            card.Add(thumbnail);

            // 썸네일 아이콘
            var thumbnailIcon = new Label("Room");
            thumbnailIcon.AddToClassList("room-thumbnail-icon");
            thumbnail.Add(thumbnailIcon);

            // 난이도 배지
            var difficultyBadge = new VisualElement();
            difficultyBadge.AddToClassList("difficulty-badge");
            difficultyBadge.AddToClassList($"difficulty-{roomData.difficulty}");
            thumbnail.Add(difficultyBadge);

            var difficultyText = new Label(roomData.difficulty);
            difficultyText.AddToClassList("difficulty-text");
            difficultyBadge.Add(difficultyText);

            // 플레이어 배지
            var playersBadge = new VisualElement();
            playersBadge.AddToClassList("players-badge");
            thumbnail.Add(playersBadge);

            var playerCountText = new Label(roomData.playerCount.ToString());
            playerCountText.AddToClassList("player-count-text");
            playersBadge.Add(playerCountText);

            var playerLabel = new Label($"/{roomData.maxPlayers}");
            playerLabel.AddToClassList("player-label");
            playersBadge.Add(playerLabel);

            // 호버 오버레이
            var hoverOverlay = new VisualElement();
            hoverOverlay.AddToClassList("hover-overlay");
            thumbnail.Add(hoverOverlay);

            var quickPlayBtn = new Button() { text = "플레이" };
            quickPlayBtn.AddToClassList("quick-play-btn");
            hoverOverlay.Add(quickPlayBtn);

            // 방 정보 영역
            var roomInfo = new VisualElement();
            roomInfo.AddToClassList("room-info");
            card.Add(roomInfo);

            // 방 제목
            var roomTitle = new Label(roomData.title);
            roomTitle.AddToClassList("room-title");
            roomInfo.Add(roomTitle);

            // 제작자 정보
            var creatorInfo = new VisualElement();
            creatorInfo.AddToClassList("creator-info");
            roomInfo.Add(creatorInfo);

            var creatorPrefix = new Label("제작자: ");
            creatorPrefix.AddToClassList("creator-prefix");
            creatorInfo.Add(creatorPrefix);

            var creatorLink = new Button() { text = roomData.creator };
            creatorLink.AddToClassList("creator-link");
            creatorInfo.Add(creatorLink);

            // 방 설명
            var roomDescription = new Label(roomData.description);
            roomDescription.AddToClassList("room-description");
            roomInfo.Add(roomDescription);

            // 방 통계
            var roomStats = new VisualElement();
            roomStats.AddToClassList("room-stats");
            roomInfo.Add(roomStats);

            // 좋아요 통계
            var likesItem = new VisualElement();
            likesItem.AddToClassList("stat-item");
            roomStats.Add(likesItem);

            var likesIcon = new Label("Likes");
            likesIcon.AddToClassList("stat-icon");
            likesItem.Add(likesIcon);

            var likesValue = new Label(roomData.likes.ToString());
            likesValue.AddToClassList("stat-value");
            likesItem.Add(likesValue);

            // 플레이 횟수 통계
            var playsItem = new VisualElement();
            playsItem.AddToClassList("stat-item");
            roomStats.Add(playsItem);

            var playsIcon = new Label("Plays");
            playsIcon.AddToClassList("stat-icon");
            playsItem.Add(playsIcon);

            var playsValue = new Label(roomData.plays.ToString());
            playsValue.AddToClassList("stat-value");
            playsItem.Add(playsValue);

            // 클릭 이벤트 등록
            card.RegisterCallback<ClickEvent>(evt => OnCardClicked(card, roomData));

            return card;
        }

        private static void OnCardClicked(VisualElement card, RoomData roomData)
        {
            // 클릭 효과 적용
            card.AddToClassList("clicked");

            // 0.2초 후 클래스 제거
            card.schedule.Execute(() => {
                card.RemoveFromClassList("clicked");
            }).StartingIn(200);

            // 여기에 방 선택 로직 추가
            UnityEngine.Debug.Log($"방 선택됨: {roomData.title}");
        }
    }
}
