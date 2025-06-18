using System;
using UnityEngine;

namespace UI.Data
{
    /// <summary>
    /// 게임 테마 정보를 저장하는 데이터 클래스
    /// </summary>
    [Serializable]
    public class ThemeData
    {
        [Header("테마 정보")]
        public string themeId;
        public string themeName;
        public string themeDescription;
        
        [Header("비주얼")]
        public string iconEmoji; // 아이콘으로 사용할 이모지
        public Color primaryColor;
        public Color secondaryColor;
        public Sprite themeIcon; // 옵션: 실제 아이콘 이미지
        
        [Header("분류")]
        public ThemeCategory category;
        public bool isActive = true;
        
        /// <summary>
        /// 테마 카테고리 열거형
        /// </summary>
        public enum ThemeCategory
        {
            SciFi,      // 공상과학 (우주선 등)
            Industrial, // 산업 (물류창고 등)
            Historical, // 역사 (빅토리아 등)
            Horror,     // 호러 (정신병동 등)
            Fantasy,    // 판타지
            Modern,     // 현대
            Mystery,    // 미스터리
            Adventure   // 모험
        }
        
        /// <summary>
        /// 기본 테마 목록 생성
        /// </summary>
        public static ThemeData[] GetDefaultThemes()
        {
            return new ThemeData[]
            {
                new ThemeData
                {
                    themeId = "spaceship",
                    themeName = "우주선",
                    themeDescription = "미래의 우주 정거장과 우주선",
                    iconEmoji = "🚀",
                    primaryColor = new Color(0.0f, 0.831f, 1.0f), // Cyan
                    secondaryColor = new Color(0.153f, 0.239f, 0.341f),
                    category = ThemeCategory.SciFi
                },
                new ThemeData
                {
                    themeId = "warehouse",
                    themeName = "물류창고",
                    themeDescription = "거대한 산업 창고와 공장",
                    iconEmoji = "📦",
                    primaryColor = new Color(1.0f, 0.596f, 0.0f), // Orange
                    secondaryColor = new Color(0.341f, 0.239f, 0.153f),
                    category = ThemeCategory.Industrial
                },
                new ThemeData
                {
                    themeId = "victorian",
                    themeName = "빅토리아",
                    themeDescription = "19세기 영국의 저택과 성",
                    iconEmoji = "🏰",
                    primaryColor = new Color(0.541f, 0.169f, 0.886f), // Purple
                    secondaryColor = new Color(0.204f, 0.063f, 0.333f),
                    category = ThemeCategory.Historical
                },
                new ThemeData
                {
                    themeId = "asylum",
                    themeName = "정신병동",
                    themeDescription = "버려진 병원과 요양원",
                    iconEmoji = "🏥",
                    primaryColor = new Color(0.722f, 0.0f, 0.0f), // Dark Red
                    secondaryColor = new Color(0.2f, 0.0f, 0.0f),
                    category = ThemeCategory.Horror
                },
                new ThemeData
                {
                    themeId = "temple",
                    themeName = "고대신전",
                    themeDescription = "신비로운 고대 유적지",
                    iconEmoji = "🏛️",
                    primaryColor = new Color(0.855f, 0.647f, 0.125f), // Gold
                    secondaryColor = new Color(0.341f, 0.259f, 0.05f),
                    category = ThemeCategory.Adventure
                },
                new ThemeData
                {
                    themeId = "laboratory",
                    themeName = "연구소",
                    themeDescription = "비밀 실험실과 연구 시설",
                    iconEmoji = "🧪",
                    primaryColor = new Color(0.0f, 1.0f, 0.498f), // Green
                    secondaryColor = new Color(0.0f, 0.4f, 0.2f),
                    category = ThemeCategory.SciFi
                },
                new ThemeData
                {
                    themeId = "mansion",
                    themeName = "저택",
                    themeDescription = "미스터리한 대저택",
                    iconEmoji = "🏚️",
                    primaryColor = new Color(0.478f, 0.318f, 0.2f), // Brown
                    secondaryColor = new Color(0.239f, 0.159f, 0.1f),
                    category = ThemeCategory.Mystery
                },
                new ThemeData
                {
                    themeId = "school",
                    themeName = "학교",
                    themeDescription = "버려진 학교 건물",
                    iconEmoji = "🏫",
                    primaryColor = new Color(0.251f, 0.459f, 0.882f), // Blue
                    secondaryColor = new Color(0.125f, 0.229f, 0.441f),
                    category = ThemeCategory.Horror
                }
            };
        }
    }
}