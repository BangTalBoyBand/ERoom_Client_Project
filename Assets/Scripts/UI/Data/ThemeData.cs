using System;
using UnityEngine;

namespace UI.Data
{
    /// <summary>
    /// 게임 테마 정보를 저장하는 데이터 클래스 (이모지 제거, 안정성 개선)
    /// </summary>
    [Serializable]
    public class ThemeData
    {
        [Header("테마 정보")] public string themeId = "";
        public string themeName = "";
        public string themeDescription = "";

        [Header("비주얼")] public string iconEmoji = ""; // 이모지 제거됨 (호환성을 위해 필드는 유지)
        public Color primaryColor = Color.white;
        public Color secondaryColor = Color.gray;
        public Sprite themeIcon; // 옵션: 실제 아이콘 이미지

        [Header("분류")] public ThemeCategory category = ThemeCategory.Modern;
        public bool isActive = true;

        /// <summary>
        /// 테마 카테고리 열거형
        /// </summary>
        public enum ThemeCategory
        {
            SciFi, // 공상과학 (우주선 등)
            Industrial, // 산업 (물류창고 등)
            Historical, // 역사 (빅토리아 등)
            Horror, // 호러 (정신병동 등)
            Fantasy, // 판타지
            Modern, // 현대
            Mystery, // 미스터리
            Adventure // 모험
        }

        /// <summary>
        /// 기본 생성자
        /// </summary>
        public ThemeData()
        {
            // 기본값 설정
            themeId = "";
            themeName = "";
            themeDescription = "";
            iconEmoji = ""; // 이모지 제거
            primaryColor = Color.white;
            secondaryColor = Color.gray;
            category = ThemeCategory.Modern;
            isActive = true;
        }

        /// <summary>
        /// 복사 생성자
        /// </summary>
        public ThemeData(ThemeData other)
        {
            if (other != null)
            {
                themeId = other.themeId ?? "";
                themeName = other.themeName ?? "";
                themeDescription = other.themeDescription ?? "";
                iconEmoji = ""; // 이모지 제거
                primaryColor = other.primaryColor;
                secondaryColor = other.secondaryColor;
                themeIcon = other.themeIcon;
                category = other.category;
                isActive = other.isActive;
            }
        }

        /// <summary>
        /// 기본 테마 목록 생성 (이모지 제거)
        /// </summary>
        public static ThemeData[] GetDefaultThemes()
        {
            try
            {
                return new ThemeData[]
                {
                    new ThemeData
                    {
                        themeId = "spaceship",
                        themeName = "우주선",
                        themeDescription = "미래의 우주 정거장과 우주선",
                        iconEmoji = "", // 이모지 제거
                        primaryColor = new Color(0.0f, 0.831f, 1.0f), // Cyan
                        secondaryColor = new Color(0.153f, 0.239f, 0.341f),
                        category = ThemeCategory.SciFi,
                        isActive = true
                    },
                    new ThemeData
                    {
                        themeId = "warehouse",
                        themeName = "물류창고",
                        themeDescription = "거대한 산업 창고와 공장",
                        iconEmoji = "", // 이모지 제거
                        primaryColor = new Color(1.0f, 0.596f, 0.0f), // Orange
                        secondaryColor = new Color(0.341f, 0.239f, 0.153f),
                        category = ThemeCategory.Industrial,
                        isActive = true
                    },
                    new ThemeData
                    {
                        themeId = "victorian",
                        themeName = "빅토리아",
                        themeDescription = "19세기 영국의 저택과 성",
                        iconEmoji = "", // 이모지 제거
                        primaryColor = new Color(0.541f, 0.169f, 0.886f), // Purple
                        secondaryColor = new Color(0.204f, 0.063f, 0.333f),
                        category = ThemeCategory.Historical,
                        isActive = true
                    },
                    new ThemeData
                    {
                        themeId = "asylum",
                        themeName = "정신병동",
                        themeDescription = "버려진 병원과 요양원",
                        iconEmoji = "", // 이모지 제거
                        primaryColor = new Color(0.722f, 0.0f, 0.0f), // Dark Red
                        secondaryColor = new Color(0.2f, 0.0f, 0.0f),
                        category = ThemeCategory.Horror,
                        isActive = true
                    },
                    new ThemeData
                    {
                        themeId = "temple",
                        themeName = "고대신전",
                        themeDescription = "신비로운 고대 유적지",
                        iconEmoji = "", // 이모지 제거
                        primaryColor = new Color(0.855f, 0.647f, 0.125f), // Gold
                        secondaryColor = new Color(0.341f, 0.259f, 0.05f),
                        category = ThemeCategory.Adventure,
                        isActive = true
                    },
                    new ThemeData
                    {
                        themeId = "laboratory",
                        themeName = "연구소",
                        themeDescription = "비밀 실험실과 연구 시설",
                        iconEmoji = "", // 이모지 제거
                        primaryColor = new Color(0.0f, 1.0f, 0.498f), // Green
                        secondaryColor = new Color(0.0f, 0.4f, 0.2f),
                        category = ThemeCategory.SciFi,
                        isActive = true
                    },
                    new ThemeData
                    {
                        themeId = "mansion",
                        themeName = "저택",
                        themeDescription = "미스터리한 대저택",
                        iconEmoji = "", // 이모지 제거
                        primaryColor = new Color(0.478f, 0.318f, 0.2f), // Brown
                        secondaryColor = new Color(0.239f, 0.159f, 0.1f),
                        category = ThemeCategory.Mystery,
                        isActive = true
                    },
                    new ThemeData
                    {
                        themeId = "school",
                        themeName = "학교",
                        themeDescription = "버려진 학교 건물",
                        iconEmoji = "", // 이모지 제거
                        primaryColor = new Color(0.251f, 0.459f, 0.882f), // Blue
                        secondaryColor = new Color(0.125f, 0.229f, 0.441f),
                        category = ThemeCategory.Horror,
                        isActive = true
                    }
                };
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeData] 기본 테마 생성 오류: {e.Message}");
                return new ThemeData[0];
            }
        }

