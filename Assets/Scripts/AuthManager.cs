using UnityEngine;
using UnityEngine.UI;
using Firebase;
using Firebase.Auth;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using System.Text.RegularExpressions;
using Manager;

namespace Test
{

    public class AuthManager : MonoBehaviour
    {
        [Header("UI References")] public TMP_InputField emailInput;
        public TMP_InputField passwordInput;
        public Button registerButton;
        public Button loginButton;
        public Button logoutButton;
        public Button googleLoginButton;
        public Button forgotPasswordButton;
        public TMP_Text messageText;

        [Header("Firebase Configuration")] 
        public string firebaseWebApiKey;
        public string googleWebClientId;
        public string googleWebClientSecret;


        private FirebaseAuth _auth;
        private FirebaseUser _user;
        private bool _isFirebaseInitialized = false;
        private bool _isGoogleSignInInProgress = false;

        // Input Actions
        private InputAction _submitAction;
        private InputAction _navigateAction;

        void Awake()
        {
            SetAllButtonsInteractable(false);
            SetupInputActions();
            StartCoroutine(InitializeFirebase());
        }

        void Start()
        {
            SetupTabNavigation();
            emailInput?.Select();
        }

        void OnDestroy()
        {
            CleanupInputActions();
            
            if (_auth != null)
                _auth.StateChanged -= AuthStateChanged;

            RemoveAllButtonListeners();
        }

        private void SetupInputActions()
        {
            // Submit Action (Enter/Return)
            _submitAction = new InputAction(binding: "<Keyboard>/enter");
            _submitAction.AddBinding("<Keyboard>/numpadEnter");
            _submitAction.performed += OnSubmitPressed;
            _submitAction.Enable();

            // Navigate Action (Tab)
            _navigateAction = new InputAction(binding: "<Keyboard>/tab");
            _navigateAction.performed += OnNavigatePressed;
            _navigateAction.Enable();
        }

        private void CleanupInputActions()
        {
            if (_submitAction != null)
            {
                _submitAction.performed -= OnSubmitPressed;
                _submitAction?.Dispose();
                _submitAction?.Disable();
                _submitAction = null;
            }

            if (_navigateAction != null)
            {
                _navigateAction.performed -= OnNavigatePressed;
                _navigateAction?.Enable();
                _navigateAction?.Disable();
                _navigateAction = null;
            }
            
        }

        private void OnSubmitPressed(InputAction.CallbackContext context)
        {
            var currentSelected = EventSystem.current?.currentSelectedGameObject;

            if (currentSelected == emailInput?.gameObject)
            {
                passwordInput?.Select();
                passwordInput?.ActivateInputField();
            }
            else if (currentSelected == passwordInput?.gameObject)
            {
                LoginUser();
            }
            else if (currentSelected == loginButton?.gameObject)
            {
                LoginUser();
            }
            else if (currentSelected == registerButton?.gameObject)
            {
                RegisterUser();
            }
            else if (currentSelected == forgotPasswordButton?.gameObject)
            {
                ResetPassword();
            }
            else if (currentSelected == googleLoginButton?.gameObject)
            {
                SignInWithGoogle();
            }
        }

        private void OnNavigatePressed(InputAction.CallbackContext context)
        {
            var currentSelected = EventSystem.current?.currentSelectedGameObject;

            if (currentSelected == emailInput?.gameObject)
            {
                passwordInput?.Select();
                passwordInput?.ActivateInputField();
            }
            else if (currentSelected == passwordInput?.gameObject)
            {
                loginButton?.Select();
            }
            else if (currentSelected == loginButton?.gameObject)
            {
                registerButton?.Select();
            }
            else if (currentSelected == registerButton?.gameObject)
            {
                forgotPasswordButton?.Select();
            }
            else if (currentSelected == forgotPasswordButton?.gameObject)
            {
                googleLoginButton?.Select();
            }
            else if (currentSelected == googleLoginButton?.gameObject)
            {
                emailInput?.Select();
                emailInput?.ActivateInputField();
            }
            else
            {
                emailInput?.Select();
                emailInput?.ActivateInputField();
            }
        }

        #region Firebase Initialization

