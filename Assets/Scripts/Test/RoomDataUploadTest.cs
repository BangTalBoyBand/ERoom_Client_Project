// using UnityEngine;
// using Manager;
// using UnityEngine.InputSystem;
//
// namespace Test
// {
//
//     public class RoomDataManagerTester : MonoBehaviour
//     {
//         [Header("Resources 폴더 설정")] [SerializeField]
//         private string resourceFileName = "data";
//
//         void Start()
//         {
//             Debug.Log("🔧 테스트 시작");
//             Debug.Log("Tab키: 파일 확인, Space키: Firebase 저장");
//  
//             // Firebase 초기화
//             Firebase.FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task =>
//             {
//                 if (task.Result == Firebase.DependencyStatus.Available)
//                 {
//                     RoomDataManager.Instance.OnFirebaseReady();
//                     Debug.Log("🔥 Firebase 준비 완료!");
//                 }
//             });
//         }
//         void Update()
//         {
//             if (Keyboard.current.tabKey.wasPressedThisFrame)
//             {
//                 TestLoadResourcesFile();
//             }
//
//             if (Keyboard.current.spaceKey.wasPressedThisFrame)
//             {
//                 TestSave();
//             }
//         }
//
//         void TestLoadResourcesFile()
//         {
//             TextAsset textAsset = Resources.Load<TextAsset>(resourceFileName);
//
//             if (textAsset != null)
//             {
//                 Debug.Log($"✅ 파일: {textAsset.name}, 크기: {textAsset.text.Length}");
//             }
//             else
//             {
//                 Debug.LogError($"❌ 파일 없음");
//             }
//         }
//
//         async void TestSave()
//         {
//             Debug.Log("💾 저장 시작");
//
//             TextAsset textAsset = Resources.Load<TextAsset>(resourceFileName);
//
//             if (textAsset != null && RoomDataManager.Instance != null)
//             {
//                 await RoomDataManager.Instance.SaveFinalRoomData(textAsset.text);
//                 Debug.Log("✅ 저장 완료");
//             }
//             else
//             {
//                 Debug.LogError("❌ 파일 또는 Manager 없음");
//             }
//         }
//     }
// }