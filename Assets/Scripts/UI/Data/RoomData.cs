using System;
using UnityEngine;

namespace UI.Data
{
    /// <summary>
    /// 개별 방 정보를 저장하는 데이터 클래스
    /// </summary>
    [Serializable]
    public class RoomData
    {
        [Header("기본 정보")] public string roomId;
        public string roomTitle;
        [TextArea(3, 5)] public string roomDescription;
        public Texture2D thumbnail;

        [Header("테마")] public string themeName; // 우주선, 물류창고, 빅토리아, 정신병동 등

        [Header("통계")] public int likeCount;
        public int playCount;
        public int commentCount;

        [Header("난이도")] public Difficulty difficulty;

        [Header("플레이어 정보")] public int currentPlayers;

        [Header("메타 정보")] public string creatorName;
        public DateTime createdDate;
        public DateTime lastUpdated;

        /// <summary>
        /// 방 설명을 지정된 줄 수만큼 표시하고 나머지는 생략
        /// </summary>
        public string GetTruncatedDescription(int maxLines = 2, int maxCharsPerLine = 30)
        {
            if (string.IsNullOrEmpty(roomDescription))
                return "";

            var lines = roomDescription.Split('\n');
            var result = "";
            var lineCount = 0;

            foreach (var line in lines)
            {
                if (lineCount >= maxLines)
                {
                    result = result.TrimEnd() + "...";
                    break;
                }

                if (line.Length > maxCharsPerLine)
                {
                    result += line.Substring(0, maxCharsPerLine - 3) + "...\n";
                    lineCount++;
                }
                else
                {
                    result += line + "\n";
                    lineCount++;
                }
            }

            return result.TrimEnd();
        }

        /// <summary>
        /// 좋아요 수를 포맷된 문자열로 반환 (1.2K, 2.5M 등)
        /// </summary>
        public string GetFormattedLikeCount()
        {
            return FormatNumber(likeCount);
        }

        /// <summary>
        /// 플레이 횟수를 포맷된 문자열로 반환
        /// </summary>
        public string GetFormattedPlayCount()
        {
            return FormatNumber(playCount);
        }

        /// <summary>
        /// 댓글 수를 포맷된 문자열로 반환
        /// </summary>
        public string GetFormattedCommentCount()
        {
            return FormatNumber(commentCount);
        }

        private string FormatNumber(int number)
        {
            if (number >= 1000000)
                return $"{number / 1000000f:F1}M";
            else if (number >= 1000)
                return $"{number / 1000f:F1}K";
            else
                return number.ToString();
        }

        /// <summary>
        /// JSON 데이터로부터 RoomData 객체 생성
        /// </summary>
        public static RoomData FromJson(string json)
        {
            return JsonUtility.FromJson<RoomData>(json);
        }

        /// <summary>
        /// RoomData 객체를 JSON 문자열로 변환
        /// </summary>
        public string ToJson()
        {
            return JsonUtility.ToJson(this, true);
        }
    }

    /// <summary>
    /// 방 난이도 열거형
    /// </summary>
    public enum Difficulty
    {
        Easy,
        Medium,
        Hard
    }
}