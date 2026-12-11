using System;
using UnityEngine;
using System.Collections.Generic;

namespace UI.Data
{
    /// <summary>
    /// 개별 방 정보를 저장하는 데이터 클래스 (통계 전체 표시)
    /// </summary>
    [Serializable]
    public class RoomData
    {
        [Header("기본 정보")] public string roomId = "";
        public string roomTitle = "";
        [TextArea(3, 5)] public string roomDescription = "";
        public Texture2D thumbnail;

        [Header("테마")] public string themeName = ""; // 우주선, 물류창고, 빅토리아, 정신병동 등

        [Header("난이도")] public Difficulty difficulty = Difficulty.normal;

        [Header("통계")] public int likeCount = 0;
        
        [Header("키워드")] public List<string> keywords = new List<string>();
        
        public int playCount = 0;
        public int commentCount = 0;

        [Header("플레이어 정보")] public int currentPlayers = 0;

        [Header("메타 정보")] public string creatorName = "";
        public DateTime createdDate = DateTime.Now;
        public DateTime lastUpdated = DateTime.Now;

        /// <summary>
        /// 기본 생성자
        /// </summary>
        public RoomData()
        {
            // 기본값 설정
            roomId = "";
            roomTitle = "";
            roomDescription = "";
            thumbnail = null;
            themeName = "";
            likeCount = 0;
            playCount = 0;
            commentCount = 0;
            difficulty = Difficulty.normal;
            currentPlayers = 0;
            creatorName = "";
            createdDate = DateTime.Now;
            lastUpdated = DateTime.Now;
        }

        /// <summary>
        /// 복사 생성자
        /// </summary>
        public RoomData(RoomData other)
        {
            if (other != null)
            {
                roomId = other.roomId ?? "";
                roomTitle = other.roomTitle ?? "";
                roomDescription = other.roomDescription ?? "";
                thumbnail = other.thumbnail;
                themeName = other.themeName ?? "";
                likeCount = other.likeCount;
                playCount = other.playCount;
                commentCount = other.commentCount;
                difficulty = other.difficulty;
                currentPlayers = other.currentPlayers;
                creatorName = other.creatorName ?? "";
                createdDate = other.createdDate;
                lastUpdated = other.lastUpdated;
            }
        }

        /// <summary>
        /// 방 설명을 지정된 줄 수만큼 표시하고 나머지는 생략
        /// </summary>
        public string GetTruncatedDescription(int maxLines = 2, int maxCharsPerLine = 30)
        {
            try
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
                        result += line.Substring(0, Math.Max(0, maxCharsPerLine - 3)) + "...\n";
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
            catch (Exception e)
            {
                Debug.LogError($"[RoomData] 설명 자르기 오류: {e.Message}");
                return roomDescription ?? "";
            }
        }

        /// <summary>
        /// 좋아요 수를 포맷된 문자열로 반환 - 전체 숫자 표시
        /// </summary>
        public string GetFormattedLikeCount()
        {
            return FormatNumber(likeCount);
        }

        /// <summary>
        /// 플레이 횟수를 포맷된 문자열로 반환 - 전체 숫자 표시
        /// </summary>
        public string GetFormattedPlayCount()
        {
            return FormatNumber(playCount);
        }

        /// <summary>
        /// 숫자 포맷팅 - K, M 사용하지 않고 전체 표시
        /// </summary>
        private string FormatNumber(int number)
        {
            try
            {
                return number.ToString("#,##0");
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomData] 숫자 포맷팅 오류: {e.Message}");
                return number.ToString();
            }
        }

        /// <summary>
        /// 난이도 텍스트 가져오기
        /// </summary>
        public string GetDifficultyText()
        {
            return difficulty switch
            {
                Difficulty.easy => "쉬움",
                Difficulty.normal => "보통",
                Difficulty.hard => "어려움",
                _ => "보통"
            };
        }

        /// <summary>
        /// 댓글 수를 포맷된 문자열로 반환 - 전체 숫자 표시
        /// </summary>
        public string GetFormattedCommentCount()
        {
            return FormatNumber(commentCount);
        }

        /// <summary>
        /// 방 데이터 유효성 검사
        /// </summary>
        public bool IsValid()
        {
            return !string.IsNullOrEmpty(roomId) && !string.IsNullOrEmpty(roomTitle);
        }

