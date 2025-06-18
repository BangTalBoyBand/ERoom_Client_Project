using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Firebase;
using Firebase.Messaging;
using Firebase.Extensions; // ContinueWithOnMainThread를 위해 필요
using TMPro; // TextMeshPro를 사용한다면 필요

public class FirebaseCloudMessagingManager : MonoBehaviour
{
    public TMPro.TMP_Text messageLogText; // UI에 메시지를 표시하기 위한 TextMeshPro Text

    void Start()
    {
        // Firebase 앱의 종속성 확인 및 초기화
        FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task => {
            var dependencyStatus = task.Result;
            if (dependencyStatus == DependencyStatus.Available)
            {
                // Firebase 앱이 성공적으로 초기화되었습니다.
                FirebaseApp app = FirebaseApp.DefaultInstance;
                Debug.Log("Firebase 초기화 성공.");

                // FCM 초기화 시작
                InitializeFirebaseMessaging();
            }
            else
            {
                Debug.LogError($"Firebase 종속성 해결 실패: {dependencyStatus}");
                if (messageLogText != null)
                {
                    messageLogText.text = $"Firebase 초기화 실패: {dependencyStatus}";
                }
            }
        });
    }

    void InitializeFirebaseMessaging()
    {
        // 토큰이 새로 생성되거나 업데이트될 때 호출됩니다.
        FirebaseMessaging.TokenReceived += OnTokenReceived;
        // 푸시 알림 메시지를 받을 때 호출됩니다.
        FirebaseMessaging.MessageReceived += OnMessageReceived;

        // 현재 등록 토큰 가져오기 (앱 시작 시 한번)
        FirebaseMessaging.GetTokenAsync().ContinueWithOnMainThread(task => {
            if (task.IsCanceled || task.IsFaulted)
            {
                Debug.LogError("FCM 토큰 가져오기 실패: " + task.Exception);
                return;
            }
            string token = task.Result;
            Debug.Log($"FCM Registration Token: {token}");
            if (messageLogText != null)
            {
                messageLogText.text += $"\nFCM Token: {token}";
            }
            // 이 토큰을 'eroom' 웹앱 백엔드 서버로 전송하여
            // 특정 사용자에게 푸시 알림을 보낼 때 사용할 수 있도록 저장합니다.
            // 예: SendTokenToServer(token);
        });

        Debug.Log("Firebase Messaging 초기화 완료.");
    }

    // 새 토큰이 생성되거나 업데이트될 때 호출되는 콜백
    public void OnTokenReceived(object sender, TokenReceivedEventArgs token)
    {
        Debug.Log($"FCM Registration Token (새로 수신됨): {token.Token}");
        if (messageLogText != null)
        {
            messageLogText.text += $"\nNew FCM Token: {token.Token}";
        }
        // 이 토큰을 'eroom' 웹앱 백엔드 서버로 전송하여 업데이트합니다.
        // 예: SendTokenToServer(token.Token);
    }

    // 메시지를 받을 때 호출되는 콜백 (앱이 포그라운드에 있을 때)
    public void OnMessageReceived(object sender, MessageReceivedEventArgs e)
    {
        Debug.Log($"Firebase 메시지 수신: From {e.Message.From}");

        string logMessage = "";

        // 알림 메시지 (Notification) 처리
        if (e.Message.Notification != null)
        {
            Debug.Log($"Notification Title: {e.Message.Notification.Title}");
            Debug.Log($"Notification Body: {e.Message.Notification.Body}");
            logMessage += $"\n알림: {e.Message.Notification.Title} - {e.Message.Notification.Body}";
        }

        // 데이터 메시지 (Data) 처리
        if (e.Message.Data != null)
        {
            Debug.Log("Data:");
            foreach (var item in e.Message.Data)
            {
                Debug.Log($"  {item.Key}: {item.Value}");
                logMessage += $"\nData: {item.Key} = {item.Value}";
            }
        }

        // 메시지 ID, From 등 기타 정보
        if (!string.IsNullOrEmpty(e.Message.MessageId))
        {
            Debug.Log($"Message ID: {e.Message.MessageId}");
        }
        // ... 다른 e.Message 속성들도 필요에 따라 처리

        if (messageLogText != null)
        {
            messageLogText.text += logMessage;
        }

        // TODO: 수신된 메시지에 따라 게임 내 동작을 구현합니다.
        // 예: 특정 UI 표시, 아이템 지급, 게임 상태 변경 등
    }

    void OnDestroy()
    {
        // 스크립트가 파괴될 때 이벤트 핸들러를 정리합니다.
        FirebaseMessaging.TokenReceived -= OnTokenReceived;
        FirebaseMessaging.MessageReceived -= OnMessageReceived;
    }

    // 이 메서드는 예시입니다. 실제 웹앱 백엔드와 연동하는 코드를 구현해야 합니다.
    // 예를 들어, UnityWebRequest를 사용하여 서버 API에 토큰을 전송합니다.
    /*
    void SendTokenToServer(string token)
    {
        // StartCoroutine(SendTokenCoroutine(token));
        Debug.Log($"서버로 토큰 전송 시도: {token}");
        // 실제 구현: UnityWebRequest를 사용하여 `eroom` 웹앱 백엔드로 HTTP POST 요청을 보냅니다.
        // 백엔드는 이 토큰을 사용자 DB에 저장하고, 나중에 이 토큰을 사용하여 특정 사용자에게 푸시 알림을 보냅니다.
    }
    */
}