        /// <summary>
        /// 테마 데이터 유효성 검사
        /// </summary>
        public bool IsValid()
        {
            return !string.IsNullOrEmpty(themeId) && !string.IsNullOrEmpty(themeName);
        }

        /// <summary>
        /// 테마 데이터를 JSON으로 변환
        /// </summary>
        public string ToJson()
        {
            try
            {
                return JsonUtility.ToJson(this, true);
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeData] JSON 변환 오류: {e.Message}");
                return "{}";
            }
        }

        /// <summary>
        /// JSON에서 테마 데이터 생성
        /// </summary>
        public static ThemeData FromJson(string json)
        {
            try
            {
                if (string.IsNullOrEmpty(json))
                {
                    return new ThemeData();
                }

                var themeData = JsonUtility.FromJson<ThemeData>(json);
                return themeData ?? new ThemeData();
            }
            catch (Exception e)
            {
                Debug.LogError($"[ThemeData] JSON 파싱 오류: {e.Message}");
                return new ThemeData();
            }
        }

        /// <summary>
        /// 테마 복제
        /// </summary>
        public ThemeData Clone()
        {
            return new ThemeData(this);
        }

        /// <summary>
        /// 카테고리별 색상 가져오기
        /// </summary>
        public static Color GetCategoryColor(ThemeCategory category)
        {
            return category switch
            {
                ThemeCategory.SciFi => new Color(0.0f, 0.831f, 1.0f), // Cyan
                ThemeCategory.Industrial => new Color(1.0f, 0.596f, 0.0f), // Orange
                ThemeCategory.Historical => new Color(0.541f, 0.169f, 0.886f), // Purple
                ThemeCategory.Horror => new Color(0.722f, 0.0f, 0.0f), // Dark Red
                ThemeCategory.Fantasy => new Color(0.855f, 0.647f, 0.125f), // Gold
                ThemeCategory.Modern => new Color(0.251f, 0.459f, 0.882f), // Blue
                ThemeCategory.Mystery => new Color(0.478f, 0.318f, 0.2f), // Brown
                ThemeCategory.Adventure => new Color(0.0f, 1.0f, 0.498f), // Green
                _ => Color.white
            };
        }

        /// <summary>
        /// 카테고리 이름 가져오기
        /// </summary>
        public static string GetCategoryName(ThemeCategory category)
        {
            return category switch
            {
                ThemeCategory.SciFi => "공상과학",
                ThemeCategory.Industrial => "산업",
                ThemeCategory.Historical => "역사",
                ThemeCategory.Horror => "호러",
                ThemeCategory.Fantasy => "판타지",
                ThemeCategory.Modern => "현대",
                ThemeCategory.Mystery => "미스터리",
                ThemeCategory.Adventure => "모험",
                _ => "기타"
            };
        }

        /// <summary>
        /// 기본 테마인지 확인
        /// </summary>
        public bool IsDefaultTheme()
        {
            var defaultThemes = GetDefaultThemes();
            foreach (var defaultTheme in defaultThemes)
            {
                if (defaultTheme.themeId == this.themeId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// ToString 오버라이드
        /// </summary>
        public override string ToString()
        {
            return $"ThemeData(ID: {themeId}, Name: {themeName}, Category: {category})";
        }

        /// <summary>
        /// Equals 오버라이드
        /// </summary>
        public override bool Equals(object obj)
        {
            if (obj is ThemeData other)
            {
                return themeId == other.themeId;
            }

            return false;
        }

        /// <summary>
        /// GetHashCode 오버라이드
        /// </summary>
        public override int GetHashCode()
        {
            return themeId?.GetHashCode() ?? 0;
        }
    }
}