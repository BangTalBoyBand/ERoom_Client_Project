using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class ToastManager : MonoBehaviour
{
    public static ToastManager Instance;

    [Header("Toast UI")]
    [SerializeField] private GameObject toastPanel;  // Panel GameObject
    [SerializeField] private Text       toastText;   // Panel 아래 Text

    [Header("Settings")]
    [SerializeField] private float displayDuration = 2f; // 표시 시간

    private Queue<string> messageQueue = new Queue<string>();
    private bool isShowing = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
        toastPanel.SetActive(false);
    }

    void OnEnable()
    {
        Application.logMessageReceived += HandleLog;
    }

    void OnDisable()
    {
        Application.logMessageReceived -= HandleLog;
    }

    void HandleLog(string logString, string stackTrace, LogType type)
    {
        // LogType.Log 만 토스트로 띄우고 싶다면 필터
        if (type == LogType.Log)
        {
            messageQueue.Enqueue(logString);
        }
    }

    void Update()
    {
        if (!isShowing && messageQueue.Count > 0)
        {
            var msg = messageQueue.Dequeue();
            StartCoroutine(ShowToastCoroutine(msg));
        }
    }

    IEnumerator ShowToastCoroutine(string message)
    {
        isShowing = true;
        toastText.text = message;
        toastPanel.SetActive(true);
        yield return new WaitForSeconds(displayDuration);
        toastPanel.SetActive(false);
        isShowing = false;
    }
}