using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Storage;
using UnityEngine;

namespace Manager
{
    /// <summary>
    /// Firebase 데이터 서비스 - 모든 데이터 저장/로드 관리
    /// </summary>
    public class FirebaseDataService : MonoBehaviour
    {
        private static FirebaseDataService _instance;

        public static FirebaseDataService Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<FirebaseDataService>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("FirebaseDataService");
                        _instance = go.AddComponent<FirebaseDataService>();
                        DontDestroyOnLoad(go);
                    }
                }

                return _instance;
            }
        }

        private FirebaseApp app;
        private FirebaseAuth auth;
        private FirebaseFirestore db;
        private FirebaseStorage storage;

        public bool IsInitialized { get; private set; }
        public string CurrentUserId => auth?.CurrentUser?.UserId;

        // Events
        public event Action<bool> OnInitialized;
        public event Action<FirebaseUser> OnAuthStateChanged;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private async void Start()
        {
            await InitializeFirebase();
        }

        /// <summary>
        /// Firebase 초기화
        /// </summary>
        private async Task InitializeFirebase()
        {
            try
            {
                var dependencyStatus = await FirebaseApp.CheckAndFixDependenciesAsync();

                if (dependencyStatus == DependencyStatus.Available)
                {
                    app = FirebaseApp.DefaultInstance;
                    auth = FirebaseAuth.DefaultInstance;
                    db = FirebaseFirestore.DefaultInstance;
                    storage = FirebaseStorage.DefaultInstance;

                    auth.StateChanged += OnAuthStateChangedHandler;

                    IsInitialized = true;
                    Debug.Log("[FirebaseDataService] Firebase 초기화 성공");
                    OnInitialized?.Invoke(true);
                }
                else
                {
                    Debug.LogError($"[FirebaseDataService] Firebase 의존성 오류: {dependencyStatus}");
                    OnInitialized?.Invoke(false);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] Firebase 초기화 실패: {e.Message}");
                OnInitialized?.Invoke(false);
            }
        }

        private void OnAuthStateChangedHandler(object sender, EventArgs e)
        {
            OnAuthStateChanged?.Invoke(auth.CurrentUser);
        }

        #region 방(Room) 데이터 관리

        /// <summary>
        /// 방 데이터 저장
        /// </summary>
        public async Task<bool> SaveRoom(RoomData roomData)
        {
            try
            {
                if (!IsInitialized || roomData == null)
                {
                    Debug.LogError("[FirebaseDataService] 초기화되지 않았거나 데이터가 없습니다.");
                    return false;
                }

                // roomId가 없으면 생성
                if (string.IsNullOrEmpty(roomData.roomId))
                {
                    roomData.roomId = Guid.NewGuid().ToString();
                }

                // 타임스탬프 설정
                if (roomData.createdDate == null)
                {
                    roomData.createdDate = Timestamp.GetCurrentTimestamp();
                }

                roomData.lastUpdated = Timestamp.GetCurrentTimestamp();

                // Firestore에 저장
                DocumentReference docRef = db.Collection("rooms").Document(roomData.roomId);
                await docRef.SetAsync(roomData);

                Debug.Log($"[FirebaseDataService] 방 저장 성공: {roomData.roomId}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 방 저장 실패: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 방 데이터 로드
        /// </summary>
        public async Task<RoomData> LoadRoom(string roomId)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(roomId))
                {
                    Debug.LogError("[FirebaseDataService] 초기화되지 않았거나 roomId가 없습니다.");
                    return null;
                }

                DocumentReference docRef = db.Collection("rooms").Document(roomId);
                DocumentSnapshot snapshot = await docRef.GetSnapshotAsync();

                if (snapshot.Exists)
                {
                    return snapshot.ConvertTo<RoomData>();
                }
                else
                {
                    Debug.LogWarning($"[FirebaseDataService] 방을 찾을 수 없습니다: {roomId}");
                    return null;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 방 로드 실패: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// 방 목록 로드 (페이징)
        /// </summary>
        public async Task<(List<RoomData> rooms, DocumentSnapshot lastDocument)> LoadRoomList(
            int limit = 20,
            DocumentSnapshot startAfter = null,
            string filterTheme = null,
            string filterDifficulty = null)
        {
            try
            {
                if (!IsInitialized)
                {
                    return (new List<RoomData>(), null);
                }

                Query query = db.Collection("rooms")
                    .WhereEqualTo("isPublished", true);

                // 필터 적용
                if (!string.IsNullOrEmpty(filterTheme))
                {
                    query = query.WhereEqualTo("themeName", filterTheme);
                }

                if (!string.IsNullOrEmpty(filterDifficulty))
                {
                    query = query.WhereEqualTo("difficulty", filterDifficulty);
                }

                // 정렬 및 페이징
                query = query.OrderByDescending("createdDate").Limit(limit);

                if (startAfter != null)
                {
                    query = query.StartAfter(startAfter);
                }

                QuerySnapshot querySnapshot = await query.GetSnapshotAsync();
                List<RoomData> rooms = new List<RoomData>();

                foreach (DocumentSnapshot document in querySnapshot.Documents)
                {
                    rooms.Add(document.ConvertTo<RoomData>());
                }

                // 마지막 문서 (다음 페이지용)
                DocumentSnapshot lastDoc = querySnapshot.Documents.Any()
                    ? querySnapshot.Documents.ElementAt(querySnapshot.Documents.Count() - 1)
                    : null;

                Debug.Log($"[FirebaseDataService] {rooms.Count}개의 방 로드 완료");
                return (rooms, lastDoc);
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 방 목록 로드 실패: {e.Message}");
                return (new List<RoomData>(), null);
            }
        }

        /// <summary>
        /// 방 검색
        /// </summary>
        public async Task<List<RoomData>> SearchRooms(string searchQuery, int limit = 50)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(searchQuery))
                {
                    return new List<RoomData>();
                }

                // Firestore는 부분 문자열 검색을 지원하지 않으므로
                // 태그 검색으로 구현 (또는 Algolia 같은 외부 검색 서비스 사용)
                Query query = db.Collection("rooms")
                    .WhereEqualTo("isPublished", true)
                    .WhereArrayContains("tags", searchQuery.ToLower())
                    .Limit(limit);

                QuerySnapshot querySnapshot = await query.GetSnapshotAsync();
                List<RoomData> rooms = new List<RoomData>();

                foreach (DocumentSnapshot document in querySnapshot.Documents)
                {
                    rooms.Add(document.ConvertTo<RoomData>());
                }

                return rooms;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 방 검색 실패: {e.Message}");
                return new List<RoomData>();
            }
        }

        /// <summary>
        /// 방 업데이트
        /// </summary>
        public async Task<bool> UpdateRoom(string roomId, Dictionary<string, object> updates)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(roomId))
                {
                    return false;
                }

                DocumentReference docRef = db.Collection("rooms").Document(roomId);

                // 업데이트 시간 추가
                updates["lastUpdated"] = FieldValue.ServerTimestamp;

                await docRef.UpdateAsync(updates);

                Debug.Log($"[FirebaseDataService] 방 업데이트 성공: {roomId}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 방 업데이트 실패: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 방 삭제
        /// </summary>
        public async Task<bool> DeleteRoom(string roomId)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(roomId))
                {
                    return false;
                }

                DocumentReference docRef = db.Collection("rooms").Document(roomId);
                await docRef.DeleteAsync();

                Debug.Log($"[FirebaseDataService] 방 삭제 성공: {roomId}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 방 삭제 실패: {e.Message}");
                return false;
            }
        }

        #endregion

        #region 유저 데이터 관리

        /// <summary>
        /// 유저 데이터 저장
        /// </summary>
        public async Task<bool> SaveUser(UserData userData)
        {
            try
            {
                if (!IsInitialized || userData == null)
                {
                    return false;
                }

                if (string.IsNullOrEmpty(userData.userId))
                {
                    userData.userId = CurrentUserId ?? Guid.NewGuid().ToString();
                }

                userData.lastLoginDate = Timestamp.GetCurrentTimestamp();

                DocumentReference docRef = db.Collection("users").Document(userData.userId);
                await docRef.SetAsync(userData, SetOptions.MergeAll);

                Debug.Log($"[FirebaseDataService] 유저 저장 성공: {userData.userId}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 유저 저장 실패: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 유저 데이터 로드
        /// </summary>
        public async Task<UserData> LoadUser(string userId)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(userId))
                {
                    return null;
                }

                DocumentReference docRef = db.Collection("users").Document(userId);
                DocumentSnapshot snapshot = await docRef.GetSnapshotAsync();

                if (snapshot.Exists)
                {
                    return snapshot.ConvertTo<UserData>();
                }

                return null;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 유저 로드 실패: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// 유저 통계 업데이트
        /// </summary>
        public async Task<bool> UpdateUserStats(string userId, Dictionary<string, object> stats)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(userId))
                {
                    return false;
                }

                DocumentReference docRef = db.Collection("users").Document(userId);
                await docRef.UpdateAsync(stats);

                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 유저 통계 업데이트 실패: {e.Message}");
                return false;
            }
        }

        #endregion

        #region 플레이 세션 관리

        /// <summary>
        /// 플레이 세션 시작
        /// </summary>
        public async Task<string> StartPlaySession(PlaySession session)
        {
            try
            {
                if (!IsInitialized || session == null)
                {
                    return null;
                }

                session.sessionId = Guid.NewGuid().ToString();
                session.startTime = Timestamp.GetCurrentTimestamp();

                DocumentReference docRef = db.Collection("playSessions").Document(session.sessionId);
                await docRef.SetAsync(session);

                Debug.Log($"[FirebaseDataService] 플레이 세션 시작: {session.sessionId}");
                return session.sessionId;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 플레이 세션 시작 실패: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// 플레이 세션 종료
        /// </summary>
        public async Task<bool> EndPlaySession(string sessionId, bool completed, int score)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(sessionId))
                {
                    return false;
                }

                DocumentReference docRef = db.Collection("playSessions").Document(sessionId);

                var updates = new Dictionary<string, object>
                {
                    ["endTime"] = FieldValue.ServerTimestamp,
                    ["completed"] = completed,
                    ["score"] = score
                };

                await docRef.UpdateAsync(updates);

                Debug.Log($"[FirebaseDataService] 플레이 세션 종료: {sessionId}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 플레이 세션 종료 실패: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 게임 진행 상태 저장
        /// </summary>
        public async Task<bool> SaveGameProgress(string sessionId, GameProgress progress)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(sessionId))
                {
                    return false;
                }

                DocumentReference docRef = db.Collection("playSessions").Document(sessionId);

                await docRef.UpdateAsync("gameProgress", progress);

                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 게임 진행 상태 저장 실패: {e.Message}");
                return false;
            }
        }

        #endregion

        #region Firebase Storage - 파일 관리

        /// <summary>
        /// FBX 파일 업로드
        /// </summary>
        public async Task<string> UploadFBX(byte[] fbxData, string fileName)
        {
            try
            {
                if (!IsInitialized || fbxData == null)
                {
                    return null;
                }

                string path = $"objects/fbx/{DateTime.UtcNow.Ticks}_{fileName}";
                StorageReference fbxRef = storage.GetReference(path);

                var metadata = new MetadataChange
                {
                    ContentType = "model/fbx",
                    CustomMetadata = new Dictionary<string, string>
                    {
                        { "uploadTime", DateTime.UtcNow.ToString("O") },
                        { "fileName", fileName }
                    }
                };

                await fbxRef.PutBytesAsync(fbxData, metadata);

                string downloadUrl = (await fbxRef.GetDownloadUrlAsync()).ToString();
                ;

                Debug.Log($"[FirebaseDataService] FBX 업로드 성공: {downloadUrl}");
                return downloadUrl;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] FBX 업로드 실패: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// 썸네일 업로드
        /// </summary>
        public async Task<string> UploadThumbnail(byte[] imageData, string roomId)
        {
            try
            {
                if (!IsInitialized || imageData == null)
                {
                    return null;
                }

                string fileName = $"thumbnails/{roomId}_{DateTime.UtcNow.Ticks}.jpg";
                StorageReference imageRef = storage.GetReference(fileName);

                var metadata = new MetadataChange
                {
                    ContentType = "image/jpeg"
                };

                await imageRef.PutBytesAsync(imageData, metadata);

                string downloadUrl = (await imageRef.GetDownloadUrlAsync()).ToString();

                Debug.Log($"[FirebaseDataService] 썸네일 업로드 성공: {downloadUrl}");
                return downloadUrl;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 썸네일 업로드 실패: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// 파일 다운로드 URL 가져오기
        /// </summary>
        public async Task<string> GetDownloadUrl(string storagePath)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(storagePath))
                {
                    return null;
                }

                StorageReference fileRef = storage.GetReference(storagePath);
                return (await fileRef.GetDownloadUrlAsync()).ToString();
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 다운로드 URL 가져오기 실패: {e.Message}");
                return null;
            }
        }

        #endregion

        #region 실시간 리스너

        /// <summary>
        /// 방 변경 리스너
        /// </summary>
        public ListenerRegistration ListenToRoom(string roomId, Action<RoomData> onChange)
        {
            if (!IsInitialized || string.IsNullOrEmpty(roomId))
            {
                return null;
            }

            DocumentReference docRef = db.Collection("rooms").Document(roomId);

            return docRef.Listen(snapshot =>
            {
                if (snapshot.Exists)
                {
                    var roomData = snapshot.ConvertTo<RoomData>();
                    onChange?.Invoke(roomData);
                }
            });
        }

        /// <summary>
        /// 방 목록 변경 리스너
        /// </summary>
        public ListenerRegistration ListenToRoomList(Action<List<RoomData>> onChange)
        {
            if (!IsInitialized)
            {
                return null;
            }

            Query query = db.Collection("rooms")
                .WhereEqualTo("isPublished", true)
                .OrderByDescending("createdDate")
                .Limit(50);

            return query.Listen(snapshot =>
            {
                List<RoomData> rooms = new List<RoomData>();

                foreach (DocumentSnapshot document in snapshot.Documents)
                {
                    rooms.Add(document.ConvertTo<RoomData>());
                }

                onChange?.Invoke(rooms);
            });
        }

        /// <summary>
        /// 리스너 해제
        /// </summary>
        public void StopListening(ListenerRegistration listener)
        {
            listener?.Stop();
        }

        #endregion

        #region 트랜잭션 및 배치 작업

        /// <summary>
        /// 방 좋아요 증가 (트랜잭션)
        /// </summary>
        public async Task<bool> IncrementRoomLikes(string roomId, string userId)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(roomId))
                {
                    return false;
                }

                DocumentReference roomRef = db.Collection("rooms").Document(roomId);
                DocumentReference likeRef = db.Collection("roomLikes").Document($"{roomId}_{userId}");

                bool success = false;

                await db.RunTransactionAsync(async transaction =>
                {
                    // 이미 좋아요 했는지 확인
                    DocumentSnapshot likeSnapshot = await transaction.GetSnapshotAsync(likeRef);

                    if (!likeSnapshot.Exists)
                    {
                        // 좋아요 기록
                        transaction.Set(likeRef, new Dictionary<string, object>
                        {
                            ["roomId"] = roomId,
                            ["userId"] = userId,
                            ["timestamp"] = FieldValue.ServerTimestamp
                        });

                        // 좋아요 수 증가
                        DocumentSnapshot roomSnapshot = await transaction.GetSnapshotAsync(roomRef);
                        if (roomSnapshot.Exists)
                        {
                            long currentLikes = roomSnapshot.GetValue<long>("likeCount");
                            transaction.Update(roomRef, "likeCount", currentLikes + 1);
                            success = true;
                        }
                    }
                });

                return success;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 좋아요 증가 실패: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 여러 방 동시 저장 (배치)
        /// </summary>
        public async Task<bool> BatchSaveRooms(List<RoomData> rooms)
        {
            try
            {
                if (!IsInitialized || rooms == null || rooms.Count == 0)
                {
                    return false;
                }

                WriteBatch batch = db.StartBatch();

                foreach (var room in rooms)
                {
                    if (string.IsNullOrEmpty(room.roomId))
                    {
                        room.roomId = Guid.NewGuid().ToString();
                    }

                    room.lastUpdated = Timestamp.GetCurrentTimestamp();

                    DocumentReference docRef = db.Collection("rooms").Document(room.roomId);
                    batch.Set(docRef, room);
                }

                await batch.CommitAsync();

                Debug.Log($"[FirebaseDataService] {rooms.Count}개의 방 배치 저장 성공");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 배치 저장 실패: {e.Message}");
                return false;
            }
        }

        #endregion

        #region 통계 및 분석

        /// <summary>
        /// 방 통계 업데이트
        /// </summary>
        public async Task UpdateRoomStats(string roomId, string statType, int increment = 1)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(roomId))
                {
                    return;
                }

                DocumentReference docRef = db.Collection("rooms").Document(roomId);

                var updates = new Dictionary<string, object>
                {
                    [statType] = FieldValue.Increment(increment),
                    ["lastUpdated"] = FieldValue.ServerTimestamp
                };

                await docRef.UpdateAsync(updates);
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 통계 업데이트 실패: {e.Message}");
            }
        }

        /// <summary>
        /// 서버 로그 기록
        /// </summary>
        public async Task LogServerEvent(ServerLog log)
        {
            try
            {
                if (!IsInitialized || log == null)
                {
                    return;
                }

                log.logId = Guid.NewGuid().ToString();
                log.timestamp = Timestamp.GetCurrentTimestamp();

                DocumentReference docRef = db.Collection("serverLogs").Document(log.logId);
                await docRef.SetAsync(log);
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 서버 로그 기록 실패: {e.Message}");
            }
        }

        #endregion

        private void OnDestroy()
        {
            if (auth != null)
            {
                auth.StateChanged -= OnAuthStateChangedHandler;
            }
        }
    }
}