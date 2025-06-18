using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using Manager;
using Newtonsoft.Json;
using UnityEngine.Networking;
using Calcatz.VNDetectiveGUI;
using UnityEngine.AddressableAssets;

namespace RoomCreateScripts
{
    public class RoomCreateDetailUIController : MonoBehaviour
    {
        private const string AuthToken = "testToken"; 
            
        [Header("api URL")]
        [SerializeField] private string apiQueueStatusUrl = "http://192.168.0.248:8080/queue/status";
        [SerializeField] private string apiRoomCreateUrl = "http://192.168.0.248:8080/room/create";
        
        
        [Header("UI References")]
        [SerializeField] private TMP_Text conceptText;
        [SerializeField] private RectTransform pointer;
        [SerializeField] private Button easyButton;
        [SerializeField] private Button normalButton;
        [SerializeField] private Button hardButton;
        [SerializeField] private TMP_InputField keywordInput;
        [SerializeField] private Button addKeywordButton;
        [SerializeField] private Transform keywordContainer;
        [SerializeField] private GameObject keywordPrefab;
        [SerializeField] private TMP_InputField descriptionInput;
        [SerializeField] private Button backButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private GameObject mapSelectUI;
        [SerializeField] private GameObject thisUI;
        
        [Header("Data")]
        public string room_name;
        public string room_difficulty = "easy";
        public string room_desc;
        public List<string> room_keywords = new List<string>();

        [Header ("AutoScriptSpawner")]
        [SerializeField] private AutoScriptSpawner autoScriptSpawner;
        
        [Header ("FirestoreRoomLogManager")]
        private FirestoreRoomLogManager _firestoreRoomLogManager;
        
        [Header ("RoomDataManager")]
        private RoomDataManager _roomDataManager;

        [Header("Config")]
        public Vector3 PointerOffSet = new Vector3(0f, 0f, 0f);

        private Dictionary<string, string> mapNameDict = new Dictionary<string, string>
        {
            { "수술실", "surgery" },
            { "창고", "garage" },
            { "빅토리아", "victoria" },
            { "정신병동", "horror" },
            { "물류창고", "warehouse" },
            { "영안실", "funeral" }
        };

        private void Start()
        {
            _firestoreRoomLogManager = FirestoreRoomLogManager.Instance;
            _roomDataManager = RoomDataManager.Instance;
            
            InitUI();

            easyButton.onClick.AddListener(() => SetDifficulty("easy", easyButton.transform));
            normalButton.onClick.AddListener(() => SetDifficulty("normal", normalButton.transform));
            hardButton.onClick.AddListener(() => SetDifficulty("hard", hardButton.transform));
            addKeywordButton.onClick.AddListener(AddKeyword);
            descriptionInput.onValueChanged.AddListener(desc => room_desc = desc);
            backButton.onClick.AddListener(BackToMapSelect);
            resetButton.onClick.AddListener(ResetFields);
        }

        private void InitUI()
        {
            // Set concept text
            if (mapNameDict.TryGetValue(room_name, out var engName))
            {
                conceptText.text = $"{room_name} 컨샙";
                room_name = engName;
            }

            // pointer.position = easyButton.transform.position - PointerOffSet;
            room_difficulty = "easy";
            room_desc = "";
            descriptionInput.text = "";
            ClearKeywords();
        }

        private void SetDifficulty(string difficulty, Transform buttonTransform)
        {
            room_difficulty = difficulty;
            pointer.position = buttonTransform.position - PointerOffSet;
        }

        private void AddKeyword()
        {
            var keyword = keywordInput.text.Trim();
            if (string.IsNullOrEmpty(keyword) || room_keywords.Contains(keyword)) return;

            var newKeyword = Instantiate(keywordPrefab, keywordContainer);
            newKeyword.GetComponentInChildren<TMP_Text>().text = keyword;

            var button = newKeyword.GetComponent<Button>();
            button.onClick.AddListener(() =>
            {
                room_keywords.Remove(keyword);
                Destroy(newKeyword.gameObject);
            });

            room_keywords.Add(keyword);
            keywordInput.text = "";
        }

        private void ClearKeywords()
        {
            foreach (Transform child in keywordContainer)
            {
                Destroy(child.gameObject);
            }
            room_keywords.Clear();
        }

