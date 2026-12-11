using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LoadingScreen : MonoBehaviour
{
    [Header("UI Components")]
    public GameObject contentPanel;
    public Image backgroundImage;
    public Image progressBarFill;
    public TextMeshProUGUI loadingText;
    public TextMeshProUGUI progressText;
    public Image spinnerImage;
    
    [Header("Animation Settings")]
    public float spinSpeed = 360f;
    public float textBlinkSpeed = 1f;
    
    private Coroutine spinnerCoroutine;
    private Coroutine textBlinkCoroutine;
    private bool isShowing = false;
    
    private void Awake()
    {
        // 씬이 시작될 때 UI 내용만 숨깁니다.
        if (contentPanel != null)
        {
            contentPanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// 로딩창 표시
    /// </summary>
    public void ShowLoadingScreen(string message = "로딩 중...")
    {
        if (isShowing) return;
        
        isShowing = true;
        
        // 내용을 다시 보이게 하고 코루틴을 시작합니다.
        if (contentPanel != null)
        {
            contentPanel.SetActive(true);
            // ... 텍스트 업데이트 로직 ...
        }
        
        
        if (loadingText != null)
            loadingText.text = message;
        
        if (progressText != null)
            progressText.text = "0%";
        
        if (progressBarFill != null)
            progressBarFill.fillAmount = 0f;
        
        // 회전 애니메이션 시작
        if (spinnerImage != null)
            spinnerCoroutine = StartCoroutine(SpinnerAnimation());
        
        // 텍스트 깜빡임 애니메이션 시작
        if (loadingText != null)
            textBlinkCoroutine = StartCoroutine(TextBlinkAnimation());
        
        Debug.Log("[LoadingScreen] 🔄 로딩창 표시");
    }
    
    /// <summary>
    /// 로딩창 숨김
    /// </summary>
    public void HideLoadingScreen()
    {
        if (!isShowing) return;
        
        isShowing = false;
        
        // 애니메이션 중지
        if (spinnerCoroutine != null)
        {
            StopCoroutine(spinnerCoroutine);
            spinnerCoroutine = null;
        }
        
        if (textBlinkCoroutine != null)
        {
            StopCoroutine(textBlinkCoroutine);
            textBlinkCoroutine = null;
        }
        
        Debug.Log("[LoadingScreen] ✅ 로딩창 숨김");
    }
    
    /// <summary>
    /// 진행률 업데이트
    /// </summary>
    public void UpdateProgress(float progress, string message = null)
    {
        progress = Mathf.Clamp01(progress);
        
        if (progressBarFill != null)
            progressBarFill.fillAmount = progress;
        
        if (progressText != null)
            progressText.text = $"{(int)(progress * 100)}%";
        
        if (!string.IsNullOrEmpty(message) && loadingText != null)
            loadingText.text = message;
    }
    
    /// <summary>
    /// 스피너 회전 애니메이션
    /// </summary>
    private IEnumerator SpinnerAnimation()
    {
        while (true)
        {
            if (spinnerImage != null)
            {
                spinnerImage.transform.Rotate(0, 0, -spinSpeed * Time.deltaTime);
            }
            yield return null;
        }
    }
    
    /// <summary>
    /// 텍스트 깜빡임 애니메이션
    /// </summary>
    private IEnumerator TextBlinkAnimation()
    {
        float timer = 0f;
        
        while (true)
        {
            timer += Time.deltaTime * textBlinkSpeed;
            float alpha = Mathf.PingPong(timer, 1f);
            alpha = Mathf.Lerp(0.3f, 1f, alpha); // 완전히 투명하지 않게
            
            if (loadingText != null)
            {
                Color color = loadingText.color;
                color.a = alpha;
                loadingText.color = color;
            }
            
            yield return null;
        }
    }
    
    /// <summary>
    /// 정적 인스턴스 접근을 위한 싱글톤 패턴
    /// </summary>
    private static LoadingScreen _instance;
    public static LoadingScreen Instance
    {
        get
        {
            if (_instance == null)
                _instance = FindObjectOfType<LoadingScreen>();
            return _instance;
        }
    }
    
    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }
}
