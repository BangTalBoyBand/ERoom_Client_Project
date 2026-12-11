using System;
using System.Collections;
using System.Collections.Generic;
using Manager;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UI.Data;
using RoomData = Manager.RoomData;

namespace RoomCreateScripts
{
    public class RoomParamManager : MonoBehaviour
    {
        public static RoomParamManager Instance { get; private set; }
        
        [Header("Test Mode")]
        [SerializeField] private bool isLocalTestMode = true;
        
        public bool IsLocalTestMode => isLocalTestMode;
        
        // 최종 수신된 JSON 데이터를 저장할 공용 변수
        public string FinalRoomJson { get; private set; }
        
        [Header("Dependencies")]
        // [Tooltip("실제 스크립트 스폰을 담당하는 컴포넌트")]
        // [SerializeField] private AutoScriptSpawner autoScriptSpawner;
        [Tooltip("(선택) Firestore 로깅을 위한 매니저")]
        [SerializeField] private FirestoreRoomLogManager _firestoreRoomLogManager;
        [Tooltip("(선택) 최종 방 데이터를 저장하기 위한 매니저")]
        [SerializeField] private RoomDataManager _roomDataManager;

        [Header("API Configuration")]
        [SerializeField] private string apiRoomCreateUrl = "http://192.168.0.248:8080/room/create";
        [SerializeField] private string pollRoomResultUrl = "http://192.168.0.248:8080/room/result?ruid=";
        [SerializeField] private string authToken; // 인스펙터에서 토큰을 설정 // ✅ 실제 폴링 API 주소로 변경하세요.
        
        [SerializeField] private RoomData roomData;

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void SetRoomData(UI.Data.RoomData newRoom)
        {
            var newRoomData = new RoomData()
            {
                RoomId = newRoom.roomId,
                RoomTitle = newRoom.roomTitle,
                RoomDescription = newRoom.roomDescription,
                Theme = newRoom.themeName,
                Difficulty = newRoom.difficulty.ToString(),
                Keywords = newRoom.keywords,
                LikeCount = newRoom.likeCount,
                PlayCount = newRoom.playCount,
                Thumbnail = newRoom.thumbnail != null ? TextureConverter.Texture2DToBase64(newRoom.thumbnail) : null,
                CreatedDate =  Firebase.Firestore.Timestamp.FromDateTime(newRoom.createdDate),
                LastUpdated = Firebase.Firestore.Timestamp.FromDateTime(newRoom.lastUpdated),
            };
            roomData = newRoomData;
        }

        public void SetFinalRoomJson(string json)
        {
            FinalRoomJson = json;
        }
        
        public string GetRoomId()
        {
            return roomData?.RoomId;
        }

        public string GetRoomTheme()
        {
            return roomData?.Theme;
        }

        public string GetRoomDifficulty()
        {
            return roomData?.Difficulty;
        }

        public List<string> GetRoomKeywords()
        {
            return roomData?.Keywords;
        }
        
        /// <summary>
        /// 방 생성 프로세스를 시작하는 메인 메서드. UI에서 이 메서드를 호출합니다.
        /// </summary>
        public void StartRoomCreationProcess(Action<string> onFailure)
        {
            if (isLocalTestMode)
            {
                // 로컬 테스트 모드 로직
                StartCoroutine(LoadLocalDataAndProceed());
                return;
            }
            
            // 1. 내부의 roomData가 설정되었는지 확인
            if (roomData == null)
            {
                string error = "방 생성 정보(RoomData)가 설정되지 않았습니다.";
                Debug.LogError($"[RoomParamManager] {error}");
                onFailure?.Invoke(error);
                return;
            }
            
            if (!ThemeDatabase.Themes.TryGetValue(roomData.Theme, out List<ExistingObject> selectedObjects))
            {
                string error = $"'{roomData.Theme}'에 해당하는 테마를 ThemeDatabase에서 찾을 수 없습니다.";
                Debug.LogError($"[RoomParamManager] {error}");
                onFailure?.Invoke(error);
                return;
            }
            
            // 3. 내부 데이터를 사용하여 서버에 보낼 페이로드 생성
            var payload = new
            {
                uuid = "user-12345-session-67890", // 실제 유저 ID로 교체 필요
                theme = roomData.Theme,
                keywords = roomData.Keywords,
                difficulty = roomData.Difficulty.ToString().ToLower(),
                existing_objects = selectedObjects
            };
            
            string jsonPayload = JsonConvert.SerializeObject(payload, Formatting.None);

            // 4. 로딩 씬으로 전환하고 네트워크 코루틴 시작
            SceneManager.LoadScene("loadingScene");
            StartCoroutine(SendCreateRoomCoroutine(jsonPayload, onFailure));
        }
        
