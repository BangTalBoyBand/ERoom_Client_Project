using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Firebase.Auth;
using UnityEngine.Networking;
using System.Threading.Tasks;
using System.Text;
using Firebase.Extensions;

namespace TitleScripts
{
    public class SearchToken : MonoBehaviour
    {
        public void SerachToken()
        {
            FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;

            user.TokenAsync(false).ContinueWithOnMainThread(task =>
                {
                    if (task.IsCompletedSuccessfully)
                    {
                        string idToken = task.Result;
                        SendToBackend(idToken);
                    }
                });
            }

            private void SendToBackend(string idToken)
            {
                StartCoroutine(SendRequestCoroutine(idToken)); 
            }

            private IEnumerator SendRequestCoroutine(string idToken)
            {
                // 경로에 verify-token 추가했습니다. (혜원)
                var request = new UnityWebRequest("https://192.168.0.170:7999/verify-token", "GET");
                // SSL 인증서 우회 (개발용에서만 사용). 테스트용으로 임시로 추가했습니다.(혜원)
                request.certificateHandler = new BypassCertificate();

                request.SetRequestHeader("Authorization", "Bearer " + idToken);
                request.SetRequestHeader("Content-Type", "application/json");
                request.downloadHandler = new DownloadHandlerBuffer();
                
                yield return request.SendWebRequest(); 
                if (request.result == UnityWebRequest.Result.Success) {
                    Debug.Log("Response: " + request.downloadHandler.text);
                } else {
                    Debug.LogError("Request failed: " + request.error);
                }
                    
                request.Dispose();
            }
        }
    // ⚠️ SSL 인증서 검증을 무시하는 클래스 (배포용 빌드에는 사용ㄴㄴ) 48~55줄 코드 테스트용으로 임시로 추가했습니다.(혜원)
    public class BypassCertificate : CertificateHandler
    {
        protected override bool ValidateCertificate(byte[] certificateData)
        {
            // 인증서를 무조건 신뢰
            return true;
        }
    }
    }