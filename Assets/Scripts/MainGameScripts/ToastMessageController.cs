using UnityEngine;
using UnityEngine.UI; // 또는 TMPro를 사용한다면 using TMPro;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class ToastMessageController : MonoBehaviour
{
    public static ToastMessageController Instance { get; private set; }

    [Header("UI Elements")]
    [Tooltip("메시지를 표시할 UI Text 컴포넌트")]
    public TextMeshProUGUI toastText; // TMPro 사용 시 public TextMeshProUGUI toastText;
    
    [Tooltip("페이드 효과를 위한 UI Panel의 CanvasGroup")]
    public CanvasGroup toastPanelCanvasGroup;

    [Header("Settings")]
    [Tooltip("메시지가 표시될 시간")]
    public float displayDuration = 2.5f;
    
    [Tooltip("메시지가 사라지는 데 걸리는 시간")]
    public float fadeDuration = 0.5f;

    // ✅ 메시지를 순서대로 저장할 큐
    private Queue<string> messageQueue = new Queue<string>();
    // ✅ 현재 메시지를 표시 중인지 확인하는 플래그
    private bool isDisplayingMessage = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        if (toastPanelCanvasGroup != null)
        {
            toastPanelCanvasGroup.alpha = 0;
        }
    }
    
    private void Update()
    {
        // ✅ 현재 표시 중인 메시지가 없고, 큐에 대기 중인 메시지가 있다면 다음 메시지를 표시
        if (!isDisplayingMessage && messageQueue.Count > 0)
        {
            string nextMessage = messageQueue.Dequeue();
            StartCoroutine(ShowMessageCoroutine(nextMessage));
        }
    }
    
    /// <summary>
    /// ✅ 이제 이 메서드는 메시지를 큐에 추가하는 역할만 합니다.
    /// </summary>
    public void ShowToast(string message)
    {
        messageQueue.Enqueue(message);
    }

    /// <summary>
    /// ✅ 하나의 메시지를 나타냈다가 사라지게 하는 전체 과정을 처리하는 코루틴
    /// </summary>
    private IEnumerator ShowMessageCoroutine(string message)
    {
        isDisplayingMessage = true;

        toastText.text = message;

        // --- Fade In ---
        float timer = 0f;
        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            toastPanelCanvasGroup.alpha = Mathf.Lerp(0f, 1f, timer / fadeDuration);
            yield return null;
        }
        toastPanelCanvasGroup.alpha = 1f;

        // --- Display Duration ---
        yield return new WaitForSeconds(displayDuration);

        // --- Fade Out ---
        timer = 0f;
        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            toastPanelCanvasGroup.alpha = Mathf.Lerp(1f, 0f, timer / fadeDuration);
            yield return null;
        }
        toastPanelCanvasGroup.alpha = 0f;

        isDisplayingMessage = false; // ✅ 메시지 표시가 끝났음을 알림
        
        // PlayerMovement.DisableToastLogging();
    }
}