        private IEnumerator LoadLocalDataAndProceed()
        {
            var handle = Addressables.LoadAssetAsync<TextAsset>("interactiveObjectAddedJsonData6.json");
            yield return handle;

            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
            {
                FinalRoomJson = handle.Result.text;
                SceneManager.LoadScene("roomCreateScene");
            }
            else
            {
                Debug.LogError("로컬 테스트 데이터 로드 실패: interactiveObjectAddedJsonData6.json");
            }
        }
        
        private IEnumerator SendCreateRoomCoroutine(string json, Action<string> onFailure)
        {
            using var req = new UnityWebRequest(apiRoomCreateUrl, "POST")
            {
                uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer(),
            };
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Authorization", authToken);

            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                string error = $"❌ Room 생성 실패: {req.error}";
                Debug.LogError(error);
                onFailure?.Invoke(error);
                yield break;
            }

            var responseText = req.downloadHandler.text;
            var ruid = ExtractRuid(responseText);

            if (!string.IsNullOrEmpty(ruid))
            {
                Debug.Log($"Room 생성 요청 성공. ruid: {ruid}");
                // PollRoomResult 코루틴은 여기서 한 번만 호출합니다. (버그 수정)
                yield return StartCoroutine(PollRoomResultCoroutine(ruid, onFailure));
            }
            else
            {
                string error = "ruid 추출 실패";
                Debug.LogError(error + " | 서버 응답: " + responseText);
                onFailure?.Invoke(error);
            }
        }
        private IEnumerator PollRoomResultCoroutine(string ruid, Action<string> onFailure)
        {
            string pollUrl = pollRoomResultUrl + ruid;

            while (true)
            {
                using var pollReq = UnityWebRequest.Get(pollUrl);
                pollReq.SetRequestHeader("Authorization", authToken);
                yield return pollReq.SendWebRequest();

                if (pollReq.result != UnityWebRequest.Result.Success)
                {
                    string error = $"❌ 폴링 요청 실패: {pollReq.error}";
                    Debug.LogError(error);
                    onFailure?.Invoke(error);
                    yield break;
                }

                string resultJson = pollReq.downloadHandler.text;
                var statusObj = JsonConvert.DeserializeObject<Dictionary<string, string>>(resultJson);
                // 더 안정적인 파싱을 위해 JSON 객체로 변환하여 상태를 확인하는 것을 권장합니다.
                // 예: var statusObj = JsonConvert.DeserializeObject<Dictionary<string, string>>(resultJson);
                // if (statusObj.TryGetValue("status", out var status) && status == "processing") ...

                if (statusObj.TryGetValue("status", out var status) && status == "processing")
                {
                    Debug.Log("⏳ 아직 처리 중... 1초 후 재요청...");
                    yield return new WaitForSeconds(1f);
                    continue;
                }

                if (statusObj.TryGetValue("success", out var success) && success == "true")
                {
                    Debug.Log("✅ 방 생성 데이터 도착! AutoScriptSpawner로 전달");
                
                    // 1. 데이터를 공용 변수에 저장합니다.
                    FinalRoomJson = resultJson;

                    // 2. 최종 목적지인 RoomCreateScene을 로드합니다.
                    SceneManager.LoadScene("roomCreateScene");
                
                    // autoScriptSpawner.LoadAndSpawn(resultJson);

                    HandleSuccessfulRoomCreation(resultJson);
                
                    yield break; // 성공, 코루틴 종료
                }

                Debug.LogWarning("⚠️ 예상치 못한 응답. 다시 대기 후 요청. 응답: " + resultJson);
                yield return new WaitForSeconds(1f);
            }
        }
        private void HandleSuccessfulRoomCreation(string finalJson)
        {
            if (_firestoreRoomLogManager != null)
            {
                _ = _firestoreRoomLogManager.LogRoomAction(finalJson, "room_created");
                Debug.Log("Room_Logs에 저장 완료");
            }
            else
            {
                Debug.LogWarning("FirestoreRoomLogManager가 할당되지 않아 로그를 저장할 수 없습니다.");
            }

            if (_roomDataManager != null)
            {
                _ = _roomDataManager.SaveFinalRoomData(finalJson);
                Debug.Log("Room_Data에 저장 완료");
            }
            else
            {
                Debug.LogWarning("RoomDataManager가 할당되지 않아 최종 데이터를 저장할 수 없습니다.");
            }
        }

        private string ExtractRuid(string json)
        {
            try
            {
                var jsonObj = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
                return jsonObj.TryGetValue("ruid", out var ruid) ? ruid : null;
            }
            catch (Exception ex)
            {
                Debug.LogError($"❌ ruid 파싱 실패: {ex.Message}");
                return null;
            }
        }
        
        // JSON 파싱을 위한 간단한 헬퍼 클래스들
        [System.Serializable]
        private class RoomCreationResponse
        {
            public string ruid;
        }

        [System.Serializable]
        private class RoomStatusResponse
        {
            public string status;
            // ... 그 외 게임에 필요한 데이터들
        }
        
