using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class Loader : MonoBehaviour
{
    public CanvasGroup loadingCanvas;  // 로딩 화면 캔버스 (투명도 조절용)
    public Slider progressBar;         // 로딩 바
    public TextMeshProUGUI loadingText;           // 로딩 텍스트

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
        progressBar.value = progress;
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

    public void Show() {
        loadingCanvas.gameObject.SetActive(true);
        loadingCanvas.alpha = 1f;
    }

    public void SetProgress(float progress) {
        progressBar.value = progress;
        loadingText.text = $"Loading... {Mathf.RoundToInt(progress * 100)}%";
    }

    public void Hide() {
        loadingCanvas.alpha = 0f;
        loadingCanvas.gameObject.SetActive(false);
    }
}
