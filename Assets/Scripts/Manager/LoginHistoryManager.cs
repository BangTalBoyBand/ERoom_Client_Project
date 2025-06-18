using Firebase;
using Firebase.Auth; // Firebase 인증 서비스를 사용하는 경우
using Firebase.Firestore;
using Firebase.Extensions; // ContinueWithOnMainThread 등을 사용하기 위해

using System.Collections.Generic;
using UnityEngine;
using System; // DateTime 사용을 위해
using UnityEngine.InputSystem; // 새 Input System 패키지 사용

// 싱글톤 패턴을 추가하여 Manager.LoginHistoryManager.Instance로 접근 가능하게 합니다.
namespace Manager
{
    public class LoginHistoryManager : MonoBehaviour
    {
        private static LoginHistoryManager _instance;

        // 로깅 중복 방지를 위한 필드 변수 추가
        private Dictionary<string, long> _recentLogs = new Dictionary<string, long>();
        private const int DuplicatePreventionTimeMs = 10000; // 중복 방지
        
        public static LoginHistoryManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindFirstObjectByType<LoginHistoryManager>(); 
                    if (_instance == null)
                    {
                        Debug.LogError("씬에 인스턴스가 없습니다. SelectScene에 GameObject로 추가되었는지 확인하세요.");
                    }
                }
                return _instance;
            }
        }
        
        private FirebaseFirestore _db;
        private bool _isFirestoreInitialized = false;
        
        // 초기화 전 로그를 임시 저장할 큐
        private Queue<Action> _pendingLogActions = new Queue<Action>();
        private const int Maxpendinglogs = 50;

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                Debug.LogWarning($"{typeof(LoginHistoryManager).Name}: 중복 인스턴스 파괴."); // 더 명확한 로그
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log($"{typeof(LoginHistoryManager).Name}: 싱글톤 인스턴스 생성 및 DontDestroyOnLoad 적용."); // 로그 추가
            InitializeFirestore();
        }

        private void InitializeFirestore()
        {
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                var dependencyStatus = task.Result;
                if (dependencyStatus == DependencyStatus.Available)
                {
                    try
                    {
                        _db = FirebaseFirestore.DefaultInstance;
                        _isFirestoreInitialized = true; // 초기화 완료!
                        // Debug.Log("Firestore initialized.");

                        ProcessPendingLogActions(); // 초기화 대기열에 쌓인 로그 처리
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"Firestore 초기화 중 오류 발생: {ex.Message}");
                    }
                }
                else
                {
                    Debug.LogError($"Could not resolve Firebase dependencies for Firestore: {dependencyStatus}");
                }
            });
        }

        private void ProcessPendingLogActions()
        {
            while (_pendingLogActions.Count > 0)
            {
                _pendingLogActions.Dequeue().Invoke();
            }
        }

        /// <summary>
        /// 로그인 시도 기록을 Firestore에 저장합니다.
        /// </summary>
        /// <param name="userId">로그인을 시도한 사용자 ID</param>
        /// <param name="isSuccess">로그인 성공 여부</param>
        /// <param name="loginMethod">로그인 방법 (예: "email", "google")</param>
        /// <param name="reason">실패 사유 (성공 시 null 또는 빈 문자열)</param>
        /// <param name="errorCode">오류 코드 (서버 문제 시)</param>
        public void SaveLoginAttempt(string userId, string email, bool isSuccess, string reason = null, AuthError? authErrorCode = null)
        {
            if (!_isFirestoreInitialized)
            {
                // Firestore가 초기화되기 전이면 큐에 추가
                // 큐에 추가 시에도 변경된 파라미터 반영
                if (_pendingLogActions.Count < Maxpendinglogs)
                {
                    _pendingLogActions.Enqueue(() => SaveLoginAttempt(userId, email, isSuccess, reason, authErrorCode));
                    Debug.LogWarning($"Firestore not initialized yet. Login attempt for {userId} queued.");
                }
                else
                {
                    Debug.LogError($"Login history queue full. Dropping log for {userId}.");
                }

                return;
            }

            long currentTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            
            string logKey = $"{userId}_{isSuccess}_{email}"; 
            if (_recentLogs.ContainsKey(logKey))
            {
                long lastLogTime = _recentLogs[logKey];
                if (currentTimestamp - lastLogTime < DuplicatePreventionTimeMs)
                {
                    return;
                }
            }
            
            _recentLogs[logKey] = currentTimestamp;

    
            string status = isSuccess ? "로그인 성공" : "로그인 실패";
            
            if (!isSuccess && !string.IsNullOrEmpty(reason))
            {
                status += ": " + reason;
            }

            Dictionary<string, object> loginAttempt = new Dictionary<string, object>
            {
                { "userId", userId },
                { "email", FirebaseAuth.DefaultInstance.CurrentUser?.Email ?? email },
                { "timestamp", FieldValue.ServerTimestamp },
                { "status", status },
                { "createdAt", currentTimestamp },
                { "sortTimestamp", -currentTimestamp }
            };
            
            if (authErrorCode.HasValue) 
            {
                loginAttempt.Add("authErrorCode", authErrorCode.Value.ToString());
            }

            string docId = (long.MaxValue - currentTimestamp).ToString("D20");

    
            _db.Collection("Login_History").Document(docId).SetAsync(loginAttempt)
                .ContinueWithOnMainThread(task =>
                {
                    if (task.IsCompleted && !task.IsFaulted)
                    {
                    }

                    if (task.IsFaulted)
                    {
                        Debug.LogError($"Failed to log login attempt for {userId}: {task.Exception}");
                    }
                });
        }

        public void LogLoginEvent(bool isSuccess, string userIdFromAuth, string loginMethod, // 'loginMethod'는 현재 SaveLoginAttempt에서 사용하지 않지만, 호출하는 쪽에서 그대로 전달될 수 있으므로 일단 유지합니다.
            Dictionary<string, string> additionalInfo = null, string emailFromAuth = null, AuthError? authErrorCode = null) // 이 부분만 변경되었습니다.
        {
            string reason = null;
            
            if (!isSuccess && additionalInfo != null)
            {
                // 오류 메시지 처리
                if (additionalInfo.ContainsKey("error_message"))
                {
                    reason = additionalInfo["error_message"];
                }
            }

            string userId = FirebaseAuth.DefaultInstance.CurrentUser?.UserId ?? userIdFromAuth;
            string email = FirebaseAuth.DefaultInstance.CurrentUser?.Email ?? emailFromAuth; // 로그인 성공 후 이메일도 가져옴
            
            SaveLoginAttempt(userId, email, isSuccess, reason, authErrorCode); 
        }
        
        // AuthManager에서 호출하므로 임시로 추가 (원래 의도는 FirebaseErrorLogger에서 처리)
        public void LogRegistrationEvent(bool isSuccess, string userId, 
            Dictionary<string, string> additionalInfo = null, string emailFromAuth = null, AuthError? authErrorCode = null) // 이 부분만 변경되었습니다.
        {
            string reason = null;
            if (!isSuccess && additionalInfo != null && additionalInfo.ContainsKey("error_message"))
            {
                reason = additionalInfo["error_message"];
            }

            string email = FirebaseAuth.DefaultInstance.CurrentUser?.Email ?? emailFromAuth;

            SaveLoginAttempt(userId, email, isSuccess, reason, authErrorCode);
        }

        public void LogException(Exception exception, string context = "", Dictionary<string, string> parameters = null)
        {
            Debug.LogError(
                $"[Exception Logged by LoginHistoryManager] Context: {context}, Message: {exception.Message}, Stack: {exception.StackTrace}");
        }
        
        private void CleanupOldLogKeys()
        {
            long currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            List<string> keysToRemove = new List<string>();

            foreach (var entry in _recentLogs)
            {
                // 5분 이상 지난 로그 키는 제거
                if (currentTime - entry.Value > 300000)
                {
                    keysToRemove.Add(entry.Key);
                }
            }

            foreach (var key in keysToRemove)
            {
                _recentLogs.Remove(key);
            }
        }

        // 일정 간격으로 정리 작업 수행 (예: 5분마다)
        private float _cleanupTimer = 0f;
        private const float CleanupInterval = 300f; // 5분

        void LateUpdate()
        {
            _cleanupTimer += Time.deltaTime;
            if (_cleanupTimer >= CleanupInterval)
            {
                CleanupOldLogKeys();
                _cleanupTimer = 0f;
            }
        }
    }
}
