using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using Firebase.Storage;
using UnityEngine;
using Newtonsoft.Json.Linq;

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
                    _instance = FindFirstObjectByType<FirebaseDataService>();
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

        private FirebaseApp _app;
        private FirebaseAuth _auth;
        private FirebaseFirestore _db;
        private FirebaseStorage _storage;

        public bool IsInitialized { get; private set; }
        public string CurrentUserId => _auth?.CurrentUser?.UserId;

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
                    _app = FirebaseApp.DefaultInstance;
                    _auth = FirebaseAuth.DefaultInstance;
                    _db = FirebaseFirestore.DefaultInstance;
                    _storage = FirebaseStorage.DefaultInstance;

                    _auth.StateChanged += OnAuthStateChangedHandler;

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
            OnAuthStateChanged?.Invoke(_auth.CurrentUser);
        }

        #region 방(Room) 데이터 관리

        /// <summary>
        /// 방 데이터 저장
        /// </summary>
        public async Task<bool> SaveRoom(Manager.RoomData roomData)
        {
            try
            {
                if (!IsInitialized || roomData == null)
                {
                    Debug.LogError("[FirebaseDataService] 초기화되지 않았거나 데이터가 없습니다.");
                    return false;
                }
                roomData.Theme = ConvertThemeToEnglish(roomData.Theme);

                bool isNewRoom = string.IsNullOrEmpty(roomData.RoomId);
                if (string.IsNullOrEmpty(roomData.CreatorId))
                {
                    UserData currentUser = await LoadUser(CurrentUserId);
                    if (!string.IsNullOrEmpty(currentUser?.Username))
                        roomData.CreatorId = currentUser.Username;
                    else if (!string.IsNullOrEmpty(currentUser?.Email))
                        roomData.CreatorId = currentUser.Email.Split('@')[0];
                    else
                        roomData.CreatorId = "Unknown";
                }

                if (isNewRoom)
                {
                    roomData.RoomId = Guid.NewGuid().ToString();
                }

                if (isNewRoom)
                {
                    roomData.RoomId = Guid.NewGuid().ToString();
                    roomData.Version = 0;
                    roomData.CreatedDate = Timestamp.GetCurrentTimestamp();
                }
                else
                {
                    roomData.Version += 1;
                }

                if (roomData.CreatedDate == null)
                {
                    roomData.CreatedDate = Timestamp.GetCurrentTimestamp();
                }

                roomData.LastUpdated = Timestamp.GetCurrentTimestamp();

                DocumentReference docRef = _db.Collection("Room").Document(roomData.RoomId);
                await docRef.SetAsync(roomData);

                Debug.Log($"[FirebaseDataService] 방 저장 성공: {roomData.RoomId}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 방 저장 실패: {e.Message}");
                return false;
            }
        }

        public Manager.RoomData MapToFirestoreRoomData(UI.Data.RoomData unityRoom)
        {
            return new RoomData
            {
                RoomId = unityRoom.roomId,
                RoomTitle = unityRoom.roomTitle,
                RoomDescription = unityRoom.roomDescription,
                Theme = unityRoom.themeName,
                Difficulty = unityRoom.difficulty.ToString(),
                LikeCount = unityRoom.likeCount,
                PlayCount = unityRoom.playCount,
                // CurrentPlayers = unityRoom.currentPlayers,
                CreatorId = unityRoom.creatorName,
                CreatedDate = Timestamp.FromDateTime(unityRoom.createdDate.ToUniversalTime()),
                LastUpdated = Timestamp.FromDateTime(unityRoom.lastUpdated.ToUniversalTime()),
                Thumbnail = unityRoom.thumbnail != null ? ConvertThumbnailToBase64(unityRoom.thumbnail) : "",
                RoomPrefabUrl = "",
                Version = 1,
                CommentAuthorIds = new List<string>(),
                Objects = new List<RoomObject>(),
                Keywords = unityRoom.keywords ?? new List<string>()
            };
        }

        private string ConvertThumbnailToBase64(Texture2D texture)
        {
            if (texture == null) return "";
            byte[] bytes = texture.EncodeToPNG();
            return Convert.ToBase64String(bytes);
        }

        private static readonly Dictionary<string, string> ThemeKoreanToEnglish = new Dictionary<string, string>
        {
            { "빅토리아", "victoria" },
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
        
        public async Task<bool> SaveRoomFromJson(string jsonString)
        {
            var jsonObj = JObject.Parse(jsonString);

            string roomId = (string)jsonObj["ruid"];
            if (string.IsNullOrEmpty(roomId))
                return false;

            var now = Timestamp.GetCurrentTimestamp();

            var roomData = new RoomData
            {
                RoomId = roomId,
                Theme = (string)jsonObj["theme"],
                Difficulty = (string)jsonObj["difficulty"],
                Keywords = jsonObj["keywords"]?.ToObject<List<string>>() ?? new List<string>(),
                Objects = (jsonObj["objects"] is JArray objectsArray)
                    ? objectsArray.Select(obj => new RoomObject
                    {
                        Type = (string)obj["type"],
                        Name = (string)obj["name"],
                        Description = (string)obj["description"]
                    }).ToList()
                    : new List<RoomObject>(),
                LastUpdated = now,
            };

            return await SaveRoom(roomData);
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

                DocumentReference docRef = _db.Collection("Room").Document(roomId);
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

                Query query = _db.Collection("Room");
                // .WhereEqualTo("isPublished", true);

                // 필터 적용
                if (!string.IsNullOrEmpty(filterTheme))
                {
                    query = query.WhereEqualTo("Theme", filterTheme);
                }

                if (!string.IsNullOrEmpty(filterDifficulty))
                {
                    query = query.WhereEqualTo("Difficulty", filterDifficulty);
                }

                // 정렬 및 페이징
                query = query.OrderByDescending("CreatedDate").Limit(limit);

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
                // Query query = _db.Collection("Room")
                //     .WhereEqualTo("IsPublished", true);
                string searchStart = searchQuery;
                string searchEnd = searchQuery + '\uf8ff'; // Unicode 최댓값으로 범위 설정

                Query query = _db.Collection("Room")
                    .WhereGreaterThanOrEqualTo("RoomTitle", searchStart)
                    .WhereLessThan("RoomTitle", searchEnd)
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

                RoomData roomData = await LoadRoom(roomId);
                if (roomData == null)
                    return false;

                DocumentReference docRef = _db.Collection("Room").Document(roomId);
                
                updates["LastUpdated"] = FieldValue.ServerTimestamp;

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

                RoomData roomData = await LoadRoom(roomId);
                if (roomData == null)
                    return false;

                DocumentReference docRef = _db.Collection("Room").Document(roomId);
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

        /// <summary>
        /// 플레이 종료 시 PlayCount만 증가
        /// </summary>
        public async Task<bool> CompletePlay(string roomId)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(roomId))
                    return false;

                RoomData roomData = await LoadRoom(roomId);
                if (roomData == null)
                    return false;

                DocumentReference docRef = _db.Collection("Room").Document(roomId);

                var updates = new Dictionary<string, object>
                {
                    ["PlayCount"] = FieldValue.Increment(1)
                };

                await docRef.UpdateAsync(updates);

                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"플레이 완료 처리 실패: {e.Message}");
                return false;
            }
        }

        #endregion

        #region 방 오브젝트 관리

        /// <summary>
        /// 방에서 오브젝트 제거 (RoomData.ObjectIds도 함께 업데이트)
        /// </summary>
        public async Task<bool> RemoveObjectFromRoom(string roomId, string objectId)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(roomId) || string.IsNullOrEmpty(objectId))
                {
                    return false;
                }

                // 먼저 해당 오브젝트 정보를 찾아야 함
                RoomData roomData = await LoadRoom(roomId);
                if (roomData?.Objects == null)
                {
                    return false;
                }

                var objectToRemove = roomData.Objects.FirstOrDefault(obj => obj.ObjectId == objectId);
                if (objectToRemove == null)
                {
                    Debug.LogWarning($"오브젝트를 찾을 수 없습니다: {objectId}");
                    return false;
                }

                DocumentReference roomRef = _db.Collection("Room").Document(roomId);
                await roomRef.UpdateAsync(new Dictionary<string, object>
                {
                    ["Objects"] = FieldValue.ArrayRemove(objectToRemove),
                    ["LastUpdated"] = FieldValue.ServerTimestamp
                });

                Debug.Log($"[FirebaseDataService] 방에서 오브젝트 제거: {roomId} -> {objectId}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 방 오브젝트 제거 실패: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 방에 오브젝트 추가 (RoomData.ObjectIds도 함께 업데이트)
        /// </summary>
        public async Task<bool> AddObjectToRoom(string roomId, RoomObject roomObject)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(roomId) || roomObject == null)
                {
                    return false;
                }

                // ObjectId가 없으면 자동 생성
                if (string.IsNullOrEmpty(roomObject.ObjectId))
                {
                    roomObject.ObjectId = Guid.NewGuid().ToString();
                }
                
                DocumentReference roomRef = _db.Collection("Room").Document(roomId);
                await roomRef.UpdateAsync(new Dictionary<string, object>
                {
                    ["Objects"] = FieldValue.ArrayUnion(roomObject),
                    ["LastUpdated"] = FieldValue.ServerTimestamp
                });

                Debug.Log($"[FirebaseDataService] 방에 오브젝트 추가: {roomId} <- {roomObject.ObjectId}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 방 오브젝트 추가 실패: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 이미 업로드된 URL로부터 RoomObject 생성
        /// </summary>
        public async Task<RoomObject> CreateRoomObjectFromUrl(string downloadUrl, string fileName)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(downloadUrl))
                {
                    Debug.LogError("[FirebaseDataService] 다운로드 URL이 없습니다.");
                    return null;
                }

                // RoomObject 생성 (이미 업로드된 URL 사용)
                RoomObject roomObject = new RoomObject
                {
                    ObjectId = Guid.NewGuid().ToString(),
                    PrefabPath = downloadUrl // 이미 업로드된 URL 직접 사용
                };

                Debug.Log($"[FirebaseDataService] RoomObject 생성 완료!");
                Debug.Log($"[FirebaseDataService] ObjectId: {roomObject.ObjectId}");
                Debug.Log($"[FirebaseDataService] PrefabPath: {roomObject.PrefabPath}");
                await Task.Yield();
                return roomObject;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] RoomObject 생성 실패: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// 3D 모델 파일 업로드 후 path 자동 생성
        /// </summary>
        public async Task<RoomObject> CreateRoomObjectFromFile(byte[] modelData, string fileName)
        {
            try
            {
                if (!IsInitialized || modelData == null || string.IsNullOrEmpty(fileName))
                {
                    Debug.LogError("[FirebaseDataService] 파일 데이터가 없습니다.");
                    return null;
                }

                // 1. Firebase Storage에 FBX 파일 업로드
                string downloadUrl = await UploadFBX(modelData, fileName);

                if (string.IsNullOrEmpty(downloadUrl))
                {
                    Debug.LogError("[FirebaseDataService] 파일 업로드 실패");
                    return null;
                }

                // 2. 업로드된 URL로 RoomObject 생성
                return await CreateRoomObjectFromUrl(downloadUrl, fileName);
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] RoomObject 생성 실패: {e.Message}");
                return null;
            }
        }

        public List<RoomObject> GetRoomObjects(RoomData roomData)
        {
            return roomData?.Objects ?? new List<RoomObject>();
        }

        #endregion

        #region 댓글 관리

        /// <summary>
        /// 댓글 저장
        /// </summary>
        public async Task<bool> SaveComment(Comment comment)
        {
            try
            {
                if (!IsInitialized || comment == null)
                {
                    return false;
                }

                if (string.IsNullOrEmpty(comment.CommentId))
                {
                    comment.CommentId = Guid.NewGuid().ToString();
                }

                if (string.IsNullOrEmpty(comment.UserId))
                {
                    comment.UserId = CurrentUserId;
                }

                comment.Timestamp = Timestamp.GetCurrentTimestamp();

                await _db.RunTransactionAsync(async (transaction) =>
                {
                    DocumentReference commentRef = _db.Collection("Comments").Document(comment.CommentId);
                    transaction.Set(commentRef, comment);

                    RoomData roomData = await LoadRoom(comment.RoomId);
                    if (roomData == null)
                        throw new Exception("방 정보를 찾을 수 없습니다.");

                    DocumentReference roomRef = _db.Collection("Room").Document(comment.RoomId);
                    transaction.Update(roomRef, new Dictionary<string, object>
                    {
                        ["CommentAuthorIds"] = FieldValue.ArrayUnion(comment.UserId)
                    });
                });

                Debug.Log($"[FirebaseDataService] 댓글 저장 성공: {comment.CommentId}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 댓글 저장 실패: {e.Message}");
                return false;
            }
        }

        public async Task<List<Comment>> LoadRoomComments(string roomId, int limit = 50)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(roomId))
                {
                    return new List<Comment>();
                }

                Query query = _db.Collection("Comments")
                    .WhereEqualTo("RoomId", roomId)
                    .OrderByDescending("Timestamp")
                    .Limit(limit);

                QuerySnapshot querySnapshot = await query.GetSnapshotAsync();
                List<Comment> comments = new List<Comment>();

                foreach (DocumentSnapshot document in querySnapshot.Documents)
                {
                    comments.Add(document.ConvertTo<Comment>());
                }

                Debug.Log($"[FirebaseDataService] {comments.Count}개의 댓글 로드 완료");
                return comments;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 댓글 로드 실패: {e.Message}");
                return new List<Comment>();
            }
        }

        /// <summary>
        /// 방에서 특정 사용자의 모든 댓글 삭제 (탈퇴 시 등)
        /// </summary>
        public async Task<bool> RemoveUserCommentsFromRoom(string roomId, string userId)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(roomId) || string.IsNullOrEmpty(userId))
                {
                    return false;
                }

                // 해당 유저의 댓글들을 모두 찾아서 삭제
                Query query = _db.Collection("Comments")
                    .WhereEqualTo("RoomId", roomId)
                    .WhereEqualTo("UserId", userId);

                QuerySnapshot querySnapshot = await query.GetSnapshotAsync();

                // 트랜잭션으로 댓글 삭제 + 방에서 작성자 ID 제거
                await _db.RunTransactionAsync(async (transaction) =>
                {
                    foreach (DocumentSnapshot document in querySnapshot.Documents)
                    {
                        transaction.Delete(document.Reference);
                    }

                    RoomData roomData = await LoadRoom(roomId);
                    if (roomData == null)
                        throw new Exception("방 정보를 찾을 수 없습니다.");

                    DocumentReference roomRef = _db.Collection("Room").Document(roomId);
                    transaction.Update(roomRef, new Dictionary<string, object>
                    {
                        ["CommentAuthorIds"] = FieldValue.ArrayRemove(userId)
                    });
                });

                Debug.Log($"[FirebaseDataService] 사용자 댓글 제거 완료: {roomId} - {userId}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 사용자 댓글 제거 실패: {e.Message}");
                return false;
            }
        }

        #endregion

        #region 유저 데이터 관리

        /// <summary>
        /// 유저 데이터 저장 (회원가입 및 프로필 업데이트용)
        /// </summary>
        public async Task<bool> SaveUser(string email, string username, string uid = null)
        {
            try
            {
                if (!IsInitialized)
                {
                    Debug.LogError("[FirebaseDataService] 초기화되지 않았습니다.");
                    return false;
                }

                // 기본 유저 ID 설정
                string userId = uid ?? CurrentUserId ?? Guid.NewGuid().ToString();

                // 현재 시간
                Timestamp currentTime = Timestamp.GetCurrentTimestamp();

                // 기존 유저 데이터 확인 (이미 있으면 업데이트, 없으면 새로 생성)
                DocumentReference docRef = _db.Collection("User").Document(userId);
                DocumentSnapshot snapshot = await docRef.GetSnapshotAsync();

                if (snapshot.Exists)
                {
                    // 기존 유저 업데이트 - 로그인 시간만 업데이트
                    await docRef.UpdateAsync(new Dictionary<string, object>
                    {
                        ["LastLoginAt"] = currentTime
                    });

                    Debug.Log($"[FirebaseDataService] 유저 로그인 시간 업데이트: {userId}");
                    return true;
                }
                else
                {
                    // 신규 유저 생성 - 기본값으로 초기화
                    UserData newUser = new UserData()
                    {
                        AvatarUrl = "",
                        Bio = "신규 유저 입니다.",
                        CanChangeUsername = true,
                        CreatedAt = currentTime,
                        Credits = 0,
                        DisplayName = username,
                        Email = email,
                        LastLoginAt = currentTime,
                        Level = 1,
                        Points = 0,
                        Role = "user",
                        Settings = new UserSettings
                        {
                            Achievements = true,
                            FriendRequests = true,
                            GameInvites = true,
                            Marketing = false,
                            Messages = true,
                            Updates = true
                        },
                        Social = new UserSocial
                        {
                            // Social 기본값 설정
                            Blocked = new List<string>(),
                            Followers = new List<string>(),
                            Following = new List<string>(),
                            FriendCount = 0,
                            Friends = new List<string>()
                        },
                        Stats = new UserStats
                        {
                            // Stats 기본값 설정
                            Achievements = new List<string>(),
                            TotalPlayTime = 0
                        },
                        Uid = userId,
                        UpdatedAt = currentTime,
                        Username = username
                    };

                    await docRef.SetAsync(newUser);

                    Debug.Log($"[FirebaseDataService] 신규 유저 생성 완료: {userId}");
                    return true;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 유저 저장 실패: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 사용자 이름 중복 확인
        /// </summary>
        public async Task<bool> IsUsernameAlreadyTaken(string username)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(username))
                {
                    return false;
                }

                Query query = _db.Collection("User")
                    .WhereEqualTo("Username", username)
                    .Limit(1);

                QuerySnapshot snapshot = await query.GetSnapshotAsync();

                // 결과가 있으면 이미 사용 중
                return snapshot.Count > 0;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 사용자 이름 중복 확인 실패: {e.Message}");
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

                DocumentReference docRef = _db.Collection("User").Document(userId);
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
        /// 유저 플레이 시간 추가
        /// </summary>
        public async Task<bool> AddPlayTime(string userId, long additionalMinutes)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(userId))
                {
                    return false;
                }

                DocumentReference docRef = _db.Collection("User").Document(userId);

                var updates = new Dictionary<string, object>
                {
                    ["TotalPlayTime"] = FieldValue.Increment(additionalMinutes),
                    ["LastLoginDate"] = FieldValue.ServerTimestamp
                };

                await docRef.UpdateAsync(updates);

                Debug.Log($"[FirebaseDataService] 플레이 시간 추가: {userId} (+{additionalMinutes}분)");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 플레이 시간 추가 실패: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 유저 프로필 업데이트
        /// </summary>
        public async Task<bool> UpdateUserProfile(string userId, Dictionary<string, object> updates)
        {
            try
            {
                if (!IsInitialized || string.IsNullOrEmpty(userId))
                {
                    return false;
                }

                // 업데이트 시간 추가
                updates["UpdatedAt"] = Timestamp.GetCurrentTimestamp();

                DocumentReference docRef = _db.Collection("User").Document(userId);
                await docRef.UpdateAsync(updates);

                Debug.Log($"[FirebaseDataService] 유저 프로필 업데이트 성공: {userId}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 유저 프로필 업데이트 실패: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 사용자 프로필 이미지 업데이트
        /// </summary>
        public async Task<bool> UpdateUserAvatar(string userId, string avatarUrl)
        {
            var updates = new Dictionary<string, object>
            {
                ["AvatarUrl"] = avatarUrl
            };

            return await UpdateUserProfile(userId, updates);
        }

        /// <summary>
        /// 사용자 소개글 업데이트
        /// </summary>
        public async Task<bool> UpdateUserBio(string userId, string bio)
        {
            var updates = new Dictionary<string, object>
            {
                ["Bio"] = bio
            };

            return await UpdateUserProfile(userId, updates);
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

                string path = $"object/fbx/{DateTime.UtcNow.Ticks}_{fileName}";
                StorageReference fbxRef = _storage.GetReference(path);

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

                string fileName = $"thumbnail/{roomId}_{DateTime.UtcNow.Ticks}.jpg";
                StorageReference imageRef = _storage.GetReference(fileName);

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

                StorageReference fileRef = _storage.GetReference(storagePath);
                return (await fileRef.GetDownloadUrlAsync()).ToString();
            }
            catch (Exception e)
            {
                Debug.LogError($"[FirebaseDataService] 다운로드 URL 가져오기 실패: {e.Message}");
                return null;
            }
        }

        #endregion

        private void OnDestroy()
        {
            if (_auth != null)
            {
                _auth.StateChanged -= OnAuthStateChangedHandler;
            }
        }
    }
}