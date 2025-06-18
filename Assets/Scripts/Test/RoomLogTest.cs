// using UnityEngine;
// using Manager;
// using UnityEngine.InputSystem;
//
// public class RoomCreationTest : MonoBehaviour
// {
//     [Header("테스트 설정")]
//     public string jsonFilePath = "C:\\Users\\201-08\\Documents\\카카오톡 받은 파일\\data.json"; // data.json 파일 경로
//     public string testConceptId = "5";
//     public string testRoomName = "테스트 정신병원 방";
//
//     void Start()
//     {
//         Debug.Log("=== 방 생성 테스트 준비 완료 ===");
//         Debug.Log("F키를 눌러서 data.json 파일 업로드 테스트");
//         Debug.Log("G키를 눌러서 방 목록 조회 테스트");
//         Debug.Log("I키를 눌러서 강제 초기화 테스트");
//     }
//     
//     
//     // 방 목록 조회는 RoomListDownloadManager 사용
//     public void TestGetRooms()
//     {
//         Debug.Log("🔍 === 방 목록 조회 테스트 시작 ===");
//         
//         var downloadManager = Manager.RoomListDownloadManager.Instance;
//         if (downloadManager != null)
//         {
//             Debug.Log("✅ RoomListDownloadManager 발견됨");
//             StartCoroutine(DownloadRoomsCoroutine());
//         }
//         else
//         {
//             Debug.LogError("❌ RoomListDownloadManager를 찾을 수 없습니다!");
//         }
//     }
//
//     private System.Collections.IEnumerator DownloadRoomsCoroutine()
//     {
//         var downloadTask = Manager.RoomListDownloadManager.Instance.DownloadRoomLogsCollection();
//         
//         while (!downloadTask.IsCompleted)
//         {
//             yield return null;
//         }
//
//         if (downloadTask.Exception == null)
//         {
//             var rooms = downloadTask.Result;
//             Debug.Log($"📋 총 {rooms.Count}개의 방을 찾았습니다:");
//             
//             foreach (var room in rooms)
//             {
//                 string uuid = room.ContainsKey("uuid") ? room["uuid"].ToString() : "UUID없음";
//                 string puid = room.ContainsKey("puid") ? room["puid"].ToString() : "PUID없음";
//                 string theme = room.ContainsKey("theme") ? room["theme"].ToString() : "테마없음";
//                 Debug.Log($"  🏠 방: UUID={uuid}, PUID={puid}, 테마={theme}");
//             }
//         }
//         else
//         {
//             Debug.LogError($"❌ 방 목록 조회 실패: {downloadTask.Exception.Message}");
//         }
//     }
//
//     // data.json 파일을 Firestore에 업로드하는 테스트
//     public void TestUploadDataJson()
//     {
//         Debug.Log("🧪 === data.json 파일 업로드 테스트 시작 ===");
//         
//         var roomManager = Manager.FirestoreRoomManager.Instance;
//         if (roomManager != null)
//         {
//             Debug.Log("✅ FirestoreRoomManager 발견됨");
//             
//             // 파일 존재 확인
//             if (System.IO.File.Exists(jsonFilePath))
//             {
//                 Debug.Log($"📂 data.json 파일 발견: {jsonFilePath}");
//                 
//                 // 파일 내용 확인
//                 try 
//                 {
//                     string fileContent = System.IO.File.ReadAllText(jsonFilePath);
//                     Debug.Log($"📄 파일 내용 (첫 200자):\n{fileContent.Substring(0, System.Math.Min(200, fileContent.Length))}...");
//                 }
//                 catch (System.Exception ex)
//                 {
//                     Debug.LogError($"❌ 파일 읽기 오류: {ex.Message}");
//                 }
//                 
//                 // 실제 FirestoreRoomManager에 있는 메서드 호출
//                 roomManager.SaveJsonFileToFirestore(jsonFilePath);
//                 Debug.Log("📤 data.json 파일 업로드 요청 완료!");
//             }
//             else
//             {
//                 Debug.LogError($"❌ data.json 파일을 찾을 수 없습니다: {jsonFilePath}");
//                 Debug.Log("💡 Inspector에서 Json File Path를 올바른 경로로 설정하세요!");
//             }
//         }
//         else
//         {
//             Debug.LogError("❌ FirestoreRoomManager를 찾을 수 없습니다!");
//         }
//     }
//
//     // Firebase 연결 상태 확인 추가
//     public void CheckFirebaseStatus()
//     {
//         Debug.Log("🔍 === Firebase 상태 확인 ===");
//         
//         var roomManager = Manager.FirestoreRoomManager.Instance;
//         if (roomManager != null)
//         {
//             // Firebase 앱 상태 확인
//             if (Firebase.FirebaseApp.DefaultInstance != null)
//             {
//                 Debug.Log($"✅ Firebase App: {Firebase.FirebaseApp.DefaultInstance.Name}");
//                 Debug.Log($"✅ Project ID: {Firebase.FirebaseApp.DefaultInstance.Options.ProjectId}");
//             }
//             else
//             {
//                 Debug.LogError("❌ Firebase App이 초기화되지 않았습니다!");
//             }
//             
//             // Firestore DB 상태 확인
//             try
//             {
//                 var db = Firebase.Firestore.FirebaseFirestore.DefaultInstance;
//                 Debug.Log($"✅ Firestore DB 연결됨");
//             }
//             catch (System.Exception ex)
//             {
//                 Debug.LogError($"❌ Firestore DB 연결 실패: {ex.Message}");
//             }
//         }
//     }
//
//     void Update()
//     {
//         if (Keyboard.current.fKey.wasPressedThisFrame)
//         {
//             TestUploadDataJson();
//         }
//         
//         if (Keyboard.current.gKey.wasPressedThisFrame)
//         {
//             TestGetRooms();
//         }
//         
//         if (Keyboard.current.iKey.wasPressedThisFrame)
//         {
//             ForceInitialize();
//         }
//         
//         // H키: Firebase 상태 확인 추가
//         if (Keyboard.current.hKey.wasPressedThisFrame)
//         {
//             CheckFirebaseStatus();
//         }
//     }
//     
//     public void ForceInitialize()
//     {
//         Debug.Log("🔧 === 수동 초기화 (백업용) ===");
//
//         var roomManager = Manager.FirestoreRoomManager.Instance;
//         if (roomManager != null)
//         {
//             roomManager.OnFirebaseReady();
//             Debug.Log("🎉 수동 초기화 완료");
//         }
//         else
//         {
//             Debug.LogError("❌ FirestoreRoomManager를 찾을 수 없습니다!");
//         }
//     }
// }