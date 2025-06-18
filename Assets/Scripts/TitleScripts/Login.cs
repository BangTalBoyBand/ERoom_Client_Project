// AuthManager.cs 파일로 통합되었음

// using UnityEngine;
// using UnityEngine.Networking;
// using System.Collections;
// using System.Text;
// using System.Collections.Generic;
// using TMPro;
// using UnityEngine.UI;
// using UnityEngine.EventSystems; // 이벤트 시스템 네임스페이스 추가
//
// namespace TitleScripts
// {
//     public class LoginClass : MonoBehaviour
//     {
//         private string _apiUrl = "https://your-api-endpoint.com/login"; // API 엔드포인트 URL을 설정하세요
//
//         public TMP_InputField usernameInput;
//         public TMP_InputField passwordInput;
//         public Button loginButton;
//         
//         public string username;
//         public string password;
//         
//         // Start 메서드 추가
//         void Start()
//         {
//             // 탭 네비게이션 설정
//             TabNavigationHelper usernameTabHelper = usernameInput.gameObject.AddComponent<TabNavigationHelper>();
//             usernameTabHelper.nextField = passwordInput;
//             
//             // 선택적으로 패스워드에서 로그인 버튼으로 이동하는 기능 추가
//             TabNavigationHelper passwordTabHelper = passwordInput.gameObject.AddComponent<TabNavigationHelper>();
//             passwordTabHelper.nextField = null; // 로그인 버튼은 TMP_InputField가 아니므로 null 설정
//             
//             // 비밀번호에서 엔터 키 누르면 로그인 버튼 클릭
//             passwordInput.onSubmit.AddListener((_) => {
//                 loginButton.onClick.Invoke();
//             });
//         }
//
//         public void Login()
//         {
//             username = usernameInput.text;
//             password = passwordInput.text; // password 값도 추가
//             StartCoroutine(LoginCoroutine());
//         }
//
//         // 기존 코드는 그대로 유지
//         private IEnumerator LoginCoroutine()
//         {
//             // 로그인 데이터 준비
//             var loginData = new Dictionary<string, string>
//             {
//                 { "username", username },
//                 { "password", password }
//             };
//
//             // JSON 형식으로 변환
//             string jsonData = JsonUtility.ToJson(new SerializableLoginData(loginData));
//             
//             // UnityWebRequest 설정
//             var request = new UnityWebRequest(_apiUrl, "POST");
//             byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonData);
//             request.uploadHandler = new UploadHandlerRaw(bodyRaw);
//             request.downloadHandler = new DownloadHandlerBuffer();
//             request.SetRequestHeader("Content-Type", "application/json");
//
//             // 요청 전송
//             yield return request.SendWebRequest();
//
//             // 응답 처리
//             if (request.result == UnityWebRequest.Result.Success)
//             {
//                 Debug.Log("로그인 성공!");
//                 string response = request.downloadHandler.text;
//                 // 여기서 응답 데이터 처리
//                 ProcessLoginResponse(response);
//             }
//             else
//             {
//                 Debug.LogError($"로그인 실패: {request.error}");
//             }
//
//             request.Dispose();
//         }
//
//         private void ProcessLoginResponse(string response)
//         {
//             // 서버 응답 처리 로직
//             // 예: 토큰 저장, 사용자 정보 저장 등
//             Debug.Log($"서버 응답: {response}");
//         }
//     }
//
//     [System.Serializable]
//     public class SerializableLoginData
//     {
//         public string username;
//         public string password;
//
//         public SerializableLoginData(Dictionary<string, string> data)
//         {
//             username = data["username"];
//             password = data["password"];
//         }
//     }
// }