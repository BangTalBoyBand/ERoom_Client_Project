// 우선은 주석처리

// using System;
// using System.Collections;
// using System.Collections.Generic;
// using UnityEngine;
// using Firebase;
// using Firebase.Analytics;
// using Firebase.Crashlytics;
// using Firebase.Extensions;
//
// namespace Manager
// {
//     public class FirebaseErrorLogger : MonoBehaviour
//     {
//         private static FirebaseErrorLogger _instance;
//
//         public static FirebaseErrorLogger Instance
//         {
//             get
//             {
//                 if (_instance == null)
//                 {
//                     GameObject go = new GameObject("FirebaseErrorLogger");
//                     _instance = go.AddComponent<FirebaseErrorLogger>();
//                     DontDestroyOnLoad(go);
//                 }
//
//                 return _instance;
//             }
//         }
//
//         private bool _isInitialized = false;
//         private Queue<LogEntry> _pendingLogs = new Queue<LogEntry>();
//         private const int MaxPendingLogs = 100;
//
//         [Serializable]
//         private class LogEntry
//         {
//             public string message;
//             public string category;
//             public Dictionary<string, string> Parameters;
//             public LogSeverity severity;
//             public DateTime Timestamp;
//
//             public LogEntry(string message, string category, Dictionary<string, string> parameters,
//                 LogSeverity severity)
//             {
//                 this.message = message;
//                 this.category = category;
//                 this.Parameters = parameters;
//                 this.severity = severity;
//                 this.Timestamp = DateTime.UtcNow;
//             }
//         }
//
//         public enum LogSeverity
//         {
//             Info,
//             Warning,
//             Error,
//             Fatal
//         }
//
//         private void Awake()
//         {
//             if (_instance != null && _instance != this)
//             {
//                 Destroy(gameObject);
//                 return;
//             }
//
//             _instance = this;
//             DontDestroyOnLoad(gameObject);
//             InitializeFirebase();
//         }
//
//         private void InitializeFirebase()
//         {
//             // Firebase 초기화가 완료된 후에만 로깅 시스템을 초기화
//             FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
//             {
//                 var dependencyStatus = task.Result;
//                 if (dependencyStatus == DependencyStatus.Available)
//                 {
//                     // Firebase가 이미 초기화되어 있는지 확인
//                     try
//                     {
//                         FirebaseApp app = FirebaseApp.DefaultInstance;
//                         if (app == null)
//                         {
//                             Debug.LogError("Firebase 앱 인스턴스가 없습니다. 다른 스크립트에서 초기화되었는지 확인하세요.");
//                             return;
//                         }
//
//                         // Analytics 활성화
//                         FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
//
//                         // Crashlytics 활성화
//                         Crashlytics.IsCrashlyticsCollectionEnabled = true;
//
//                         _isInitialized = true;
//
//                         // 초기화 이전에 쌓인 로그 처리
//                         ProcessPendingLogs();
//
//                         Debug.Log("Firebase 로그 시스템 초기화 완료");
//                     }
//                     catch (Exception ex)
//                     {
//                         Debug.LogError($"Firebase 로그 시스템 초기화 중 오류 발생: {ex.Message}");
//                     }
//                 }
//                 else
//                 {
//                     Debug.LogError($"Firebase 종속성 해결 실패: {dependencyStatus}");
//                 }
//             });
//         }
//
//         private void ProcessPendingLogs()
//         {
//             if (!_isInitialized) return;
//
//             UnityMainThreadDispatcher.Instance().Enqueue(() =>
//             {
//                 int processedCount = 0;
//                 while (_pendingLogs.Count > 0 && processedCount < 20) // 한 번에 최대 20개까지 처리
//                 {
//                     LogEntry entry = _pendingLogs.Dequeue();
//                     SendLogToFirebase(entry);
//                     processedCount++;
//                 }
//
//                 // 나머지 로그가 있으면 다음 프레임에 계속 처리
//                 if (_pendingLogs.Count > 0)
//                 {
//                     ProcessPendingLogs();
//                 }
//             });
//         }
//
//         private void SendLogToFirebase(LogEntry entry)
//         {
//             // Crashlytics에 로그 기록
//             string logMessage = $"[{entry.category}] {entry.message} ({entry.Timestamp:yyyy-MM-dd HH:mm:ss})";
//             Crashlytics.Log(logMessage);
//
//             // 추가 매개변수 기록
//             if (entry.Parameters != null)
//             {
//                 foreach (var param in entry.Parameters)
//                 {
//                     Crashlytics.SetCustomKey(param.Key, param.Value);
//                 }
//             }
//
//             // 심각한 오류일 경우 Crashlytics에 예외로 기록
//             if (entry.severity == LogSeverity.Error || entry.severity == LogSeverity.Fatal)
//             {
//                 // Analytics에 오류 이벤트로 기록
//                 Dictionary<string, object> analyticsParams = new Dictionary<string, object>();
//                 analyticsParams["error_message"] = entry.message;
//                 analyticsParams["error_category"] = entry.category;
//                 analyticsParams["timestamp"] = entry.Timestamp.ToString("o");
//
//                 if (entry.Parameters != null)
//                 {
//                     foreach (var param in entry.Parameters)
//                     {
//                         analyticsParams[param.Key] = param.Value;
//                     }
//                 }
//
//                 LogEvent("app_error", analyticsParams);
//
//                 // Crashlytics에 예외 기록 (심각한 오류일 경우)
//                 if (entry.severity == LogSeverity.Fatal)
//                 {
//                     Exception exception = new Exception($"{entry.category}: {entry.message}");
//                     Crashlytics.LogException(exception);
//                 }
//             }
//             else
//             {
//                 // 일반 이벤트로 기록
//                 Dictionary<string, object> analyticsParams = new Dictionary<string, object>();
//                 analyticsParams["message"] = entry.message;
//                 analyticsParams["timestamp"] = entry.Timestamp.ToString("o");
//
//                 if (entry.Parameters != null)
//                 {
//                     foreach (var param in entry.Parameters)
//                     {
//                         analyticsParams[param.Key] = param.Value;
//                     }
//                 }
//
//                 LogEvent(entry.category, analyticsParams);
//             }
//         }
//
//         public void LogMessage(string message, string category = "general",
//             Dictionary<string, string> parameters = null, LogSeverity severity = LogSeverity.Info)
//         {
//             LogEntry entry = new LogEntry(message, category, parameters, severity);
//
//             // Unity 콘솔에도 표시
//             switch (severity)
//             {
//                 case LogSeverity.Info:
//                     Debug.Log($"[{category}] {message}");
//                     break;
//                 case LogSeverity.Warning:
//                     Debug.LogWarning($"[{category}] {message}");
//                     break;
//                 case LogSeverity.Error:
//                 case LogSeverity.Fatal:
//                     Debug.LogError($"[{category}] {message}");
//                     break;
//             }
//
//             if (!_isInitialized)
//             {
//                 // Firebase가 아직 초기화되지 않은 경우 대기열에 추가
//                 if (_pendingLogs.Count < MaxPendingLogs)
//                 {
//                     _pendingLogs.Enqueue(entry);
//                 }
//                 else
//                 {
//                     Debug.LogWarning($"로그 대기열이 가득 찼습니다. 로그 무시: {message}");
//                 }
//
//                 return;
//             }
//
//             // Firebase에 로그 전송
//             SendLogToFirebase(entry);
//         }
//
//         public void LogLoginEvent(bool isSuccess, string userId, string loginMethod,
//             Dictionary<string, string> additionalInfo = null)
//         {
//             Dictionary<string, string> parameters = new Dictionary<string, string>();
//             parameters["user_id"] = userId;
//             parameters["login_method"] = loginMethod;
//             parameters["device_model"] = SystemInfo.deviceModel;
//             parameters["device_id"] = SystemInfo.deviceUniqueIdentifier;
//             parameters["platform"] = Application.platform.ToString();
//
//             if (additionalInfo != null)
//             {
//                 foreach (var item in additionalInfo)
//                 {
//                     parameters[item.Key] = item.Value;
//                 }
//             }
//
//             if (isSuccess)
//             {
//                 LogMessage("로그인 성공", "auth_success", parameters, LogSeverity.Info);
//
//                 // 로그인 성공 시 사용자 ID 설정
//                 SetUserId(userId);
//             }
//             else
//             {
//                 LogMessage("로그인 실패", "auth_error", parameters, LogSeverity.Error);
//             }
//         }
//
//         public void LogRegistrationEvent(bool isSuccess, string userId,
//             Dictionary<string, string> additionalInfo = null)
//         {
//             Dictionary<string, string> parameters = new Dictionary<string, string>();
//             parameters["user_id"] = userId;
//             parameters["device_model"] = SystemInfo.deviceModel;
//             parameters["device_id"] = SystemInfo.deviceUniqueIdentifier;
//             parameters["platform"] = Application.platform.ToString();
//
//             if (additionalInfo != null)
//             {
//                 foreach (var item in additionalInfo)
//                 {
//                     parameters[item.Key] = item.Value;
//                 }
//             }
//
//             if (isSuccess)
//             {
//                 LogMessage("회원가입 성공", "registration_success", parameters, LogSeverity.Info);
//
//                 // 회원가입 성공 시 사용자 ID 설정
//                 SetUserId(userId);
//             }
//             else
//             {
//                 LogMessage("회원가입 실패", "registration_error", parameters, LogSeverity.Error);
//             }
//         }
//
//         public void LogException(Exception exception, string context = "", Dictionary<string, string> parameters = null)
//         {
//             Dictionary<string, string> exceptionParams = parameters ?? new Dictionary<string, string>();
//             exceptionParams["exception_type"] = exception.GetType().Name;
//             exceptionParams["exception_message"] = exception.Message;
//             exceptionParams["exception_stack"] = exception.StackTrace;
//             exceptionParams["context"] = context;
//
//             LogMessage(exception.Message, "exception", exceptionParams, LogSeverity.Error);
//
//             // 심각한 예외는 직접 Crashlytics에 기록
//             if (_isInitialized)
//             {
//                 Crashlytics.LogException(exception);
//             }
//         }
//
//         private void LogEvent(string eventName, Dictionary<string, object> parameters)
//         {
//             if (!_isInitialized) return;
//
//             try
//             {
//                 // 매개변수를 Firebase Analytics 형식으로 변환
//                 List<Parameter> firebaseParams = new List<Parameter>();
//
//                 foreach (var param in parameters)
//                 {
//                     // 특정 타입에 따라 파라미터 생성
//                     if (param.Value is string stringValue)
//                     {
//                         firebaseParams.Add(new Parameter(param.Key, stringValue));
//                     }
//                     else if (param.Value is long longValue)
//                     {
//                         firebaseParams.Add(new Parameter(param.Key, longValue));
//                     }
//                     else if (param.Value is double doubleValue)
//                     {
//                         firebaseParams.Add(new Parameter(param.Key, doubleValue));
//                     }
//                     else if (param.Value is int intValue)
//                     {
//                         firebaseParams.Add(new Parameter(param.Key, (long)intValue));
//                     }
//                     else if (param.Value is float floatValue)
//                     {
//                         firebaseParams.Add(new Parameter(param.Key, (double)floatValue));
//                     }
//                     else if (param.Value is bool boolValue)
//                     {
//                         firebaseParams.Add(new Parameter(param.Key, boolValue ? "true" : "false"));
//                     }
//                     else if (param.Value is DateTime dateTimeValue)
//                     {
//                         firebaseParams.Add(new Parameter(param.Key, dateTimeValue.ToString("o")));
//                     }
//                     else
//                     {
//                         // 기타 타입은 문자열로 변환
//                         firebaseParams.Add(new Parameter(param.Key, param.Value.ToString()));
//                     }
//                 }
//
//                 // 이벤트 기록
//                 FirebaseAnalytics.LogEvent(eventName, firebaseParams.ToArray());
//             }
//             catch (Exception ex)
//             {
//                 Debug.LogError($"Analytics 이벤트 로깅 중 오류: {ex.Message}");
//             }
//         }
//
//         public void SetUserId(string userId)
//         {
//             if (!_isInitialized) return;
//
//             try
//             {
//                 FirebaseAnalytics.SetUserId(userId);
//                 Crashlytics.SetUserId(userId);
//             }
//             catch (Exception ex)
//             {
//                 Debug.LogError($"사용자 ID 설정 중 오류: {ex.Message}");
//             }
//         }
//
//         public void SetUserProperty(string name, string value)
//         {
//             if (!_isInitialized) return;
//
//             try
//             {
//                 FirebaseAnalytics.SetUserProperty(name, value);
//                 Crashlytics.SetCustomKey(name, value);
//             }
//             catch (Exception ex)
//             {
//                 Debug.LogError($"사용자 속성 설정 중 오류: {ex.Message}");
//             }
//         }
//     }
// }