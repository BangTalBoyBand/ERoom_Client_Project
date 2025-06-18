using System;
using System.Text;
using UnityEngine;
using Firebase.Firestore;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;using Palmmedia.ReportGenerator.Core;

namespace Manager
{
    public class RoomDataManager : MonoBehaviour
    {
        #region Singleton
        private static RoomDataManager _instance;

        public static RoomDataManager Instance
        { 
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<RoomDataManager>();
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

        private FirebaseFirestore _db;

        public void OnFirebaseReady()
        {
            _db = FirebaseFirestore.DefaultInstance;
            Debug.Log("✅ RoomDataManager 초기화 완료");
        }

        /// <summary>
        /// 최종 완성된 방 데이터를 Room_Data 컬렉션에 저장
        /// </summary>
        public async Task SaveFinalRoomData(string jsonData)
        {
            if (_db == null)
            {
                Debug.LogError("❌ Firestore가 초기화되지 않았습니다!");
                return;
            }

            try
            {
                Debug.Log("🔥 최종 방 데이터 저장 시작");
                
                var jsonObject = JObject.Parse(jsonData);
                
                if (jsonObject["ruid"] == null)
                {
                    Debug.LogError("❌ JSON에 필수 필드(ruid)가 없습니다!");
                    return;
                }

                string ruid = jsonObject["ruid"].ToString();
                string theme = jsonObject["theme"]?.ToString() ?? "unknown";

                var firestoreData = ConvertJObjectToFirestoreCompatible(jsonObject);
                
                // 최종 데이터 메타정보 추가
                firestoreData["final_saved_at"] = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss UTC");
                firestoreData["data_type"] = "final_room_data";

                CollectionReference collection = _db.Collection("Room_Data");
                await collection.Document(ruid).SetAsync(firestoreData);

                Debug.Log($"✅ 최종 방 데이터 저장 완료: {ruid} (테마: {theme})");
            }
            catch (Exception ex)
            {
                Debug.LogError($"❌ 최종 방 데이터 저장 실패: {ex.Message}");
            }
        }

        /// <summary>
        /// Room_Data에서 최종 완성된 방 데이터 로드
        /// </summary>
        public async Task<string> LoadFinalRoomData(string ruid)
        {
            if (_db == null)
            {
                Debug.LogError("❌ Firestore가 초기화되지 않았습니다!");
                return null;
            }

            try
            {
                DocumentReference docRef = _db.Collection("Room_Data").Document(ruid);
                DocumentSnapshot snapshot = await docRef.GetSnapshotAsync();

                if (!snapshot.Exists)
                {
                    Debug.LogWarning($"⚠️ 최종 방 데이터를 찾을 수 없습니다: {ruid}");
                    return null;
                }

                var data = snapshot.ToDictionary();
                string jsonData = JsonConvert.SerializeObject(data, Formatting.Indented);

                Debug.Log($"✅ 최종 방 데이터 로드 완료: {ruid}");
                return jsonData;
            }
            catch (Exception ex)
            {
                Debug.LogError($"❌ 최종 방 데이터 로드 실패: {ex.Message}");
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
    }
}
