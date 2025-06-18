using Firebase.Firestore;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Threading.Tasks;
using System.Linq;

namespace Manager
{
    public class RoomListDownloadManager : MonoBehaviour
    {
        #region Singleton

        private static RoomListDownloadManager _instance;

        public static RoomListDownloadManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<RoomListDownloadManager>();
                }

                return _instance;
            }
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this.gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(this.gameObject);
        }

        #endregion

        private FirebaseFirestore _db;

        public void OnFirebaseReady()
        {
            _db = FirebaseFirestore.DefaultInstance;
            Debug.Log("RoomListDownloadManager 초기화 완료");
        }
        
        public async Task<List<Dictionary<string, object>>> DownloadRoomLogsCollection()
        {
            if (_db == null)
            {
                Debug.LogError("❌ Firestore가 초기화되지 않았습니다!");
                return new List<Dictionary<string, object>>();
            }

            try
            {
                CollectionReference collection = _db.Collection("Room_logs");
                QuerySnapshot snapshot = await collection.GetSnapshotAsync();

                var roomList = new List<Dictionary<string, object>>();

                foreach (DocumentSnapshot document in snapshot.Documents)
                {
                    if (document.Exists)
                    {
                        var roomData = document.ToDictionary();
                        roomData["documentId"] = document.Id;
                        roomList.Add(roomData);
                    }
                }

                Debug.Log($"✅ Room_Logs 컬렉션에서 방 {roomList.Count}개 다운로드 완료");
                return roomList;
            }
            catch (Exception ex)
            {
                Debug.LogError($"❌ Room_Logs 다운로드 실패: {ex.Message}");
                return new List<Dictionary<string, object>>();
            }
        }

        public async Task<List<Dictionary<string, object>>> DownloadRoomsWithSpecificFields(params string[] fieldNames)
        {
            if (_db == null)
            {
                Debug.LogError("❌ Firestore가 초기화되지 않았습니다!");
                return new List<Dictionary<string, object>>();
            }

            if (fieldNames == null || fieldNames.Length == 0)
            {
                Debug.LogError("❌ 요청할 필드를 지정해주세요!");
                return new List<Dictionary<string, object>>();
            }

            try
            {
                CollectionReference collection = _db.Collection("Room_logs");

                // 특정 필드만 선택하여 쿼리
                QuerySnapshot snapshot = await collection.GetSnapshotAsync();

                var roomList = new List<Dictionary<string, object>>();

                foreach (DocumentSnapshot document in snapshot.Documents)
                {
                    if (document.Exists)
                    {
                        var roomData = new Dictionary<string, object>();
                        roomData["documentId"] = document.Id;

                        // 요청된 필드만 추가
                        foreach (string fieldName in fieldNames)
                        {
                            if (document.ContainsField(fieldName))
                            {
                                roomData[fieldName] = document.GetValue<object>(fieldName);
                            }
                            else
                            {
                                roomData[fieldName] = null;
                            }
                        }

                        roomList.Add(roomData);
                    }
                }

                Debug.Log($"✅ 특정 필드({string.Join(", ", fieldNames)}) {roomList.Count}개 다운로드 완료");
                return roomList;
            }
            catch (Exception ex)
            {
                Debug.LogError($"❌ 특정 필드 다운로드 실패: {ex.Message}");
                return new List<Dictionary<string, object>>();
            }
        }


        public async Task<List<Dictionary<string, object>>> ProcessClientRequest(string requestJson)
        {
            try
            {
                // JSON에서 요청 필드 파싱
                var requestData = JsonUtility.FromJson<ClientRequest>(requestJson);

                if (requestData.fields == null || requestData.fields.Length == 0)
                {
                    Debug.LogError("❌ 요청할 필드가 없습니다!");
                    return new List<Dictionary<string, object>>();
                }

                Debug.Log($"🔍 클라이언트 요청 필드: {string.Join(", ", requestData.fields)}");

                return await DownloadRoomsWithSpecificFields(requestData.fields);
            }
            catch (Exception ex)
            {
                Debug.LogError($"❌ 클라이언트 요청 처리 실패: {ex.Message}");
                return new List<Dictionary<string, object>>();
            }
        }

        // 클라이언트 요청 데이터 구조
        [System.Serializable]
        public class ClientRequest
        {
            public string[] fields;
        }

    }
}


// // 클라이언트에서 사용 가이드
// public class GameClient : MonoBehaviour
// {
//     async void RequestData()
//     {
//         // 직접 RoomListDownloadManager 사용
//         string request = @"{""fields"": [""puid"", ""uuid"", ""date""]}";
//         var rooms = await RoomListDownloadManager.Instance.ProcessClientRequest(request);
        
//         // 또는 직접 필드 지정
//         var rooms2 = await RoomListDownloadManager.Instance.DownloadRoomsWithSpecificFields("puid", "uuid", "date");
//     }
// }