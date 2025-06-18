// using UnityEngine;
// using Manager;
// using Firebase;
// using Firebase.Firestore;
// using System.Threading.Tasks;
//
// namespace Test
// {
//
//     public class RoomDownloadTest : MonoBehaviour
//     {
//         private bool _isFirebaseReady = false;
//
//         async void Start()
//         {
//             Firebase 초기화 확인
//             await InitializeFirebase();
//
//             if (_isFirebaseReady)
//             {
//                 // Firebase 초기화 후 테스트 실행
//                 await TestDownloadRoomHorror();
//             }
//         }
//
//         async Task InitializeFirebase()
//         {
//             Debug.Log("🔧 Firebase 초기화 시작...");
//
//             try
//             {
//                 // Firebase 앱 초기화 확인
//                 var dependencyStatus = await FirebaseApp.CheckAndFixDependenciesAsync();
//
//                 if (dependencyStatus == DependencyStatus.Available)
//                 {
//                     // Firebase 초기화 성공
//                     FirebaseApp app = FirebaseApp.DefaultInstance;
//
//                     // Firestore 초기화
//                     FirebaseFirestore db = FirebaseFirestore.DefaultInstance;
//
//                     // RoomDownloadManager 초기화
//                     RoomListDownloadManager.Instance.OnFirebaseReady();
//
//                     _isFirebaseReady = true;
//                     Debug.Log("✅ Firebase 초기화 완료!");
//                 }
//                 else
//                 {
//                     Debug.LogError($"❌ Firebase 의존성 문제: {dependencyStatus}");
//                 }
//             }
//             catch (System.Exception e)
//             {
//                 Debug.LogError($"❌ Firebase 초기화 실패: {e.Message}");
//             }
//         }
//
//         async Task TestDownloadRoomHorror()
//         {
//             Debug.Log("🔍 room_horror 컬렉션 다운로드 테스트 시작");
//
//             try
//             {
//                 // room_horror 컬렉션에서 모든 문서 가져오기
//                 var rooms = await RoomListDownloadManager.Instance.DownloadRoomsHorrorCollection();
//
//                 Debug.Log($"📦 rooms_horror에서 받아온 문서 개수: {rooms.Count}");
//
//                 // 모든 방 정보 출력
//                 for (int i = 0; i < rooms.Count; i++)
//                 {
//                     var room = rooms[i];
//                     Debug.Log($"🏚️ 호러 방 #{i + 1} 정보:");
//
//                     // documentId 안전하게 가져오기
//                     if (room.ContainsKey("documentId"))
//                     {
//                         Debug.Log($"   문서 ID: {room["documentId"]}");
//                     }
//                     else
//                     {
//                         Debug.Log($"   문서 ID: 없음");
//                     }
//
//                     // 주요 필드들 출력
//                     if (room.ContainsKey("name"))
//                         Debug.Log($"   방 이름: {room["name"]}");
//                     if (room.ContainsKey("difficulty"))
//                         Debug.Log($"   난이도: {room["difficulty"]}");
//                     if (room.ContainsKey("description"))
//                         Debug.Log($"   설명: {room["description"]}");
//
//                     // 모든 필드 출력 (상세)
//                     Debug.Log($"   전체 필드:");
//                     foreach (var kvp in room)
//                     {
//                         Debug.Log($"     {kvp.Key}: {kvp.Value}");
//                     }
//
//                     Debug.Log("   ─────────────────");
//                 }
//
//                 if (rooms.Count == 0)
//                 {
//                     Debug.LogWarning("⚠️ room_horror 컬렉션이 비어있거나 접근할 수 없습니다.");
//                 }
//             }
//             catch (System.Exception e)
//             {
//                 Debug.LogError($"❌ room_horror 다운로드 실패: {e.Message}");
//             }
//         }
//
//         // 수동으로 테스트를 다시 실행하고 싶을 때 사용
//         [ContextMenu("다시 테스트")]
//         public async void RetryTest()
//         {
//             if (_isFirebaseReady)
//             {
//                 await TestDownloadRoomHorror();
//             }
//             else
//             {
//                 Debug.LogWarning("⚠️ Firebase가 초기화되지 않았습니다. 먼저 초기화를 완료해주세요.");
//             }
//         }
//     }
// }