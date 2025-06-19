using UnityEngine;

namespace Data.Models
{
    /// <summary>
    /// 방 정보를 담는 데이터 모델
    /// </summary>
    [System.Serializable]
    public class RoomData
    {
        public string id;
        public string title;
        public string description;
        public string creator;
        public string theme;
        public int playerCount;
        public int maxPlayers;
        public string difficulty;
        public int likes;
        public int plays;
        public string thumbnailStyle;

        // 테스트 데이터 생성 헬퍼 메서드
        public static RoomData CreateSample(int index)
        {
            string[] themes = { "adventure", "puzzle", "action", "horror", "mystery" };
            string[] difficulties = { "easy", "medium", "hard", "extreme" };

            return new RoomData
            {
                id = $"room_{index}",
                title = $"샘플 방 {index}",
                description = $"이것은 테스트를 위한 샘플 방 설명입니다. #{index}",
                creator = $"유저_{Random.Range(1000, 9999)}",
                theme = themes[Random.Range(0, themes.Length)],
                playerCount = Random.Range(0, 8),
                maxPlayers = 8,
                difficulty = difficulties[Random.Range(0, difficulties.Length)],
                likes = Random.Range(0, 100),
                plays = Random.Range(10, 1000),
                thumbnailStyle = $"style{Random.Range(1, 7)}"
            };
        }
    }
}