        private void ResetFields()
        {
            SetDifficulty("easy", easyButton.transform);
            ClearKeywords();
            room_desc = "";
            descriptionInput.text = "";
        }

        private void BackToMapSelect()
        {
            mapSelectUI.SetActive(true);
            thisUI.SetActive(false);
        }
        
        public void OnApplyClicked()
        {
            if (!autoScriptSpawner.IsLocalTestMode)
            {
                var payload = new
                {
                    uuid = "user-12345-session-67890",
                    theme = room_name, // "victoria" 등
                    keywords = room_keywords, // List<string>
                    difficulty = room_difficulty, // "easy" 등
                    room_prefab =
                        "https://github.com/BangTalBoyBand/Claude_Checking_Room_List/blob/main/testMap03.prefab"
                };
            
                string json = JsonConvert.SerializeObject(payload, Formatting.None);
                StartCoroutine(SendCreateRoom(json));
            }
            else
            {
                var txtAsset = Addressables.LoadAssetAsync<TextAsset>("newMeshyDummyData.json").WaitForCompletion();
                // Resources.Load<TextAsset>("newMeshyDummyData");
                autoScriptSpawner.LoadAndSpawn(txtAsset.text); // JSON 전체 전달
            }
        }
        
        private IEnumerator SendCreateRoom(string json)
        {
            using var req = new UnityWebRequest(apiRoomCreateUrl, "POST")
            {
                uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer(),
            };
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Authorization", AuthToken); // ✅ 추가

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                var responseText = req.downloadHandler.text;
                var ruid = ExtractRuid(responseText);
                // string fullJson = req.downloadHandler.text;
                // Debug.Log("✅ Room 생성 응답 수신. AutoScriptSpawner에 전달 중...");

                if (!string.IsNullOrEmpty(ruid))
                {
                    Debug.Log($"Room 생성 요청 성공 {ruid}");
                    StartCoroutine(PollRoomResult(ruid));
                }
                else
                {
                    Debug.LogError("ruid 추출 실패");
                }
                string fullJson = req.downloadHandler.text;
                Debug.Log("✅ Room 생성 응답 수신. AutoScriptSpawner에 전달 중...");
                // string fullJson = req.downloadHandler.text;
                Debug.Log("✅ Room 생성 응답 수신. PollRoomResult 전달 중...");

                // autoScriptSpawner.LoadAndSpawn(fullJson);  // 여기서 전체 json 넘김
                yield return PollRoomResult(ruid);
            }
            else
            {
                Debug.LogError($"❌ Room 생성 실패: {req.error}");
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
        
        private IEnumerator PollRoomResult(string ruid)
        {
            string pollUrl = $"http://192.168.0.248:8080/room/result?ruid={ruid}";

            while (true)
            {
                using var pollReq = UnityWebRequest.Get(pollUrl);
                pollReq.SetRequestHeader("Authorization", AuthToken); // ✅ 추가
                yield return pollReq.SendWebRequest();

                if (pollReq.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"❌ 폴링 요청 실패: {pollReq.error}");
                    yield break;
                }

                string resultJson = pollReq.downloadHandler.text;

                // ✅ 1차로 status가 포함되어 있는지 확인
                if (resultJson.Contains("\"status\":\"processing\""))
                {
                    Debug.Log("⏳ 아직 처리 중 (status == processing). 1초 후 재요청...");
                    yield return new WaitForSeconds(1f);
                    continue;
                }

                // ✅ 처리 완료된 실제 JSON이 도착한 경우
                if (resultJson.Contains("\"success\":\"true\""))
                {
                    Debug.Log("✅ 방 생성 데이터 도착! AutoScriptSpawner로 전달");
                    autoScriptSpawner.LoadAndSpawn(resultJson); // JSON 전체 전달

                    if (_firestoreRoomLogManager != null)
                    {
                        _ = _firestoreRoomLogManager.LogRoomAction(resultJson, "room_created");
                        Debug.Log("Room_Logs에 저장 완료");
                    }

                    if (_roomDataManager != null)
                    {
                        _ = _roomDataManager.SaveFinalRoomData(resultJson);
                        Debug.Log("Room_Data에 저장 완료");
                    }
                    yield break;
                }

                // ❌ 예외적인 경우 로그만 남기고 다시 대기
                Debug.Log("⚠️ 예상치 못한 응답. 다시 대기 후 요청");
                yield return new WaitForSeconds(1f);
            }
        }
    }
}