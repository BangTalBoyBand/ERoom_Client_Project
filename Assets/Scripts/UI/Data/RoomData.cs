using System;
using System.Collections.Generic;
using UnityEngine;

namespace UI.Data
{
    /// <summary>
    /// 방 데이터 구조체 (검색용 키워드 추가)
    /// </summary>
    [Serializable]
    public class RoomData
    {
        [Header("기본 정보")] public string roomId;
        public string roomTitle;
        public string roomDescription;
        public string themeName;

        [Header("게임 설정")] public Difficulty difficulty;
        public int maxPlayers = 4;
        public int timeLimit = 60; // 분 단위

        [Header("통계")] public int likeCount;
        public int playCount;
        public int commentCount;
        public int currentPlayers;
        public float averageRating = 4.5f;

        [Header("미디어")] public Texture2D thumbnail;
        public List<Texture2D> screenshots;

        [Header("메타 정보")] public string creatorName;
        public string creatorId;
        public DateTime createdDate;
        public DateTime lastUpdated;
        public bool isFeatured;
        public bool isPublished = true;

        /// <summary>
        /// 기본 생성자
        /// </summary>
        public RoomData()
        {
            screenshots = new List<Texture2D>();
        }

        /// <summary>
        /// 잘린 설명 텍스트 가져오기
        /// </summary>
        public string GetTruncatedDescription(int maxLines = 2, int maxCharsPerLine = 30)
        {
            if (string.IsNullOrEmpty(roomDescription))
                return "설명이 없습니다.";

            var lines = roomDescription.Split('\n');
            var result = "";
            var lineCount = 0;

            foreach (var line in lines)
            {
                if (lineCount >= maxLines)
                {
                    result += "...";
                    break;
                }

                if (line.Length > maxCharsPerLine)
                {
                    result += line.Substring(0, maxCharsPerLine - 3) + "...\n";
                }
                else
                {
                    result += line + "\n";
                }

                lineCount++;
            }

            return result.TrimEnd();
        }

        /// <summary>
        /// 포맷된 좋아요 수 가져오기
        /// </summary>
        public string GetFormattedLikeCount()
        {
            if (likeCount >= 1000000)
                return $"{likeCount / 1000000f:F1}M";
            if (likeCount >= 1000)
                return $"{likeCount / 1000f:F1}K";
            return likeCount.ToString();
        }

        /// <summary>
        /// 포맷된 플레이 수 가져오기
        /// </summary>
        public string GetFormattedPlayCount()
        {
            if (playCount >= 1000000)
                return $"{playCount / 1000000f:F1}M";
            if (playCount >= 1000)
                return $"{playCount / 1000f:F1}K";
            return playCount.ToString();
        }

        /// <summary>
        /// 포맷된 댓글 수 가져오기
        /// </summary>
        public string GetFormattedCommentCount()
        {
            if (commentCount >= 1000)
                return $"{commentCount / 1000f:F1}K";
            return commentCount.ToString();
        }

        /// <summary>
        /// 생성일 포맷
        /// </summary>
        public string GetFormattedCreatedDate()
        {
            var timeDiff = DateTime.Now - createdDate;

            if (timeDiff.TotalMinutes < 60)
                return $"{(int)timeDiff.TotalMinutes}분 전";
            if (timeDiff.TotalHours < 24)
                return $"{(int)timeDiff.TotalHours}시간 전";
            if (timeDiff.TotalDays < 7)
                return $"{(int)timeDiff.TotalDays}일 전";
            if (timeDiff.TotalDays < 30)
                return $"{(int)(timeDiff.TotalDays / 7)}주 전";
            if (timeDiff.TotalDays < 365)
                return $"{(int)(timeDiff.TotalDays / 30)}달 전";

            return $"{(int)(timeDiff.TotalDays / 365)}년 전";
        }

        /// <summary>
        /// 난이도 색상 가져오기
        /// </summary>
        public Color GetDifficultyColor()
        {
            switch (difficulty)
            {
                case Difficulty.Easy:
                    return new Color(0.54f, 0.71f, 0.69f); // 민트
                case Difficulty.Medium:
                    return new Color(0.71f, 0.62f, 0.42f); // 황금
                case Difficulty.Hard:
                    return new Color(0.71f, 0.42f, 0.42f); // 빨강
                default:
                    return Color.gray;
            }
        }

        /// <summary>
        /// 방 데이터 검증
        /// </summary>
        public bool IsValid()
        {
            return !string.IsNullOrEmpty(roomId) &&
                   !string.IsNullOrEmpty(roomTitle) &&
                   !string.IsNullOrEmpty(roomDescription) &&
                   !string.IsNullOrEmpty(themeName) &&
                   !string.IsNullOrEmpty(creatorName);
        }

        /// <summary>
        /// 복사본 생성
        /// </summary>
        public RoomData Clone()
        {
            return new RoomData
            {
                roomId = this.roomId,
                roomTitle = this.roomTitle,
                roomDescription = this.roomDescription,
                themeName = this.themeName,
                difficulty = this.difficulty,
                maxPlayers = this.maxPlayers,
                timeLimit = this.timeLimit,
                likeCount = this.likeCount,
                playCount = this.playCount,
                commentCount = this.commentCount,
                currentPlayers = this.currentPlayers,
                averageRating = this.averageRating,
                thumbnail = this.thumbnail,
                screenshots = new List<Texture2D>(this.screenshots ?? new List<Texture2D>()),
                creatorName = this.creatorName,
                creatorId = this.creatorId,
                createdDate = this.createdDate,
                lastUpdated = this.lastUpdated,
                isFeatured = this.isFeatured,
                isPublished = this.isPublished
            };
        }
    }

    /// <summary>
    /// 난이도 열거형
    /// </summary>
    public enum Difficulty
    {
        Easy,
        Medium,
        Hard
    }
}