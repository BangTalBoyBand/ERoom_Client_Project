using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class Loader : MonoBehaviour
{
    public CanvasGroup loadingCanvas;  // 로딩 화면 캔버스 (투명도 조절용)
    public Image panelBackground; // Panel 오브젝트의 Image
    public TextMeshProUGUI loadingText;           // 로딩 텍스트
    public TextMeshProUGUI randomTipText; // 랜덤 메시지 표시

    public Sprite loadingBackgroundSprite; // loadingImage1.png 연결

    private string[] tips = {
        "채영의 나이는 25입니다",
        "코딩몬스터는 혜주입니다",
        "오브젝트 준비중",
        "방을 생성하는중",
        "필요한 물품 가져오는중"
    };

    private void Start()
    {
        loadingCanvas.alpha = 0;
        loadingCanvas.gameObject.SetActive(false);
    }

    public async void LoadSceneWithLoading(string sceneName)
    {
        loadingCanvas.gameObject.SetActive(true);
        await FadeIn();

        var operation = SceneManager.LoadSceneAsync(sceneName);
        operation.allowSceneActivation = false;

        while (operation.progress < 0.9f)
        {
            UpdateLoadingUI(operation.progress);
            await Task.Yield();
        }

        // 거의 다 로드됨 (0.9 이상)
        UpdateLoadingUI(1f);
        await Task.Delay(500); // 살짝 딜레이 (100% 로딩 감각)
        
        await FadeOut();

        operation.allowSceneActivation = true;
    }

    private void UpdateLoadingUI(float progress)
    {
        loadingText.text = $"Loading... {Mathf.RoundToInt(progress * 100)}%";
    }

    private async Task FadeIn()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 2f;
            loadingCanvas.alpha = t;
            await Task.Yield();
        }
        loadingCanvas.alpha = 1f;
    }

    private async Task FadeOut()
    {
        float t = 1f;
        while (t > 0f)
        {
            t -= Time.deltaTime * 2f;
            loadingCanvas.alpha = t;
            await Task.Yield();
        }
        loadingCanvas.alpha = 0f;
        loadingCanvas.gameObject.SetActive(false);
    }

    public void ShowLoading()
    {
        // 배경 이미지 적용
        if (panelBackground != null && loadingBackgroundSprite != null)
            panelBackground.sprite = loadingBackgroundSprite;

        // 랜덤 메시지 적용
        if (randomTipText != null && tips.Length > 0)
            randomTipText.text = tips[Random.Range(0, tips.Length)];

        loadingCanvas.gameObject.SetActive(true);
        loadingCanvas.alpha = 1f;

        // "Loading . . ." 애니메이션 시작
        StartCoroutine(LoadingDotAnimation());
    }

    public void HideLoading()
    {
        StopAllCoroutines();
        loadingCanvas.alpha = 0f;
        loadingCanvas.gameObject.SetActive(false);
    }

    private IEnumerator LoadingDotAnimation()
    {
        int dotCount = 1;
        while (true)
        {
            loadingText.text = "Loading" + new string(' ', 1) + new string('.', dotCount);
            dotCount = dotCount % 3 + 1;
            yield return new WaitForSeconds(0.5f);
        }
    }

    public void Show()
    {
        ShowLoading();
    }

    public void Hide()
    {
        HideLoading();
    }

    void Awake() {
        if (FindObjectsOfType<Loader>().Length > 1) {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);
    }
}