        private IEnumerator InitializeFirebase()
        {
            var dependencyTask = FirebaseApp.CheckAndFixDependenciesAsync();
            yield return new WaitUntil(() => dependencyTask.IsCompleted);

            if (dependencyTask.Result == DependencyStatus.Available)
            {
                InitializeFirebaseAuth();
            }
            else
            {
                ShowMessage($"Firebase 초기화 실패: {dependencyTask.Result}");
            }
        }

        private void InitializeFirebaseAuth()
        {
            try
            {
                _auth = FirebaseAuth.DefaultInstance;
                _auth.StateChanged += AuthStateChanged;
                _isFirebaseInitialized = true;

                SetupFirebaseAuthManager();

                if (Manager.FirestoreRoomLogManager.Instance != null)
                {
                    Manager.FirestoreRoomLogManager.Instance.OnFirebaseReady();
                }
                else
                {
                    Debug.LogWarning("⚠️ FirestoreRoomManager 인스턴스를 찾을 수 없습니다.");
                }

                AddButtonListenersAndActivate();
            }
            catch (Exception ex)
            {
                LogError("Firebase 초기화 실패", ex);
                ShowMessage("Firebase 초기화 오류가 발생했습니다.");
            }
        }

        private void SetupFirebaseAuthManager()
        {
            if (FirebaseAuthManager.Instance != null)
            {
                string apiKey = System.Environment.GetEnvironmentVariable("FIREBASE_API_KEY");
                string googleClientId = System.Environment.GetEnvironmentVariable("GOOGLE_WEB_CLIENT_ID");
                string googleClientSecret = System.Environment.GetEnvironmentVariable("GOOGLE_WEB_CLIENT_SECRET");

                if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(googleClientId) ||
                    string.IsNullOrEmpty(googleClientSecret))
                {
                    Debug.LogError("❌ Firebase API 키가 설정되지 않았습니다!");
                    return;
                }

                FirebaseAuthManager.Instance.firebaseWebApiKey = apiKey;
                FirebaseAuthManager.Instance.googleWebClientId = googleClientId;
                FirebaseAuthManager.Instance.googleWebClientSecret = googleClientSecret;


                Debug.Log("✅ Firebase API 키 설정 완료");
            }
            else
            {
                Debug.LogError("❌ FirebaseAuthManager 인스턴스를 찾을 수 없습니다.");
            }
        }

        #endregion

        #region Authentication Methods

        public async void RegisterUser()
        {
            if (!ValidateFirebaseAndInputs()) return;

            var (email, password) = GetEmailPassword();
            if (password.Length < 6)
            {
                ShowMessage("비밀번호는 최소 6자 이상이어야 합니다.");
                return;
            }

            ShowMessage("회원가입 중...");

            try
            {
                await _auth.CreateUserWithEmailAndPasswordAsync(email, password);
                ShowMessage("회원가입 성공!");
                LogAuthEvent(true, email, "registration");
            }
            catch (FirebaseException ex)
            {
                HandleAuthError(ex, email, "registration");
            }
        }

        public async void LoginUser()
        {
            if (!ValidateFirebaseAndInputs()) return;

            var (email, password) = GetEmailPassword();
            ShowMessage("로그인 중...");

            try
            {
                await _auth.SignInWithEmailAndPasswordAsync(email, password);
                ShowMessage("로그인 성공!");
                LogAuthEvent(true, email, "email_password");
                SceneManager.LoadScene("selectScene");
            }
            catch (FirebaseException ex)
            {
                HandleAuthError(ex, email, "email_password");
            }
        }

        public async void SignInWithGoogle()
        {
            if (!_isFirebaseInitialized || _isGoogleSignInInProgress)
            {
                ShowMessage("Google 로그인을 처리 중입니다...");
                return;
            }

            _isGoogleSignInInProgress = true;
            ShowMessage("Google 로그인 중...");

            try
            {
                if (FirebaseAuthManager.Instance == null)
                    throw new Exception("Google 로그인 시스템 오류");

                await FirebaseAuthManager.Instance.SignInWithGoogle();
                ShowMessage("Google 로그인 성공!");
                LogAuthEvent(true, _auth.CurrentUser?.Email, "google");
                SceneManager.LoadScene("selectScene");
            }
            catch (OperationCanceledException)
            {
                ShowMessage("Google 로그인이 취소되었습니다.");
            }
            catch (Exception ex)
            {
                LogError("Google 로그인 실패", ex);
                ShowMessage("Google 로그인에 실패했습니다.");
            }
            finally
            {
                _isGoogleSignInInProgress = false;
            }
        }

