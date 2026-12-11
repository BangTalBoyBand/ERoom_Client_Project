using System;
using System.Collections;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Networking;
using System.Text;
using System.Linq;
using System.Net;
using Newtonsoft.Json;
using System.Security.Cryptography;

namespace Manager
{
    public class FirebaseAuthManager : MonoBehaviour
    {
        #region Constants

        private const int RedirectPort = 8888;
        private const int CodeVerifierByteLenght = 32;
        private static readonly string RedirectUri = $"http://127.0.0.1:{RedirectPort}/firebase-auth-redirect/";

        #endregion

        #region Public Properties

        public static FirebaseAuthManager Instance { get; private set; }
        public bool IsLoggedIn => _currentUser != null;
        public string CurrentUserId => _currentUser?.UserId;
        public string CurrentUserEmail => _currentUser?.Email;
        public string CurrentUserDisplayName => _currentUser?.DisplayName;

        #endregion

        #region Private Fields

        private FirebaseAuth _auth;
        private FirebaseUser _currentUser;

        [Header("Firebase Configuration")] 
        public string firebaseWebApiKey;
        public string googleWebClientId;
        public string googleWebClientSecret;

        private HttpListener _listener;
        private string _pkceCodeVerifier;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            if (!InitializeSingleton()) return;

            InitializeFirebase();
        }

        private void OnDestroy()
        {
            CleanupResources();
        }

        #endregion

        #region Initialization