        /// <summary>
        /// 인기도 계산 (좋아요 + 플레이 수 + 댓글 수)
        /// </summary>
        public int GetPopularityScore()
        {
            try
            {
                return (likeCount * 3) + (playCount * 2) + commentCount;
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomData] 인기도 계산 오류: {e.Message}");
                return 0;
            }
        }

        /// <summary>
        /// 방 나이 계산 (일 단위)
        /// </summary>
        public int GetAgeInDays()
        {
            try
            {
                return (DateTime.Now - createdDate).Days;
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomData] 방 나이 계산 오류: {e.Message}");
                return 0;
            }
        }

        /// <summary>
        /// 최근 업데이트 여부 (7일 이내)
        /// </summary>
        public bool IsRecentlyUpdated()
        {
            try
            {
                return (DateTime.Now - lastUpdated).Days <= 7;
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomData] 최근 업데이트 확인 오류: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 난이도 색상 가져오기
        /// </summary>
        public Color GetDifficultyColor()
        {
            return difficulty switch
            {
                Difficulty.easy => new Color(0.0f, 1.0f, 0.498f), // Green
                Difficulty.normal => new Color(1.0f, 0.596f, 0.0f), // Orange
                Difficulty.hard => new Color(0.722f, 0.0f, 0.0f), // Red
                _ => Color.gray
            };
        }

        /// <summary>
        /// 통계 업데이트
        /// </summary>
        public void UpdateStats(int newLikes, int newPlays, int newComments, int newCurrentPlayers)
        {
            try
            {
                likeCount = Math.Max(0, newLikes);
                playCount = Math.Max(0, newPlays);
                commentCount = Math.Max(0, newComments);
                currentPlayers = Math.Max(0, newCurrentPlayers);
                lastUpdated = DateTime.Now;
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomData] 통계 업데이트 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 좋아요 추가
        /// </summary>
        public void AddLike()
        {
            try
            {
                likeCount++;
                lastUpdated = DateTime.Now;
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomData] 좋아요 추가 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 플레이 횟수 증가
        /// </summary>
        public void IncrementPlayCount()
        {
            try
            {
                playCount++;
                lastUpdated = DateTime.Now;
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomData] 플레이 횟수 증가 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 댓글 추가
        /// </summary>
        public void AddComment()
        {
            try
            {
                commentCount++;
                lastUpdated = DateTime.Now;
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomData] 댓글 추가 오류: {e.Message}");
            }
        }

        /// <summary>
        /// JSON 데이터로부터 RoomData 객체 생성
        /// </summary>
        public static RoomData FromJson(string json)
        {
            try
            {
                if (string.IsNullOrEmpty(json))
                {
                    return new RoomData();
                }

                var roomData = JsonUtility.FromJson<RoomData>(json);
                return roomData ?? new RoomData();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomData] JSON 파싱 오류: {e.Message}");
                return new RoomData();
            }
        }

        /// <summary>
        /// RoomData 객체를 JSON 문자열로 변환
        /// </summary>
        public string ToJson()
        {
            try
            {
                return JsonUtility.ToJson(this, true);
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomData] JSON 변환 오류: {e.Message}");
                return "{}";
            }
        }

        /// <summary>
        /// 방 데이터 복제
        /// </summary>
        public RoomData Clone()
        {
            return new RoomData(this);
        }

        /// <summary>
        /// 검색 키워드와 매치되는지 확인
        /// </summary>
        public bool MatchesKeyword(string keyword)
        {
            if (string.IsNullOrEmpty(keyword))
                return true;

            try
            {
                keyword = keyword.ToLower();

                return (roomTitle?.ToLower().Contains(keyword) ?? false) ||
                       (roomDescription?.ToLower().Contains(keyword) ?? false) ||
                       (themeName?.ToLower().Contains(keyword) ?? false) ||
                       (creatorName?.ToLower().Contains(keyword) ?? false);
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomData] 키워드 매칭 오류: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// ToString 오버라이드
        /// </summary>
        public override string ToString()
        {
            return $"RoomData(ID: {roomId}, Title: {roomTitle}, Theme: {themeName})";
        }

        /// <summary>
        /// Equals 오버라이드
        /// </summary>
        public override bool Equals(object obj)
        {
            if (obj is RoomData other)
            {
                return roomId == other.roomId;
            }

            return false;
        }

        /// <summary>
        /// GetHashCode 오버라이드
        /// </summary>
        public override int GetHashCode()
        {
            return roomId?.GetHashCode() ?? 0;
        }
    }

    /// <summary>
    /// 방 난이도 열거형
    /// </summary>
    public enum Difficulty
    {
        easy,
        normal,
        hard
    }
}