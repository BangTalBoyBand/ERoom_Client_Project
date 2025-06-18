using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

namespace UI.Data
{
    /// <summary>
    /// 모든 방 데이터를 관리하는 ScriptableObject 데이터베이스
    /// </summary>
    [CreateAssetMenu(fileName = "RoomDatabase", menuName = "Escape Games/Room Database")]
    public class RoomDatabase : ScriptableObject
    {
        [Header("방 목록")] 
        [SerializeField] private List<RoomData> rooms = new List<RoomData>();

        [Header("테마 목록")] 
        [SerializeField] private List<ThemeData> themes = new List<ThemeData>();

        [Header("데이터베이스 설정")] 
        [SerializeField] private string jsonFilePath = "RoomData/rooms.json";

        /// <summary>
        /// 모든 방 목록 가져오기
        /// </summary>
        public List<RoomData> GetAllRooms()
        {
            return new List<RoomData>(rooms);
        }

        /// <summary>
        /// 모든 테마 목록 가져오기
        /// </summary>
        public List<ThemeData> GetAllThemes()
        {
            if (themes == null || themes.Count == 0)
            {
                themes = new List<ThemeData>(ThemeData.GetDefaultThemes());
            }

            return new List<ThemeData>(themes);
        }

        /// <summary>
        /// 특정 테마의 방만 필터링
        /// </summary>
        public List<RoomData> GetRoomsByTheme(string themeName)
        {
            return rooms.Where(room => room.themeName == themeName).ToList();
        }

        /// <summary>
        /// 난이도별 방 필터링
        /// </summary>
        public List<RoomData> GetRoomsByDifficulty(Difficulty difficulty)
        {
            return rooms.Where(room => room.difficulty == difficulty).ToList();
        }

        /// <summary>
        /// 인기순 정렬 (좋아요 수 기준)
        /// </summary>
        public List<RoomData> GetRoomsSortedByPopularity()
        {
            return rooms.OrderByDescending(room => room.likeCount).ToList();
        }

        /// <summary>
        /// 최신순 정렬
        /// </summary>
        public List<RoomData> GetRoomsSortedByDate()
        {
            return rooms.OrderByDescending(room => room.createdDate).ToList();
        }

        /// <summary>
        /// 플레이 횟수순 정렬
        /// </summary>
        public List<RoomData> GetRoomsSortedByPlayCount()
        {
            return rooms.OrderByDescending(room => room.playCount).ToList();
        }

        /// <summary>
        /// 방 검색 기능 (제목, 설명)
        /// </summary>
        public List<RoomData> SearchRooms(string keyword)
        {
            if (string.IsNullOrEmpty(keyword))
                return GetAllRooms();

            keyword = keyword.ToLower();
            return rooms.Where(room =>
                room.roomTitle.ToLower().Contains(keyword) ||
                room.roomDescription.ToLower().Contains(keyword)
            ).ToList();
        }

        /// <summary>
        /// 방 추가
        /// </summary>
        public void AddRoom(RoomData newRoom)
        {
            if (newRoom != null && !string.IsNullOrEmpty(newRoom.roomId))
            {
                // 중복 체크
                if (!rooms.Any(r => r.roomId == newRoom.roomId))
                {
                    rooms.Add(newRoom);
#if UNITY_EDITOR
                    EditorUtility.SetDirty(this);
#endif
                }
                else
                {
                    Debug.LogWarning($"Room with ID {newRoom.roomId} already exists!");
                }
            }
        }

        /// <summary>
        /// 방 제거
        /// </summary>
        public bool RemoveRoom(string roomId)
        {
            var room = rooms.FirstOrDefault(r => r.roomId == roomId);
            if (room != null)
            {
                rooms.Remove(room);
#if UNITY_EDITOR
                EditorUtility.SetDirty(this);
#endif
                return true;
            }

            return false;
        }

        /// <summary>
        /// JSON 파일에서 방 데이터 로드
        /// </summary>
        public void LoadFromJson(string jsonPath = null)
        {
            string path = jsonPath ?? Path.Combine(Application.dataPath, "Resources", jsonFilePath);

            if (File.Exists(path))
            {
                try
                {
                    string jsonContent = File.ReadAllText(path);
                    RoomDataWrapper wrapper = JsonUtility.FromJson<RoomDataWrapper>(jsonContent);

                    if (wrapper != null && wrapper.rooms != null)
                    {
                        rooms = wrapper.rooms.ToList();
                        Debug.Log($"Loaded {rooms.Count} rooms from JSON");

#if UNITY_EDITOR
                        EditorUtility.SetDirty(this);
#endif
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"Failed to load rooms from JSON: {e.Message}");
                }
            }
            else
            {
                Debug.LogWarning($"JSON file not found at: {path}");
                CreateSampleData();
            }
        }

        /// <summary>
        /// 방 데이터를 JSON 파일로 저장
        /// </summary>
        public void SaveToJson(string jsonPath = null)
        {
            string path = jsonPath ?? Path.Combine(Application.dataPath, "Resources", jsonFilePath);

            try
            {
                RoomDataWrapper wrapper = new RoomDataWrapper { rooms = rooms.ToArray() };
                string jsonContent = JsonUtility.ToJson(wrapper, true);

                // 디렉토리가 없으면 생성
                var directory = Path.GetDirectoryName(path);
                if (!Directory.Exists(directory) && directory != null)
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(path, jsonContent);
                Debug.Log($"Saved {rooms.Count} rooms to JSON");
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to save rooms to JSON: {e.Message}");
            }
        }

        /// <summary>
        /// 샘플 데이터 생성
        /// </summary>
        private void CreateSampleData()
        {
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
                    difficulty = Difficulty.Hard,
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
                    difficulty = Difficulty.Medium,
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
                    difficulty = Difficulty.Easy,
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
                    difficulty = Difficulty.Hard,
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
                    difficulty = Difficulty.Medium,
                    currentPlayers = 15,
                    creatorName = "ArcheoHunter",
                    createdDate = DateTime.Now.AddDays(-7),
                    lastUpdated = DateTime.Now.AddHours(-12)
                }
            };

            rooms.AddRange(sampleRooms);

#if UNITY_EDITOR
            EditorUtility.SetDirty(this);
#endif

            Debug.Log($"[RoomDatabase] 샘플 데이터 생성 완료: {rooms.Count}개의 방");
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
        /// 에디터에서 초기화
        /// </summary>
        private void OnEnable()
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
    }
}