        private bool InitializeSingleton()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return false;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            return true;
        }

        private void InitializeFirebase()
        {
            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.Result == DependencyStatus.Available)
                {
                    _auth = FirebaseAuth.DefaultInstance;
                    _auth.StateChanged += AuthStateChanged;
                    AuthStateChanged(this, null);
                    Debug.Log("Firebase Auth 초기화 완료");
                }
                else
                {
                    LogError($"Firebase 초기화 실패: {task.Result}");
                }
            });
        }

        private void CleanupResources()
        {
            if (_auth != null)
                _auth.StateChanged -= AuthStateChanged;

            StopHttpListener();
        }

        #endregion

        #region Authentication State Management

        private void AuthStateChanged(object sender, EventArgs e)
        {
            FirebaseUser previousUser = _currentUser;
            _currentUser = _auth.CurrentUser;
        }

        #endregion

        #region Public Authentication Methods

        public async Task<string> GetIdToken()
        {
            if (_currentUser == null) return null;

            try
            {
                return await _currentUser.TokenAsync(true);
            }
            catch (Exception e)
            {
                LogError($"ID 토큰 가져오기 실패: {e.Message}");
                return null;
            }
        }

        public void Logout()
        {
            ValidateAuthInitialized();
            _auth.SignOut();
            Debug.Log("로그아웃 완료");
        }

        public async Task LoginWithEmail(string email, string password)
        {
            ValidateAuthInitialized();

            try
            {
                await _auth.SignInWithEmailAndPasswordAsync(email, password);
                Debug.Log("이메일 로그인 성공");
                LoginHistoryManager.Instance.LogLoginEvent(true, _currentUser.UserId, "EmailPassword", null, _currentUser.Email);

            }
            catch (Exception e)
            {
                LogAuthError("이메일 로그인", e);
                AuthError? authErrorCode = null;
                if (e is FirebaseException fe)
                {
                    authErrorCode = (AuthError)fe.ErrorCode;
                }

                Dictionary<string, string> additionalInfo = new Dictionary<string, string>();
                additionalInfo["error_message"] = e.Message;

                LoginHistoryManager.Instance.LogLoginEvent(false, "UnknownUser", "EmailPassword", additionalInfo, email, authErrorCode);
                throw; // 기존 예외 다시 던지기
            }
        }

        public async Task SignInWithGoogle()
        {
            ValidateAuthInitialized();
            await SignInWithGoogleWeb();
        }

        public bool HasSession()
        {
            return _auth?.CurrentUser != null;
        }

        #endregion

        #region Google Web Sign-In

        private async Task SignInWithGoogleWeb()
        {
            var (authUrl, codeVerifier) = CreateGoogleAuthUrl();
            _pkceCodeVerifier = codeVerifier;

            StartHttpListener();
            Application.OpenURL(authUrl);

            try
            {
                string authCode = await WaitForAuthorizationCode();
                await ExchangeCodeForToken(authCode);

                int waitCount = 0;
                while (Manager.FirebaseDataService.Instance != null && !Manager.FirebaseDataService.Instance.IsInitialized && waitCount < 100)
                {
                    await Task.Delay(100);
                    waitCount++;
                }

                if (Manager.FirebaseDataService.Instance != null && Manager.FirebaseDataService.Instance.IsInitialized)
                {
                    string email = _currentUser.Email;
                    string username = !string.IsNullOrEmpty(_currentUser.DisplayName)
                        ? _currentUser.DisplayName
                        : (email?.Split('@')[0] ?? "google_user");
                    string uid = _currentUser.UserId;
                    
                    await Manager.FirebaseDataService.Instance.SaveUser(email, username, uid);
                }
                
                LoginHistoryManager.Instance.LogLoginEvent(true, _currentUser.UserId, "GoogleWeb", null, _currentUser.Email);
            }
            catch (Exception ex)
            {
                LogError($"Google 로그인 과정 오류: {ex.Message}");
                // Google 로그인 실패 시 로그 기록
                AuthError? authErrorCode = null;
                if (ex is FirebaseException fe)
                {
                    authErrorCode = (AuthError)fe.ErrorCode;
                }

                Dictionary<string, string> additionalInfo = new Dictionary<string, string>();
                additionalInfo["error_message"] = ex.Message;

                LoginHistoryManager.Instance.LogLoginEvent(false, "UnknownGoogleUser", "GoogleWeb", additionalInfo, null, authErrorCode);
                throw;
            }
            finally
            {
                StopHttpListener();
            }
        }

        private (string authUrl, string codeVerifier) CreateGoogleAuthUrl()
        {
            string codeVerifier = GenerateCodeVerifier();
            string codeChallenge = GenerateSha256Hash(codeVerifier);

            Debug.Log($"Code Verifier 생성: {codeVerifier.Substring(0, 10)}...");
            Debug.Log($"Code Challenge 생성: {codeChallenge.Substring(0, 10)}...");

            string authUrl = $"https://accounts.google.com/o/oauth2/v2/auth?" +
                             $"client_id={Uri.EscapeDataString(googleWebClientId)}&" +
                             $"redirect_uri={Uri.EscapeDataString(RedirectUri)}&" +
                             "response_type=code&" +
                             "scope=openid%20email%20profile&" +
                             "access_type=offline&" +
                             "prompt=select_account%20consent&" +
                             $"code_challenge={Uri.EscapeDataString(codeChallenge)}&" +
                             "code_challenge_method=S256";

            Debug.Log($"Google Auth URL 생성 완료");
            return (authUrl, codeVerifier);
        }

        private void StartHttpListener()
        {
            StopHttpListener(); // 기존 리스너 정리

            _listener = new HttpListener();
            _listener.Prefixes.Add(RedirectUri);

            try
            {
                _listener.Start();
                Debug.Log($"HTTP 리스너 시작: {RedirectUri}");
            }
            catch (HttpListenerException ex)
            {
                LogError($"HttpListener 시작 실패 (포트 {RedirectUri}): {ex.Message}");
                throw new Exception("로컬 웹 서버 시작 실패", ex);
            }
        }

        private async Task<string> WaitForAuthorizationCode()
        {
            Debug.Log("인증 코드 대기 중...");
    
            HttpListenerContext receivedContext = null;
            TaskCompletionSource<string> tcs = new TaskCompletionSource<string>(); // Task 결과 반환용

            _ = Task.Run(async () =>
            {
                try
                {
                    HttpListenerContext context = await _listener.GetContextAsync();
                    Debug.Log($"HttpListener 응답 수신: {context.Request.Url}");

                    // --- 중요 수정: 응답을 받은 즉시 웹 브라우저에 성공 페이지 전송 ---
                    SendSuccessResponse(context.Response); 
                    // -----------------------------------------------------------

                    string authCode = ParseAuthorizationCode(context.Request.Url.Query);
                    if (string.IsNullOrEmpty(authCode))
                    {
                        string error = ParseErrorFromQuery(context.Request.Url.Query);
                        tcs.SetException(new Exception($"인증 코드를 받지 못했습니다. 오류: {error}"));
                    }
                    else
                    {
                        tcs.SetResult(authCode);
                    }
                }
                catch (HttpListenerException ex) when (ex.ErrorCode == 995)
                {
                    Debug.Log("HttpListener 취소됨 (Operation Canceled)");
                    tcs.SetException(new OperationCanceledException("Google 웹 로그인이 취소되었습니다."));
                }
                catch (Exception ex)
                {
                    Debug.LogError($"HttpListener 오류: {ex.Message}");
                    tcs.SetException(ex); // 다른 예외 발생 시 예외 설정
                }
            });
            
            try
            {
                Task<string> authorizationCodeTask = tcs.Task;
                Task timeoutTask = Task.Delay(TimeSpan.FromSeconds(60)); // 60초 타임아웃

                Task completedTask = await Task.WhenAny(authorizationCodeTask, timeoutTask);

                if (completedTask == timeoutTask)
                {
                    _listener.Stop(); 
                    throw new TimeoutException("Google 로그인 시간 초과 (60초)");
                }

                string authCode = await authorizationCodeTask; 
                return authCode;
            }
            catch (Exception ex)
            {
                throw; 
            }
        }

        private string ParseErrorFromQuery(string queryString)
        {
            var queryParams = ParseQueryString(queryString);
            return queryParams.TryGetValue("error", out string error) ? error : "Unknown error";
        }

        private void SendSuccessResponse(HttpListenerResponse response)
        {
            try
            {
                response.StatusCode = 200;
                response.ContentType = "text/html; charset=UTF-8";
                
                string html = @"
                <!DOCTYPE html>
                <html>
                <head>
                    <title>로그인 완료</title>
                    <meta charset='utf-8'>
                    <style>
                        body { 
                            font-family: Arial, sans-serif; 
                            text-align: center; 
                            padding: 50px; 
                            background: white;
                            color: #333;
                        }
                        .container { 
                            background: white; 
                            color: #333;
                            padding: 40px; 
                            border-radius: 10px; 
                            max-width: 400px; 
                            margin: 0 auto; 
                        }
                        .success { 
                            font-size: 3em;
                            margin-bottom: 20px;
                        }
                        .title { 
                            font-size: 2em;
                            color: #4CAF50;
                            margin-bottom: 20px;
                        }
                        .message {
                            font-size: 1.2em;
                            margin-bottom: 30px;
                        }
                        .instruction {
                            background: #f0f0f0;
                            padding: 20px;
                            border-radius: 5px;
                            color: #666;
                        }
                    </style>
                </head>
                <body>
                    <div class='container'>
                        <div class='success'>✅</div>
                        <div class='title'>로그인 완료!</div>
                        <div class='message'>Google 로그인이 성공했습니다.</div>
                        <div class='instruction'>
                            이제 이 탭을 닫고 앱으로 돌아가세요
                        </div>
                    </div>
                </body>
                </html>";
                
                byte[] buffer = Encoding.UTF8.GetBytes(html);
                response.ContentLength64 = buffer.Length;
                
                using (var output = response.OutputStream)
                {
                    output.Write(buffer, 0, buffer.Length);
                }
                
            }
            catch (Exception ex)
            {
                Debug.LogError($"응답 전송 오류: {ex.Message}");
            }
            finally
            {
                try
                {
                    response.Close();
                }
                catch { }
            }
        }

        private string ParseAuthorizationCode(string queryString)
        {
            var queryParams = ParseQueryString(queryString);
            return queryParams.TryGetValue("code", out string code) ? code : null;
        }

        private async Task ExchangeCodeForToken(string authCode)
        {
            if (string.IsNullOrEmpty(authCode))
            {
                throw new ArgumentException("인증 코드가 비어있습니다.");
            }

            var tokenData = CreateTokenRequestData(authCode);
            
            LogTokenRequestData(tokenData);
            
            string idToken = await RequestGoogleToken(tokenData);

            var credential = GoogleAuthProvider.GetCredential(idToken, null);
            await SignInWithCredential(credential);
        }

        private void LogTokenRequestData(Dictionary<string, string> tokenData)
        {
            Debug.Log($"Client ID: {tokenData["client_id"]?.Substring(0, 20)}...");
            Debug.Log($"Code: {tokenData["code"]?.Substring(0, 10)}...");
            Debug.Log($"Redirect URI: {tokenData["redirect_uri"]}");
            Debug.Log($"Code Verifier: {tokenData["code_verifier"]?.Substring(0, 10)}...");
        }

        private Dictionary<string, string> CreateTokenRequestData(string authCode)
        {
            return new Dictionary<string, string>
            {
                { "client_id", googleWebClientId },
                { "code", authCode },
                { "grant_type", "authorization_code" },
                { "redirect_uri", RedirectUri },
                { "code_verifier", _pkceCodeVerifier },
                { "client_secret", googleWebClientSecret }
            };
        }

        private async Task<string> RequestGoogleToken(Dictionary<string, string> tokenData)
        {
            string formData = string.Join("&", tokenData.Select(kvp =>
                $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value)}"));

            using var request = new UnityWebRequest("https://oauth2.googleapis.com/token", "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(formData));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/x-www-form-urlencoded");

            Debug.Log($"토큰 요청 전송: {formData.Substring(0, Math.Min(100, formData.Length))}...");

            await request.SendWebRequest();
            
            Debug.Log($"응답 내용: {request.downloadHandler.text}");

            if (request.result != UnityWebRequest.Result.Success)
            {
                LogTokenExchangeError(request);
                throw new Exception($"Google 토큰 교환 실패: {request.error}\n응답: {request.downloadHandler.text}");
            }

            return ParseIdTokenFromResponse(request.downloadHandler.text);
        }

        private string ParseIdTokenFromResponse(string responseText)
        {
            try
            {
                var tokenResponse = JsonConvert.DeserializeObject<Dictionary<string, object>>(responseText);

                if (tokenResponse?.ContainsKey("id_token") != true)
                {
                    LogError($"Google 토큰 응답에 'id_token'이 없습니다. 응답: {responseText}");
                    throw new Exception("유효하지 않은 Google 토큰 응답");
                }

                return tokenResponse["id_token"].ToString();
            }
            catch (JsonException ex)
            {
                LogError($"JSON 파싱 오류: {ex.Message}\n응답: {responseText}");
                throw;
            }
        }

        private void StopHttpListener()
        {
            if (_listener?.IsListening == true)
            {
                try
                {
                    _listener.Stop();
                    _listener.Close();
                }
                catch (Exception ex)
                {
                    LogError($"HttpListener 정리 오류: {ex.Message}");
                }
                finally
                {
                    _listener = null;
                }
            }
        }

        #endregion

        #region Common Authentication

        private async Task SignInWithCredential(Credential credential)
        {
            ValidateAuthInitialized();

            try
            {
                FirebaseUser signedInUser = await _auth.SignInWithCredentialAsync(credential);
                _currentUser = signedInUser;
            }
            catch (Exception e)
            {
                LogAuthError("Credential 로그인", e);
                throw;
            }
        }

        #endregion

        #region Utility Methods

        private void ValidateAuthInitialized()
        {
            if (_auth == null)
                throw new InvalidOperationException("Firebase Auth가 초기화되지 않았습니다.");
        }

        private void LogError(string message)
        {
            Debug.LogError($"[FirebaseAuthManager] {message}");
        }

        private void LogAuthError(string context, Exception ex)
        {
            if (ex is FirebaseException fe)
            {
                LogError($"{context} 실패: {fe.ErrorCode} - {fe.Message}");
            }
            else
            {
                LogError($"{context} 실패: {ex.Message}");
            }
        }

        private void LogTokenExchangeError(UnityWebRequest request)
        {
            string response = request.downloadHandler.text;
            Debug.LogError($"토큰 교환 실패 - 상태: {request.responseCode}, 응답: {response}");

            if (response.Contains("invalid_client"))
                LogError("클라이언트 설정 오류: Google Cloud Console에서 OAuth 2.0 클라이언트 설정을 확인하세요.");
            else if (response.Contains("redirect_uri_mismatch"))
                LogError($"리디렉션 URI 불일치: {RedirectUri}가 Google Cloud Console에 등록되어 있는지 확인하세요.");
            else if (response.Contains("invalid_grant"))
                LogError("유효하지 않은 권한: 인증 코드가 만료되었거나 code_verifier가 일치하지 않습니다.");
            else if (response.Contains("unsupported_grant_type"))
                LogError("지원되지 않는 grant_type입니다.");
        }

        private Dictionary<string, string> ParseQueryString(string queryString)
        {
            var result = new Dictionary<string, string>();

            if (string.IsNullOrEmpty(queryString)) return result;

            if (queryString.StartsWith("?"))
                queryString = queryString.Substring(1);

            foreach (string pair in queryString.Split('&'))
            {
                if (string.IsNullOrEmpty(pair)) continue;

                string[] parts = pair.Split(new char[] { '=' }, 2);
                string key = Uri.UnescapeDataString(parts[0].Replace('+', ' '));
                string value = parts.Length > 1 ? Uri.UnescapeDataString(parts[1].Replace('+', ' ')) : "";
                result[key] = value;
            }

            return result;
        }

        private string GenerateCodeVerifier()
        {
            return GenerateRandomBase64String(CodeVerifierByteLenght);
        }

        private string GenerateRandomBase64String(int byteLength)
        {
            byte[] randomBytes = new byte[byteLength];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomBytes);

            return Convert.ToBase64String(randomBytes)
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');
        }

        private string GenerateSha256Hash(string input)
        {
            using var sha256 = SHA256.Create();
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));

            return Convert.ToBase64String(bytes)
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');
        }

        #endregion
    }
}