        /// <summary>
        /// 맵에 존재하는 단일 오브젝트의 데이터를 담는 클래스
        /// </summary>
        [System.Serializable]
        public class ExistingObject
        {
            public string name;
            public string id;
        }
        
        /// <summary>
        /// 테마별 오브젝트 목록 데이터를 Dictionary 형태로 저장하고 제공하는 클래스
        /// </summary>
        public static class ThemeDatabase
        {
            // 테마 이름(string)을 Key로, 오브젝트 리스트를 Value로 갖는 Dictionary
            // static readonly로 선언하여 어디서든 'ThemeDatabase.Themes'로 접근할 수 있습니다.
            public static readonly Dictionary<string, List<ExistingObject>> Themes = new Dictionary<string, List<ExistingObject>>
            {
                // 1. 판타지 던전 테마
                {
                    "surgery", new List<ExistingObject>
                    {
                        new ExistingObject { name = "ExitDoor", id = "door_001" },
                        new ExistingObject { name = "Altar", id = "altar_001" },
                        new ExistingObject { name = "Throne", id = "throne_001" },
                        new ExistingObject { name = "Scroll Rack", id = "scroll_rack_001" },
                        new ExistingObject { name = "Torch", id = "torch_001" },
                        new ExistingObject { name = "Ancient Tome", id = "tome_ancient_001" },
                        new ExistingObject { name = "Treasure Chest", id = "chest_treasure_001" }
                    }
                },

                // 2. SF 연구실 테마
                {
                    "garage", new List<ExistingObject>
                    {
                        new ExistingObject { name = "ExitDoor", id = "door_001" },
                        new ExistingObject { name = "Holographic Table", id = "table_holo_001" },
                        new ExistingObject { name = "Pilot Seat", id = "chair_pilot_001" },
                        new ExistingObject { name = "Data Console", id = "console_data_001" },
                        new ExistingObject { name = "Plasma Conduit", id = "lamp_plasma_001" },
                        new ExistingObject { name = "Data Pad", id = "datapad_001" },
                        new ExistingObject { name = "Stasis Pod", id = "pod_stasis_001" }
                    }
                },

                // 3. 유령의 저택 테마
                {
                    "victoria", new List<ExistingObject>
                    {
                        new ExistingObject { name = "ExitDoor", id = "door_001" },
                        new ExistingObject { name = "Seance Table", id = "table_seance_001" },
                        new ExistingObject { name = "Rocking Chair", id = "chair_rocking_001" },
                        new ExistingObject { name = "Dusty Bookshelf", id = "shelf_dusty_001" },
                        new ExistingObject { name = "Candelabra", id = "candelabra_001" },
                        new ExistingObject { name = "Cursed Grimoire", id = "book_cursed_001" },
                        new ExistingObject { name = "Grandfather Clock", id = "clock_grandpa_001" }
                    }
                },

                // 4. 현대적인 도서관 테마
                {
                    "horror", new List<ExistingObject>
                    {
                        new ExistingObject { name = "ExitDoor", id = "door_001" },
                        new ExistingObject { name = "Reading Desk", id = "desk_reading_001" },
                        new ExistingObject { name = "Office Chair", id = "chair_office_001" },
                        new ExistingObject { name = "Metal Bookshelf", id = "shelf_metal_001" },
                        new ExistingObject { name = "Desk Lamp", id = "lamp_desk_001" },
                        new ExistingObject { name = "Novel", id = "book_novel_001" },
                        new ExistingObject { name = "Computer", id = "computer_001" }
                    }
                },

                // 5. 스팀펑크 작업실 테마
                {
                    "warehouse", new List<ExistingObject>
                    {
                        new ExistingObject { name = "ExitDoor", id = "door_001" },
                        new ExistingObject { name = "Workbench", id = "workbench_001" },
                        new ExistingObject { name = "Mechanic's Stool", id = "stool_mech_001" },
                        new ExistingObject { name = "Blueprint Cabinet", id = "cabinet_blueprint_001" },
                        new ExistingObject { name = "Gas Lamp", id = "lamp_gas_001" },
                        new ExistingObject { name = "Inventor's Journal", id = "journal_inventor_001" },
                        new ExistingObject { name = "Boiler", id = "boiler_001" }
                    }
                },
                
                // 5. 스팀펑크 작업실 테마
                {
                    "funeral", new List<ExistingObject>
                    {
                        new ExistingObject { name = "ExitDoor", id = "door_001" },
                        new ExistingObject { name = "Workbench", id = "workbench_001" },
                        new ExistingObject { name = "Mechanic's Stool", id = "stool_mech_001" },
                        new ExistingObject { name = "Blueprint Cabinet", id = "cabinet_blueprint_001" },
                        new ExistingObject { name = "Gas Lamp", id = "lamp_gas_001" },
                        new ExistingObject { name = "Inventor's Journal", id = "journal_inventor_001" },
                        new ExistingObject { name = "Boiler", id = "boiler_001" }
                    }
                }
            };
        }
    }
}