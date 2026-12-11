using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace UI.Data
{
    /// <summary>
    /// 모든 방 데이터를 관리하는 ScriptableObject 데이터베이스 (안정성 개선)
    /// </summary>
    [CreateAssetMenu(fileName = "RoomDatabase", menuName = "Escape Games/Room Database")]
    public class RoomDatabase : ScriptableObject
    {
        [Header("방 목록")] [SerializeField] private List<RoomData> rooms = new List<RoomData>();

        [Header("테마 목록")] [SerializeField] private List<ThemeData> themes = new List<ThemeData>();

        [Header("데이터베이스 설정")] [SerializeField] private string jsonFilePath = "RoomData/rooms.json";

        // 캐시된 데이터
        private Dictionary<string, RoomData> roomCache;
        private Dictionary<string, List<RoomData>> themeCache;
        private bool cacheInitialized = false;

        /// <summary>
        /// 모든 방 목록 가져오기
        /// </summary>
        public List<RoomData> GetAllRooms()
        {
            try
            {
                InitializeCache();
                return new List<RoomData>(rooms ?? new List<RoomData>());
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] 모든 방 가져오기 오류: {e.Message}");
                return new List<RoomData>();
            }
        }

        /// <summary>
        /// 모든 테마 목록 가져오기
        /// </summary>
        public List<ThemeData> GetAllThemes()
        {
            try
            {
                if (themes == null || themes.Count == 0)
                {
                    themes = new List<ThemeData>(ThemeData.GetDefaultThemes());
#if UNITY_EDITOR
                    EditorUtility.SetDirty(this);
#endif
                }

                return new List<ThemeData>(themes);
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] 모든 테마 가져오기 오류: {e.Message}");
                return new List<ThemeData>();
            }
        }

        /// <summary>
        /// 특정 테마의 방만 필터링
        /// </summary>
        public List<RoomData> GetRoomsByTheme(string themeName)
        {
            try
            {
                if (string.IsNullOrEmpty(themeName))
                {
                    return GetAllRooms();
                }

                InitializeCache();

                if (themeCache != null && themeCache.ContainsKey(themeName))
                {
                    return new List<RoomData>(themeCache[themeName]);
                }

                var filteredRooms = rooms?.Where(room => room?.themeName == themeName).ToList() ?? new List<RoomData>();

                // 캐시 업데이트
                if (themeCache != null)
                {
                    themeCache[themeName] = filteredRooms;
                }

                return filteredRooms;
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] 테마별 방 가져오기 오류: {e.Message}");
                return new List<RoomData>();
            }
        }

        /// <summary>
        /// 난이도별 방 필터링
        /// </summary>
        public List<RoomData> GetRoomsByDifficulty(Difficulty difficulty)
        {
            try
            {
                return rooms?.Where(room => room?.difficulty == difficulty).ToList() ?? new List<RoomData>();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] 난이도별 방 가져오기 오류: {e.Message}");
                return new List<RoomData>();
            }
        }

        /// <summary>
        /// 인기순 정렬 (좋아요 수 기준)
        /// </summary>
        public List<RoomData> GetRoomsSortedByPopularity()
        {
            try
            {
                return rooms?.OrderByDescending(room => room?.likeCount ?? 0).ToList() ?? new List<RoomData>();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] 인기순 정렬 오류: {e.Message}");
                return new List<RoomData>();
            }
        }

        /// <summary>
        /// 최신순 정렬
        /// </summary>
        public List<RoomData> GetRoomsSortedByDate()
        {
            try
            {
                return rooms?.OrderByDescending(room => room?.createdDate ?? DateTime.MinValue).ToList() ??
                       new List<RoomData>();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] 최신순 정렬 오류: {e.Message}");
                return new List<RoomData>();
            }
        }

        /// <summary>
        /// 플레이 횟수순 정렬
        /// </summary>
        public List<RoomData> GetRoomsSortedByPlayCount()
        {
            try
            {
                return rooms?.OrderByDescending(room => room?.playCount ?? 0).ToList() ?? new List<RoomData>();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] 플레이순 정렬 오류: {e.Message}");
                return new List<RoomData>();
            }
        }

        /// <summary>
        /// 방 검색 기능 (제목, 설명, 키워드)
        /// </summary>
        public List<RoomData> SearchRooms(string keyword)
        {
            try
            {
                if (string.IsNullOrEmpty(keyword))
                    return GetAllRooms();

                keyword = keyword.ToLower().Trim();

                return rooms?.Where(room => room?.MatchesKeyword(keyword) ?? false).ToList() ?? new List<RoomData>();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] 방 검색 오류: {e.Message}");
                return new List<RoomData>();
            }
        }

        /// <summary>
        /// 특정 방 가져오기
        /// </summary>
        public RoomData GetRoomById(string roomId)
        {
            try
            {
                if (string.IsNullOrEmpty(roomId))
                    return null;

                InitializeCache();

                if (roomCache != null && roomCache.ContainsKey(roomId))
                {
                    return roomCache[roomId];
                }

                return rooms?.FirstOrDefault(r => r?.roomId == roomId);
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] 방 ID로 가져오기 오류: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// 초기화
        /// </summary>
        public void clearRooms()
        {
            rooms.Clear();
            InvalidateCache();

#if UNITY_EDITOR
            EditorUtility.SetDirty(this);
#endif
        }

        /// <summary>
        /// 방 추가
        /// </summary>
        public void AddRoom(RoomData newRoom)
        {
            try
            {
                if (newRoom == null || string.IsNullOrEmpty(newRoom.roomId))
                {
                    Debug.LogWarning("[RoomDatabase] 유효하지 않은 방 데이터입니다.");
                    return;
                }

                if (rooms == null)
                {
                    rooms = new List<RoomData>();
                }

                // 중복 체크
                if (!rooms.Any(r => r?.roomId == newRoom.roomId))
                {
                    rooms.Add(newRoom);
                    InvalidateCache();

#if UNITY_EDITOR
                    EditorUtility.SetDirty(this);
#endif
                    Debug.Log($"[RoomDatabase] 방 추가됨: {newRoom.roomTitle}");
                }
                else
                {
                    Debug.LogWarning($"[RoomDatabase] Room with ID {newRoom.roomId} already exists!");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] 방 추가 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 방 제거
        /// </summary>
        public bool RemoveRoom(string roomId)
        {
            try
            {
                if (string.IsNullOrEmpty(roomId) || rooms == null)
                    return false;

                var room = rooms.FirstOrDefault(r => r?.roomId == roomId);
                if (room != null)
                {
                    rooms.Remove(room);
                    InvalidateCache();

#if UNITY_EDITOR
                    EditorUtility.SetDirty(this);
#endif
                    Debug.Log($"[RoomDatabase] 방 제거됨: {room.roomTitle}");
                    return true;
                }

                return false;
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] 방 제거 오류: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 방 업데이트
        /// </summary>
        public bool UpdateRoom(RoomData updatedRoom)
        {
            try
            {
                if (updatedRoom == null || string.IsNullOrEmpty(updatedRoom.roomId) || rooms == null)
                    return false;

                var existingRoomIndex = rooms.FindIndex(r => r?.roomId == updatedRoom.roomId);
                if (existingRoomIndex >= 0)
                {
                    rooms[existingRoomIndex] = updatedRoom;
                    InvalidateCache();

#if UNITY_EDITOR
                    EditorUtility.SetDirty(this);
#endif
                    Debug.Log($"[RoomDatabase] 방 업데이트됨: {updatedRoom.roomTitle}");
                    return true;
                }

                return false;
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] 방 업데이트 오류: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 캐시 초기화
        /// </summary>
        private void InitializeCache()
        {
            if (cacheInitialized) return;

            try
            {
                roomCache = new Dictionary<string, RoomData>();
                themeCache = new Dictionary<string, List<RoomData>>();

                if (rooms != null)
                {
                    foreach (var room in rooms)
                    {
                        if (room != null && !string.IsNullOrEmpty(room.roomId))
                        {
                            roomCache[room.roomId] = room;
                        }
                    }
                }

                cacheInitialized = true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] 캐시 초기화 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 캐시 무효화
        /// </summary>
        private void InvalidateCache()
        {
            cacheInitialized = false;
            roomCache?.Clear();
            themeCache?.Clear();
        }

        /// <summary>
        /// JSON 파일에서 방 데이터 로드
        /// </summary>
        public void LoadFromJson(string jsonPath = null)
        {
            try
            {
                string path = jsonPath ?? Path.Combine(Application.dataPath, "Resources", jsonFilePath);

                if (File.Exists(path))
                {
                    string jsonContent = File.ReadAllText(path);
                    RoomDataWrapper wrapper = JsonUtility.FromJson<RoomDataWrapper>(jsonContent);

                    if (wrapper?.rooms != null)
                    {
                        rooms = wrapper.rooms.Where(r => r != null).ToList();
                        InvalidateCache();

                        Debug.Log($"[RoomDatabase] JSON에서 {rooms.Count}개의 방 로드됨");

#if UNITY_EDITOR
                        EditorUtility.SetDirty(this);
#endif
                    }
                }
                else
                {
                    Debug.LogWarning($"[RoomDatabase] JSON 파일을 찾을 수 없음: {path}");
                    CreateSampleData();
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] JSON 로드 오류: {e.Message}");
                CreateSampleData();
            }
        }

        /// <summary>
        /// 방 데이터를 JSON 파일로 저장
        /// </summary>
        public void SaveToJson(string jsonPath = null)
        {
            try
            {
                string path = jsonPath ?? Path.Combine(Application.dataPath, "Resources", jsonFilePath);

                RoomDataWrapper wrapper = new RoomDataWrapper { rooms = rooms?.ToArray() ?? new RoomData[0] };
                string jsonContent = JsonUtility.ToJson(wrapper, true);

                // 디렉토리가 없으면 생성
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(path, jsonContent);
                Debug.Log($"[RoomDatabase] JSON으로 {rooms?.Count ?? 0}개의 방 저장됨");
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] JSON 저장 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 샘플 데이터 생성
        /// </summary>
        private void CreateSampleData()
        {
            try
            {
                if (rooms == null)
                {
                    rooms = new List<RoomData>();
                }

                rooms.Clear();

                var sampleRooms = new[]
                {
                    new RoomData
                    {
                        roomId = "room_001",
                        roomTitle = "우주 정거장 탈출",
                        roomDescription = "국제 우주 정거장에서 발생한 긴급 상황!\n산소가 부족해지기 전에 탈출 포드를 찾아 지구로 귀환하세요.",
                        themeName = "우주선",
                        likeCount = 1250,
                        playCount = 5420,
                        commentCount = 342,
                        difficulty = Difficulty.hard,
                        currentPlayers = 42,
                        creatorName = "SpaceExplorer",
                        createdDate = DateTime.Now.AddDays(-30),
                        lastUpdated = DateTime.Now.AddDays(-2)
                    },
                    new RoomData
                    {
                        roomId = "room_002",
                        roomTitle = "버려진 물류창고의 비밀",
                        roomDescription = "한밤중 물류창고에 갇혔습니다.\n이상한 소리와 함께 움직이는 그림자들... 과연 무사히 탈출할 수 있을까요?",
                        themeName = "물류창고",
                        likeCount = 890,
                        playCount = 3200,
                        commentCount = 156,
                        difficulty = Difficulty.normal,
                        currentPlayers = 28,
                        creatorName = "WarehouseMaster",
                        createdDate = DateTime.Now.AddDays(-15),
                        lastUpdated = DateTime.Now.AddDays(-1)
                    },
                    new RoomData
                    {
                        roomId = "room_003",
                        roomTitle = "빅토리아 저택의 유산",
                        roomDescription = "1890년 런던, 수상한 유산 상속.\n저택에 숨겨진 보물을 찾기 위해서는 퍼즐을 풀어야 합니다.",
                        themeName = "빅토리아",
                        likeCount = 2100,
                        playCount = 8900,
                        commentCount = 523,
                        difficulty = Difficulty.easy,
                        currentPlayers = 67,
                        creatorName = "VictorianLady",
                        createdDate = DateTime.Now.AddDays(-60),
                        lastUpdated = DateTime.Now.AddDays(-10)
                    },
                    new RoomData
                    {
                        roomId = "room_004",
                        roomTitle = "정신병동 404호",
                        roomDescription = "폐쇄된 정신병원의 404호실.\n이곳에서 일어난 미스터리한 사건의 진실을 밝혀내세요.",
                        themeName = "정신병동",
                        likeCount = 3450,
                        playCount = 12300,
                        commentCount = 789,
                        difficulty = Difficulty.hard,
                        currentPlayers = 89,
                        creatorName = "DoctorX",
                        createdDate = DateTime.Now.AddDays(-45),
                        lastUpdated = DateTime.Now.AddDays(-5)
                    },
                    new RoomData
                    {
                        roomId = "room_005",
                        roomTitle = "고대 신전의 저주",
                        roomDescription = "잊혀진 문명의 신전 깊숙한 곳.\n보물을 찾되, 저주를 조심하세요!",
                        themeName = "고대신전",
                        likeCount = 567,
                        playCount = 2100,
                        commentCount = 98,
                        difficulty = Difficulty.normal,
                        currentPlayers = 15,
                        creatorName = "ArcheoHunter",
                        createdDate = DateTime.Now.AddDays(-7),
                        lastUpdated = DateTime.Now.AddHours(-12)
                    }
                };

                rooms.AddRange(sampleRooms);
                InvalidateCache();

#if UNITY_EDITOR
                EditorUtility.SetDirty(this);
#endif

                Debug.Log($"[RoomDatabase] 샘플 데이터 생성 완료: {rooms.Count}개의 방");
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] 샘플 데이터 생성 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 통계 정보 가져오기
        /// </summary>
        public DatabaseStats GetStats()
        {
            try
            {
                var stats = new DatabaseStats();

                if (rooms != null)
                {
                    stats.totalRooms = rooms.Count;
                    stats.totalLikes = rooms.Sum(r => r?.likeCount ?? 0);
                    stats.totalPlays = rooms.Sum(r => r?.playCount ?? 0);
                    stats.averageRating = rooms.Count > 0 ? (float)stats.totalLikes / rooms.Count : 0f;
                }

                if (themes != null)
                {
                    stats.totalThemes = themes.Count;
                }

                return stats;
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] 통계 가져오기 오류: {e.Message}");
                return new DatabaseStats();
            }
        }

        /// <summary>
        /// JSON 직렬화를 위한 래퍼 클래스
        /// </summary>
        [Serializable]
        private class RoomDataWrapper
        {
            public RoomData[] rooms;
        }

        /// <summary>
        /// 데이터베이스 통계 클래스
        /// </summary>
        [Serializable]
        public class DatabaseStats
        {
            public int totalRooms;
            public int totalThemes;
            public int totalLikes;
            public int totalPlays;
            public float averageRating;
        }

        /// <summary>
        /// 에디터에서 초기화
        /// </summary>
        private void OnEnable()
        {
            try
            {
                if (themes == null || themes.Count == 0)
                {
                    themes = new List<ThemeData>(ThemeData.GetDefaultThemes());
                }

                // 방 데이터가 없으면 샘플 데이터 생성
                if (rooms == null || rooms.Count == 0)
                {
                    CreateSampleData();
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomDatabase] OnEnable 오류: {e.Message}");
            }
        }

        private void OnDestroy()
        {
            InvalidateCache();
        }

        public void AddRooms(IEnumerable<UI.Data.RoomData> newRooms)
        {
            if (newRooms == null) return;
            foreach (var room in newRooms)
            {
                AddRoom(room);
            }
        }
    }
}