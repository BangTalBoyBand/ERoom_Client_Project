// using System;
// using System.Collections.Generic;
// using System.Threading.Tasks;
// using UnityEngine;
// using Manager;
//
// namespace Manager
// {
//     /// <summary>
//     /// Firebase 데이터 서비스 통합 테스트
//     /// </summary>
//     public class FirebaseDataServiceTest : MonoBehaviour
//     {
//         [Header("테스트 설정")] 
//         [SerializeField] private bool runTestsOnStart = true;
//         [SerializeField] private float testDelay = 2f;
//
//         private FirebaseDataService _dataService;
//         private RoomData _testRoom;
//
//         #region 테스트 실행 흐름
//         private void Start()
//         {
//             if (runTestsOnStart)
//             {
//                 StartCoroutine(RunAllTests());
//             }
//         }
//
//         /// <summary>
//         /// 모든 테스트 실행
//         /// </summary>
//         private System.Collections.IEnumerator RunAllTests()
//         {
//             Debug.Log("=== Firebase 데이터 서비스 테스트 시작 ===");
//
//             _dataService = FirebaseDataService.Instance;
//
//             // 초기화 완료까지 대기
//             while (!_dataService.IsInitialized)
//             {
//                 yield return new UnityEngine.WaitForSeconds(0.5f);
//                 Debug.Log("Firebase 초기화 대기 중...");
//             }
//
//             Debug.Log("✅ Firebase 초기화 완료");
//
//             // 각 테스트 실행
//             yield return RunAsyncMethod(TestUserOperations);
//             yield return new UnityEngine.WaitForSeconds(testDelay);
//             
//             yield return RunAsyncMethod(TestRoomOperations); // 댓글 테스트 포함
//             yield return new UnityEngine.WaitForSeconds(testDelay);
//             
//             yield return RunAsyncMethod(TestRoomObjectOperations);
//             yield return new UnityEngine.WaitForSeconds(testDelay);
//             
//             yield return RunAsyncMethod(TestLikeOperations);
//             yield return new UnityEngine.WaitForSeconds(testDelay);
//
//             yield return RunAsyncMethod(TestStorageOperations);
//             yield return new UnityEngine.WaitForSeconds(testDelay);
//
//             Debug.Log("=== 모든 테스트 완료 ===");
//         }
//
//         private System.Collections.IEnumerator RunAsyncMethod(System.Func<Task> asyncMethod)
//         {
//             var task = asyncMethod();
//             
//             while (!task.IsCompleted)
//             {
//                 yield return null;
//             }
//             
//             if (task.Exception != null)
//             {
//                 Debug.LogError($"비동기 작업 오류: {task.Exception.GetBaseException().Message}");
//             }
//         }
//
//         #endregion
//
//         #region 유저 전체 테스트
//         /// <summary>
//         /// UserData 전체 테스트
//         /// </summary>
//         private async Task TestUserOperations()
//         {
//             Debug.Log("\n--- 사용자 데이터 테스트 시작 ---");
//
//             try
//             {
//                 // 1. 새 사용자 생성 및 저장
//                 UserData testUser = CreateTestUser();
//                 bool saveResult = await _dataService.SaveUser(testUser);
//                 Debug.Log($"사용자 저장: {(saveResult ? "✅ 성공" : "❌ 실패")}");
//
//                 // 2. 사용자 로드
//                 UserData loadedUser = await _dataService.LoadUser(testUser.UserId);
//                 bool loadSuccess = loadedUser != null;
//                 Debug.Log($"사용자 로드: {(loadSuccess ? "✅ 성공" : "❌ 실패")}");
//
//                 if (loadSuccess)
//                 {
//                     Debug.Log($"로드된 사용자: {loadedUser.Username}, 크레딧: {loadedUser.Credits}");
//                 }
//
//                 // 3. UserPreferences 개별 업데이트 테스트
//                 bool prefResult = await _dataService.UpdateUserPreference(testUser.UserId, "MusicVolume", 0.5);
//                 Debug.Log($"설정 업데이트: {(prefResult ? "✅ 성공" : "❌ 실패")}");
//
//                 // 4. 플레이 시간 추가
//                 bool playTimeResult = await _dataService.AddPlayTime(testUser.UserId, 30);
//                 Debug.Log($"플레이 시간 추가: {(playTimeResult ? "✅ 성공" : "❌ 실패")}");
//             }
//             catch (Exception e)
//             {
//                 Debug.LogError($"사용자 테스트 오류: {e.Message}");
//             }
//         }
//
//         #endregion
//
//         #region 방 전체 테스트
//         /// <summary>
//         /// RoomData 전체 테스트
//         /// </summary>
//         private async Task TestRoomOperations()
//         {
//             Debug.Log("\n--- 방 데이터 테스트 시작 ---");
//
//             try
//             {
//                 // 1. 새 방 생성 및 저장
//                 _testRoom = CreateTestRoom();
//                 // await _dataService.SaveRoom(_testRoom);
//
//                 await Task.Delay(1000);
//
//                 // 2. 방 로드
//                 RoomData loadedRoom = await _dataService.LoadRoom(_testRoom.RoomId);
//                 bool loadSuccess = loadedRoom != null;
//                 Debug.Log($"방 로드: {(loadSuccess ? "✅ 성공" : "❌ 실패")}");
//
//                 if (loadSuccess)
//                 {
//                     Debug.Log($"로드된 방: {loadedRoom.RoomTitle}, 난이도: {loadedRoom.Difficulty}");
//                     Debug.Log($"초기 댓글 작성자 수: {loadedRoom.CommentAuthorIds?.Count ?? 0}명");
//
//                     // 3. 댓글 작성 테스트 (CommentAuthorIds 자동 업데이트 확인)
//                     await TestCommentOperations(_testRoom.RoomId);
//                     // 4. 플레이 완료 테스트
//                     bool completeResult = await _dataService.CompletePlay(_testRoom.RoomId);
//                     Debug.Log($"플레이 완료: {(completeResult ? "✅ 성공" : "❌ 실패")}");
//                 }
//
//                 // 5. 방 목록 로드
//                 var (rooms, _) = await _dataService.LoadRoomList(5);
//                 Debug.Log($"방 목록 로드: {rooms.Count}개 방 발견");
//
//                 // 6. 방 검색
//                 List<RoomData> searchResults = await _dataService.SearchRooms("테스트");
//                 Debug.Log($"방 검색: {searchResults.Count}개 결과");
//             }
//             catch (Exception e)
//             {
//                 Debug.LogError($"방 테스트 오류: {e.Message}");
//             }
//         }
//
//         #endregion
//
//         #region Firebase Storage 테스트
//         
//         /// <summary>
//         /// Firebase Storage 테스트
//         /// </summary>
//         private async Task TestStorageOperations()
//         {
//             Debug.Log("\n--- Firebase Storage 테스트 시작 ---");
//
//             try
//             {
//                 // 1. 테스트용 FBX 데이터 생성 (실제로는 파일에서 읽어옴)
//                 byte[] testFbxData = System.Text.Encoding.UTF8.GetBytes("테스트 FBX 데이터");
//                 string fbxFileName = "test_model.fbx";
//
//                 // 2. FBX 파일 업로드 테스트
//                 string fbxUrl = await _dataService.UploadFBX(testFbxData, fbxFileName);
//                 Debug.Log($"FBX 파일 업로드: {(string.IsNullOrEmpty(fbxUrl) ? "❌ 실패" : "✅ 성공")}");
//                 if (!string.IsNullOrEmpty(fbxUrl))
//                 {
//                     Debug.Log($"FBX 다운로드 URL: {fbxUrl}");
//                 }
//
//                 // 3. 테스트용 썸네일 데이터 생성
//                 byte[] testThumbnailData = System.Text.Encoding.UTF8.GetBytes("테스트 썸네일 이미지 데이터");
//                 string testRoomId = Guid.NewGuid().ToString();
//
//                 // 4. 썸네일 업로드 테스트
//                 string thumbnailUrl = await _dataService.UploadThumbnail(testThumbnailData, testRoomId);
//                 Debug.Log($"썸네일 업로드: {(string.IsNullOrEmpty(thumbnailUrl) ? "❌ 실패" : "✅ 성공")}");
//                 if (!string.IsNullOrEmpty(thumbnailUrl))
//                 {
//                     Debug.Log($"썸네일 다운로드 URL: {thumbnailUrl}");
//                 }
//
//                 // 5. RoomObject 파일로부터 자동 생성 테스트
//                 if (!string.IsNullOrEmpty(fbxUrl))
//                 {
//                     // 이미 업로드된 URL 사용 (중복 업로드 방지)
//                     RoomObject createdObject = await _dataService.CreateRoomObjectFromUrl(fbxUrl, fbxFileName);
//                     Debug.Log($"RoomObject 자동 생성: {(createdObject != null ? "✅ 성공" : "❌ 실패")}");
//
//                     if (createdObject != null)
//                     {
//                         Debug.Log($"생성된 ObjectId: {createdObject.ObjectId}");
//                         Debug.Log($"생성된 PrefabPath: {createdObject.PrefabPath}");
//                         Debug.Log($"PrefabPath URL 접근 가능: ✅ (이미 검증된 URL)");
//                     }
//                 }
//                 else
//                 {
//                     Debug.LogWarning("FBX 업로드가 실패하여 RoomObject 생성을 건너뜁니다.");
//                 }
//             }
//             catch (Exception e)
//             {
//                 Debug.LogError($"Storage 테스트 오류: {e.Message}");
//             }
//         }
//
//         #endregion
//
//         #region 댓글 시스템 테스트
//         /// <summary>
//         /// 댓글 시스템 테스트 (CommentAuthorIds 자동 업데이트 확인)
//         /// </summary>
//         private async Task TestCommentOperations(string roomId)
//         {
//             Debug.Log("\n--- 댓글 시스템 테스트 시작 ---");
//
//             try
//             {
//                 // 1. 첫 번째 댓글 작성
//                 Comment testComment1 = CreateTestComment(roomId, "첫 번째 테스트 댓글입니다!");
//                 bool saveResult1 = await _dataService.SaveComment(testComment1);
//                 Debug.Log($"첫 번째 댓글 작성: {(saveResult1 ? "✅ 성공" : "❌ 실패")}");
//
//                 await Task.Delay(500);
//
//                 // 2. 두 번째 댓글 작성 (같은 사용자)
//                 Comment testComment2 = CreateTestComment(roomId, "두 번째 테스트 댓글입니다!");
//                 bool saveResult2 = await _dataService.SaveComment(testComment2);
//                 Debug.Log($"두 번째 댓글 작성: {(saveResult2 ? "✅ 성공" : "❌ 실패")}");
//
//                 await Task.Delay(500);
//
//                 // 3. 방 데이터 다시 로드하여 CommentAuthorIds 변화 확인
//                 RoomData updatedRoom = await _dataService.LoadRoom(roomId);
//                 if (updatedRoom != null)
//                 {
//                     int commentAuthorCount = updatedRoom.CommentAuthorIds?.Count ?? 0;
//                     Debug.Log($"댓글 작성 후 CommentAuthorIds 개수: {commentAuthorCount}명");
//
//                     if (updatedRoom.CommentAuthorIds != null)
//                     {
//                         Debug.Log($"댓글 작성자 목록: [{string.Join(", ", updatedRoom.CommentAuthorIds)}]");
//                     }
//
//                     // 같은 사용자가 여러 댓글을 써도 1명으로 카운트되는지 확인
//                     bool duplicatePreventionWorking = commentAuthorCount == 1;
//                     Debug.Log($"중복 작성자 방지: {(duplicatePreventionWorking ? "✅ 성공" : "❌ 실패")}");
//                 }
//
//                 // 4. 방의 댓글 목록 로드
//                 List<Comment> comments = await _dataService.LoadRoomComments(roomId);
//                 Debug.Log($"방 댓글 로드: {comments.Count}개");
//
//                 // 5. 각 댓글 정보 출력
//                 for (int i = 0; i < comments.Count; i++)
//                 {
//                     Comment comment = comments[i];
//                     Debug.Log($"댓글 {i + 1}: {comment.Content} (작성자: {comment.UserId})");
//                 }
//
//             }
//             catch (Exception e)
//             {
//                 Debug.LogError($"댓글 테스트 오류: {e.Message}");
//             }
//         }
//
//         #endregion
//
//         #region 방 오브젝트 테스트
//         /// <summary>
//         /// 방 오브젝트 테스트
//         /// </summary>
//         private async Task TestRoomObjectOperations()
//         {
//             Debug.Log("\n--- 방 오브젝트 테스트 시작 ---");
//
//             try
//             {
//                 if (_testRoom == null)
//                 {
//                     Debug.LogError("공통 테스트 방이 없습니다. TestRoomOperations를 먼저 실행하세요.");
//                     return;
//                 }
//
//                 // 2. 실제 파일 업로드 후 방 오브젝트 생성
//                 byte[] testFbxData = System.Text.Encoding.UTF8.GetBytes("테스트 FBX 데이터 for RoomObject");
//                 string fbxFileName = "room_object_test.fbx";
//
//                 string fbxUrl = await _dataService.UploadFBX(testFbxData, fbxFileName);
//
//                 if (!string.IsNullOrEmpty(fbxUrl))
//                 {
//                     // 실제 URL로 RoomObject 생성
//                     RoomObject testObject = await _dataService.CreateRoomObjectFromUrl(fbxUrl, fbxFileName);
//
//                     if (testObject != null)
//                     {
//                         Debug.Log($"RoomObject 생성: ✅ 성공");
//                         Debug.Log($"ObjectId: {testObject.ObjectId}");
//                         Debug.Log($"PrefabPath: {testObject.PrefabPath}");
//
//                         // 3. 방에 오브젝트 추가
//                         bool addResult = await _dataService.AddObjectToRoom(_testRoom.RoomId, testObject);
//                         Debug.Log($"방에 오브젝트 추가: {(addResult ? "✅ 성공" : "❌ 실패")}");
//
//                         // 4. 방의 오브젝트 목록 로드 (JSON 형태로 바로 접근)
//                         RoomData updatedRoom = await _dataService.LoadRoom(_testRoom.RoomId);
//                         if (updatedRoom?.Objects != null)
//                         {
//                             Debug.Log($"방 오브젝트 정보: {updatedRoom.Objects.Count}개");
//
//                             foreach (var objInfo in updatedRoom.Objects)
//                             {
//                                 Debug.Log($"- ObjectId: {objInfo.ObjectId}");
//                                 Debug.Log($"- PrefabPath: {objInfo.PrefabPath}");
//                             }
//                         }
//                     }
//                     else
//                     {
//                         Debug.LogError("RoomObject 생성 실패");
//                     }
//                 }
//                 else
//                 {
//                     Debug.LogError("FBX 업로드 실패로 RoomObject 테스트 건너뜀");
//                 }
//             }
//             catch (Exception e)
//             {
//                 Debug.LogError($"방 오브젝트 테스트 오류: {e.Message}");
//             }
//         }
//
//         #endregion
//
//         #region 좋아요 시스템 테스트
//         /// <summary>
//         /// 좋아요 기능 테스트
//         /// </summary>
//         private async Task TestLikeOperations()
//         {
//             Debug.Log("\n--- 좋아요 기능 테스트 시작 ---");
//
//             try
//             {
//                 if (_testRoom == null)
//                 {
//                     Debug.LogError("공통 테스트 방이 없습니다. TestRoomOperations를 먼저 실행하세요.");
//                     return;
//                 }
//
//                 // 2. 테스트용 사용자 생성
//                 UserData testUser = CreateTestUser();
//                 await _dataService.SaveUser(testUser);
//
//                 // 3. 좋아요 추가
//                 bool likeResult = await _dataService.IncreaseLikeCount(_testRoom.RoomId);
//                 Debug.Log($"좋아요 추가: {(likeResult ? "✅ 성공" : "❌ 실패")}");
//
//                 // 4. 중복 좋아요 방지 확인
//                 bool duplicateLikeResult = await _dataService.IncreaseLikeCount(_testRoom.RoomId);
//                 Debug.Log($"중복 좋아요 방지: {(!duplicateLikeResult ? "✅ 성공" : "❌ 실패")}");
//
//                 // 5. 좋아요 상태 확인
//                 bool hasLiked = await _dataService.HasUserLikedRoom(testUser.UserId, _testRoom.RoomId);
//                 Debug.Log($"좋아요 상태 확인: {(hasLiked ? "✅ 좋아요함" : "❌ 좋아요 안함")}");
//
//                 // 6. 좋아요한 방 목록 조회
//                 List<RoomData> likedRooms = await _dataService.GetUserLikedRooms(testUser.UserId);
//                 Debug.Log($"좋아요한 방 목록: {likedRooms.Count}개");
//
//                 // 7. 좋아요 취소
//                 bool unlikeResult = await _dataService.UnlikeRoom(_testRoom.RoomId);
//                 Debug.Log($"좋아요 취소: {(unlikeResult ? "✅ 성공" : "❌ 실패")}");
//
//                 // 8. 취소 후 상태 확인
//                 bool hasLikedAfterUnlike = await _dataService.HasUserLikedRoom(testUser.UserId, _testRoom.RoomId);
//                 Debug.Log($"취소 후 좋아요 상태: {(!hasLikedAfterUnlike ? "✅ 취소됨" : "❌ 아직 좋아요 상태")}");
//             }
//             catch (Exception e)
//             {
//                 Debug.LogError($"좋아요 테스트 오류: {e.Message}");
//             }
//         }
//
//         #endregion
//
//         #region 테스트 데이터 생성
//         /// <summary>
//         /// UserData 테스트용 사용자 생성
//         /// </summary>
//         private UserData CreateTestUser()
//         {
//             return new UserData
//             {
//                 UserId = _dataService?.CurrentUserId ?? Guid.NewGuid().ToString(),
//                 Username = "",
//                 Email = "test@example.com",
//                 Credits = 100,
//                 RegistrationDate = Firebase.Firestore.Timestamp.GetCurrentTimestamp(),
//                 LastLoginDate = Firebase.Firestore.Timestamp.GetCurrentTimestamp(),
//                 TotalPlayTime = 0,
//                 Preferences = new UserPreferences
//                 {
//                     Language = "Ko",
//                     SoundEnabled = true,
//                     MusicVolume = 0.8,
//                     EffectsVolume = 0.7,
//                     MouseSensitivity = 1.0
//                 },
//                 LikedRooms = new List<string>()
//             };
//         }
//         
//             private RoomData CreateTestRoom()
//         {
//             return new RoomData
//             {
//                 RoomId = Guid.NewGuid().ToString(),
//                 RoomTitle = "테스트 방",
//                 RoomDescription = "테스트용 방입니다.",
//                 Theme = "Victorian",
//                 Difficulty = "Medium",
//                 LikeCount = 0,
//                 PlayCount = 0,
//                 CommentAuthorIds = new List<string>(), // ✅ 수정됨
//                 CreatorId = "",
//                 CreatedDate = Firebase.Firestore.Timestamp.GetCurrentTimestamp(),
//                 LastUpdated = Firebase.Firestore.Timestamp.GetCurrentTimestamp(),
//                 Thumbnail = "test_thumbnail_url",
//                 RoomPrefabUrl = "test_prefab_url",
//                 Version = 1,
//                 Objects = new List<RoomObject>()
//             };
//         }
//
//         /// <summary>
//         /// 테스트용 댓글 생성
//         /// </summary>
//         private Comment CreateTestComment(string roomId, string content = "테스트 댓글입니다.")
//         {
//             return new Comment
//             {
//                 CommentId = "", // 자동 생성됨
//                 RoomId = roomId,
//                 UserId = "", // 자동 설정됨
//                 Content = content,
//                 Timestamp = Firebase.Firestore.Timestamp.GetCurrentTimestamp()
//             };
//         }
//
//         #endregion
//     }
// }