using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase.Firestore;
using UnityEngine;
using Newtonsoft.Json;
using UnityEngine.Networking;
using System.Linq;


namespace Manager
{
    public class UploadJsonRoom : MonoBehaviour
    {
        public async Task GetRoomJsonFromServer(string url)
        {
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                await request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    string json = request.downloadHandler.text;
                    await SaveRoomFromServerJson(json); // 여기서 json을 전달
                }
                else
                {
                    Debug.LogError("서버에서 JSON을 받아오지 못했습니다: " + request.error);
                }
            }
        }
        // 서버에서 받은 JSON 문자열을 받아서 처리
        public async Task SaveRoomFromServerJson(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogError("서버에서 받은 JSON 데이터가 없습니다.");
                return;
            }

            // 1. 역직렬화
            JsonRoom room = JsonConvert.DeserializeObject<JsonRoom>(json);
            if (room == null)
            {
                Debug.LogError("역직렬화에 실패했습니다.");
                return;
            }

            // 2. log_ 도큐먼트 불러오기 (가장 최근 것)
            QuerySnapshot logs = await FirebaseFirestore.DefaultInstance
                .Collection("Room")
                .WhereEqualTo("RoomId", room.Ruid)
                .OrderByDescending("LastUpdated")
                .Limit(1)
                .GetSnapshotAsync();

            Dictionary<string, object> logData = new Dictionary<string, object>();

            if (logs.Count > 0)
            {
                // IEnumerable<DocumentSnapshot>에서 첫 번째 도큐먼트 안전하게 가져오기
                var doc = logs.Documents.FirstOrDefault();
                if (doc != null)
                {
                    logData = doc.ToDictionary();
                    logData["LastUpdated"] = Timestamp.GetCurrentTimestamp();
                    logData["Action"] = "modified";

                    string prevTheme = logData.ContainsKey("Theme") ? logData["Theme"] as string : null;
                    if (prevTheme != room.Theme)
                        logData["Theme"] = room.Theme;

                    string prevDifficulty = logData.ContainsKey("Difficulty") ? logData["Difficulty"] as string : null;
                    if (prevDifficulty != room.Difficulty)
                        logData["Difficulty"] = room.Difficulty;

                    List<string> prevKeywords = logData.ContainsKey("Keywords") ? (logData["Keywords"] as List<object>)?.ConvertAll(o => o.ToString()) : null;
                    bool keywordsChanged = prevKeywords == null || !prevKeywords.SequenceEqual(room.Keywords ?? new List<string>());
                    if (keywordsChanged)
                        logData["Keywords"] = room.Keywords;

                    int prevVersion = logData.ContainsKey("Version") && logData["Version"] is long l ? (int)l : (logData.ContainsKey("Version") && logData["Version"] is int i ? i : 0);
                    logData["Version"] = prevVersion + 1;
                }
            }
            else
            {
                // 최초 생성 시
                logData["RoomId"] = room.Ruid;
                logData["Action"] = "created";
                logData["Crerated"] = Timestamp.GetCurrentTimestamp();
                logData["RoomTitle"] = room.Theme;
            }

            // 3. log_로 저장 (타임스탬프 포함)
            string logDocId = $"log_{room.Ruid}_{DateTime.UtcNow:yyyy-MM-dd_HH:mm:ss}";
            await FirebaseFirestore.DefaultInstance
                .Collection("Room")
                .Document(logDocId)
                .SetAsync(logData);

            room.Theme = ConvertThemeToEnglish(room.Theme);

            // 4. data_는 항상 최신 상태로 한 개만 유지
            string dataDocId = $"data_{room.Ruid}";
            await FirebaseFirestore.DefaultInstance
                .Collection("Room")
                .Document(dataDocId)
                .SetAsync(room);

            Debug.Log("Room 데이터가 log_와 data_로 모두 저장되었습니다.");
        }

        private static readonly Dictionary<string, string> ThemeKoreanToEnglish = new Dictionary<string, string>
        {
            { "빅토리아", "victorian" },
            { "우주선", "spaceship" },
            { "물류창고", "warehouse" },
            { "정신병동", "asylum" },
            { "고대신전", "ancient_temple" },
            { "연구소", "laboratory" },
            { "저택", "mansion" },
            { "학교", "school" }
        };

        private string ConvertThemeToEnglish(string koreanTheme)
        {
            if (ThemeKoreanToEnglish.TryGetValue(koreanTheme, out string english))
                return english;
            return koreanTheme;
        }
    }
}