        public void LogoutUser()
        {
            if (!_isFirebaseInitialized)
            {
                ShowMessage("Firebase가 초기화되지 않았습니다.");
                return;
            }

            try
            {
                string userEmail = _auth.CurrentUser?.Email ?? "Unknown";
                _auth.SignOut();
                LogAuthEvent(true, userEmail, "logout");
                SceneManager.LoadScene("titleScene");
            }
            catch (Exception ex)
            {
                LogError("로그아웃 실패", ex);
                ShowMessage("로그아웃 중 오류가 발생했습니다.");
            }
        }

        public async void ResetPassword()
        {
            if (!_isFirebaseInitialized || _auth == null)
            {
                return;
            }

            string email = emailInput.text.Trim();
            if (string.IsNullOrEmpty(email))
            {
                ShowMessage("이메일 주소를 입력해주세요.");
                return;
            }

            if (!IsValidEmail(email))
            {
                ShowMessage("유효한 이메일 주소를 입력해주세요.");
                return;
            }
            ShowMessage("비밀번호 재설정 이메일 보내는 중...");
            try
            {
                await _auth.SendPasswordResetEmailAsync(email);
                ShowMessage("재설정 이메일 전송이 완료되었습니다.");
                LogPasswordResetEvent(true, email);
            }
            catch (FirebaseException ex)
            {
                HandlePasswordResetError(ex, email);
            }
            catch (Exception ex)
            {
                LogError("비밀번호 재설정 실패", ex);
                ShowMessage("비밀번호 재설정 중 오류가 발생했습니다.");
                LogPasswordResetEvent(false, email, ex);
            }
        }

        #endregion

        #region Helper Methods

        private bool ValidateFirebaseAndInputs()
        {
            if (!_isFirebaseInitialized || _auth == null)
            {
                ShowMessage("Firebase 초기화 중입니다. 잠시 후 시도해주세요.");
                return false;
            }

            var (email, password) = GetEmailPassword();
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ShowMessage("이메일과 비밀번호를 입력해주세요.");
                return false;
            }

