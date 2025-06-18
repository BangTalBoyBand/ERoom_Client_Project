using Firebase.Firestore;
using System.Collections.Generic;
using UnityEngine;
using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Manager
{
    public class FirestoreRoomLogManager : MonoBehaviour
    {
        #region Singleton
        private static FirestoreRoomLogManager _instance;

        public static FirestoreRoomLogManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<FirestoreRoomLogManager>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("FirestoreRoomManager");
                        _instance = go.AddComponent<FirestoreRoomLogManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        #endregion

        #region Fields
        private FirebaseFirestore _db;
        public event System.Action<string> OnRoomLogged;
        #endregion

        #region Initialization
        public void OnFirebaseReady()
        {
            _db = FirebaseFirestore.DefaultInstance;
            Debug.Log("✅ FirestoreRoomManager 초기화 완료");
        }
        #endregion

        #region 방 로그 저장 (모든 변화 기록)
        public async void SaveJsonFileToFirestore(string jsonFilePath)
        {
            if (_db == null)
            {
                Debug.LogError("❌ Firestore가 초기화되지 않았습니다!");
                return;
            }

            try
            {
                string jsonContent = System.IO.File.ReadAllText(jsonFilePath);
                await LogRoomAction(jsonContent, "file_upload");
            }
            catch (Exception e)
            {
                Debug.LogError($"❌ 파일 읽기 실패: {e.Message}");
            }
        }

        /// <summary>
        /// 방 생성/수정 등의 모든 액션을 Room_Logs에 기록
        /// </summary>
        public async System.Threading.Tasks.Task LogRoomAction(string jsonString, string actionType = "unknown")
        {
            if (_db == null)
            {
                Debug.LogError("❌ Firestore가 초기화되지 않았습니다!");
                return;
            }

            try
            {
                Debug.Log($"📝 방 액션 로그 시작 - 액션: {actionType}");
                
                var jsonData = JObject.Parse(jsonString);

                string ruid = jsonData["ruid"]?.ToString() ?? "unknown";
                string theme = jsonData["theme"]?.ToString() ?? "unknown";

                var firestoreData = ConvertJObjectToFirestoreCompatible(jsonData);
                
                // 로그 메타정보 추가
                firestoreData["logged_at"] = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss UTC");
                firestoreData["action_type"] = actionType;
                firestoreData["data_type"] = "room_log";

                CollectionReference collection = _db.Collection("Room_Logs");
                string timestampId = $"{ruid}_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{actionType}";
                
                await collection.Document(timestampId).SetAsync(firestoreData);

                Debug.Log($"✅ 방 액션 로그 완료: {ruid} - {actionType}");
                OnRoomLogged?.Invoke(ruid);
            }
            catch (JsonException ex)
            {
                Debug.LogError($"❌ JSON 파싱 실패: {ex.Message}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"❌ Room_Logs 저장 실패: {ex.Message}");
            }
        }

        /// <summary>
        /// 특정 방의 모든 로그 조회
        /// </summary>
        public async System.Threading.Tasks.Task<List<Dictionary<string, object>>> GetRoomLogs(string ruid)
        {
            if (_db == null)
            {
                Debug.LogError("❌ Firestore가 초기화되지 않았습니다!");
                return null;
            }

            try
            {
                CollectionReference collection = _db.Collection("Room_Logs");
                Query query = collection.WhereEqualTo("ruid", ruid).OrderBy("logged_at");
                QuerySnapshot snapshot = await query.GetSnapshotAsync();

                var logs = new List<Dictionary<string, object>>();
                foreach (DocumentSnapshot document in snapshot.Documents)
                {
                    logs.Add(document.ToDictionary());
                }

                Debug.Log($"✅ 방 로그 조회 완료: {ruid} - {logs.Count}개");
                return logs;
            }
            catch (Exception ex)
            {
                Debug.LogError($"❌ 방 로그 조회 실패: {ex.Message}");
                return null;
            }
        }

        private Dictionary<string, object> ConvertJObjectToFirestoreCompatible(JObject jObject)
        {
            var result = new Dictionary<string, object>();

            foreach (var property in jObject.Properties())
            {
                result[property.Name] = ConvertJTokenValue(property.Value);
            }

            return result;
        }

        private object ConvertJTokenValue(JToken token)
        {
            switch (token.Type)
            {
                case JTokenType.Object:
                    return ConvertJObjectToFirestoreCompatible((JObject)token);
                case JTokenType.Array:
                    var list = new List<object>();
                    foreach (var item in (JArray)token)
                    {
                        list.Add(ConvertJTokenValue(item));
                    }
                    return list;
                case JTokenType.String:
                    return token.ToString();
                case JTokenType.Integer:
                    return token.ToObject<long>();
                case JTokenType.Float:
                    return token.ToObject<double>();
                case JTokenType.Boolean:
                    return token.ToObject<bool>();
                case JTokenType.Null:
                    return null;
                default:
                    return token.ToString(Formatting.None);
            }
        }
        #endregion
    }
}