            return true;
        }

        private (string email, string password) GetEmailPassword()
        {
            return (emailInput.text.Trim(), passwordInput.text);
        }

        private void ShowMessage(string message)
        {
            if (messageText != null)
                messageText.text = message;
        }

        private void HandleAuthError(FirebaseException ex, string email, string authType)
        {
            string errorMessage = GetErrorMessage(ex.ErrorCode);
            ShowMessage($"오류: {errorMessage}");
            LogAuthEvent(false, email, authType, ex);
        }

        private void LogAuthEvent(bool success, string email, string authType, Exception ex = null)
        {
            var additionalInfo = CreateAdditionalInfo();

            if (ex != null)
            {
                additionalInfo.Add("error_code", ex is FirebaseException fe ? fe.ErrorCode.ToString() : "General");
                additionalInfo.Add("error_message", ex.Message);
            }

            if (authType == "registration")
                Manager.LoginHistoryManager.Instance.LogRegistrationEvent(success, email, additionalInfo);
            else
                Manager.LoginHistoryManager.Instance.LogLoginEvent(success, email, authType, additionalInfo);

            if (ex != null)
                Manager.LoginHistoryManager.Instance.LogException(ex, $"{authType} 실패", additionalInfo);
        }

        private void LogError(string context, Exception ex)
        {
            Debug.LogError($"{context}: {ex.Message}");
        }

        private Dictionary<string, string> CreateAdditionalInfo()
        {
            return new Dictionary<string, string>
            {
                { "app_version", Application.version },
                { "unity_version", Application.unityVersion },
                { "device_type", SystemInfo.deviceType.ToString() },
                { "timestamp", DateTime.UtcNow.ToString("o") }
            };
        }

        private string GetErrorMessage(int errorCode)
        {
            return (AuthError)errorCode switch
            {
                AuthError.WrongPassword => "잘못된 비밀번호입니다.",
                AuthError.InvalidEmail => "유효하지 않은 이메일 주소입니다.",
                AuthError.UserNotFound => "해당 사용자를 찾을 수 없습니다.",
                AuthError.WeakPassword => "비밀번호가 너무 약합니다. (6자 이상)",
                AuthError.EmailAlreadyInUse => "이미 사용 중인 이메일 주소입니다.",
                AuthError.TooManyRequests => "너무 많은 요청이 발생했습니다. 잠시 후 다시 시도해주세요.",
                AuthError.UserDisabled => "비활성화된 계정입니다.",
                _ => "알 수 없는 오류가 발생했습니다."
            };
        }

        private bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;
            string pattern = @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$";
            return Regex.IsMatch(email, pattern);
        }

        private void HandlePasswordResetError(FirebaseException ex, string email)
        {
            string errorMessage = GetPasswordResetErrorMessage(ex.ErrorCode);
            ShowMessage($"오류: {errorMessage}");
            LogPasswordResetEvent(false, email, ex);
        }

        private void LogPasswordResetEvent(bool success, string email, Exception ex = null)
        {
            var additionalInfo = CreateAdditionalInfo();
            additionalInfo.Add("action", "password_reset");

            if (ex != null)
            {
                additionalInfo.Add("error_code", ex is FirebaseException fe ? fe.ErrorCode.ToString() : "General");
                additionalInfo.Add("error_message", ex.Message);
            }

            Manager.LoginHistoryManager.Instance.LogLoginEvent(success, email, "password_reset", additionalInfo);
            if (ex != null)
                Manager.LoginHistoryManager.Instance.LogException(ex, "비밀번호 재설정 실패", additionalInfo);
        }

        private string GetPasswordResetErrorMessage(int errorCode)
        {
            return (AuthError)errorCode switch
            {
                AuthError.InvalidEmail => "유효하지 않은 이메일 주소입니다.",
                AuthError.UserNotFound => "해당 이메일로 등록된 사용자를 찾을 수 없습니다.",
                AuthError.TooManyRequests => "너무 많은 요청이 발생했습니다. 잠시 후 다시 시도해주세요."
            };
        }

        #endregion

        #region UI Setup

        private void SetAllButtonsInteractable(bool interactable)
        {
            if (loginButton != null) loginButton.interactable = interactable;
            if (registerButton != null) registerButton.interactable = interactable;
            if (logoutButton != null) logoutButton.interactable = interactable;
            if (googleLoginButton != null) googleLoginButton.interactable = interactable;
            if (forgotPasswordButton != null) forgotPasswordButton.interactable = interactable;
        }

        private void AddButtonListenersAndActivate()
        {
            registerButton?.onClick.AddListener(RegisterUser);
            loginButton?.onClick.AddListener(LoginUser);
            logoutButton?.onClick.AddListener(LogoutUser);
            googleLoginButton?.onClick.AddListener(SignInWithGoogle);
            forgotPasswordButton?.onClick.AddListener(ResetPassword);
            SetAllButtonsInteractable(true);
        }

        private void RemoveAllButtonListeners()
        {
            registerButton?.onClick.RemoveListener(RegisterUser);
            loginButton?.onClick.RemoveListener(LoginUser);
            logoutButton?.onClick.RemoveListener(LogoutUser);
            googleLoginButton?.onClick.RemoveListener(SignInWithGoogle);
            forgotPasswordButton?.onClick.RemoveListener(ResetPassword);
        }

        private void SetupTabNavigation()
        {
            if (emailInput != null && passwordInput != null && loginButton != null)
            {
            }
        }

        #endregion

        #region Event Handlers

        private void AuthStateChanged(object sender, EventArgs eventArgs)
        {
            if (_auth.CurrentUser != _user)
            {
                _user = _auth.CurrentUser;
                _isGoogleSignInInProgress = false;
            }
        }

        #endregion
    }
}