using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class Loader : MonoBehaviour
{
    // public CanvasGroup loadingCanvas;  // 로딩 화면 캔버스 (투명도 조절용)
    public Image panelBackground; // Panel 오브젝트의 Image
    public TextMeshProUGUI loadingText;           // 로딩 텍스트
    public TextMeshProUGUI randomTipText; // 랜덤 메시지 표시

    public Sprite loadingBackgroundSprite; // loadingImage1.png 연결

    private string[] tips = {
        "방탈소년단이 서버를 깨우는 중입니다...",
        "방탈소년단이 커피를 타오고 있어요, 잠시만요!",
        "잠시만 기다려주세요. 서버가 화장을 고치는 중이에요.",
        "오브젝트를 정렬 중... 어질러진 건 싫거든요!",
        "장비를 점검하는 중입니다. 안전이 우선이에요.",
        "최적의 방을 찾는 중... 명당자리 어디지?",
        "마법진 그리는 중...",
        "좋은 건 천천히 옵니다... 잠시만요!",
        "서버가 한 바퀴 돌고 오는 중이에요.",
        "당신의 멋진 입장을 준비하고 있어요!",
        "방탈소년단이 로딩 속도를 코딩 중입니다...",
        "방탈소년단이 지금 몬스터랑 싸우고 있어요... 이기면 열어드릴게요!",
        "잠깐! 오브젝트가 탈출했어요. 다시 잡고 있어요.",
        "프로젝트 팀원들이 힘을 모으고 있어요!",
        "마지막 체크리스트 점검 중입니다.",
        "뒤에서 누가 응원하고 있어요. 곧 준비돼요!",
        "어... 서버가 자고 있었네요. 깨우는 중!"
    };

    private Coroutine tipCoroutine; // 랜덤 팁 교체 코루틴 저장용

    // private void Start()
    // {
    //     loadingCanvas.alpha = 0;
    //     loadingCanvas.gameObject.SetActive(false);
    // }

    // public async void LoadSceneWithLoading(string sceneName)
    // {
    //     await FadeIn();
    //
    //     var operation = SceneManager.LoadSceneAsync(sceneName);
    //     operation.allowSceneActivation = false;
    //
    //     while (operation.progress < 0.9f)
    //     {
    //         UpdateLoadingUI(operation.progress);
    //         await Task.Yield();
    //     }
    //
    //     // 거의 다 로드됨 (0.9 이상)
    //     UpdateLoadingUI(1f);
    //     await Task.Delay(500); // 살짝 딜레이 (100% 로딩 감각)
    //     
    //     await FadeOut();
    //
    //     operation.allowSceneActivation = true;
    // }

    public void UpdateLoadingUI(float progress)
    {
        loadingText.text = $"Loading... {Mathf.RoundToInt(progress * 100)}%";
    }

    private async Task FadeIn()
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 2f;
            // loadingCanvas.alpha = t;
            await Task.Yield();
        }
        // loadingCanvas.alpha = 1f;
    }

    private async Task FadeOut()
    {
        float t = 1f;
        while (t > 0f)
        {
            t -= Time.deltaTime * 2f;
            // loadingCanvas.alpha = t;
            await Task.Yield();
        }
        // loadingCanvas.alpha = 0f;
        // loadingCanvas.gameObject.SetActive(false);
    }

    public void ShowLoading()
    {
        // 배경 이미지 적용
        if (panelBackground != null && loadingBackgroundSprite != null)
            panelBackground.sprite = loadingBackgroundSprite;

        // 첫 메시지 적용
        if (randomTipText != null && tips.Length > 0)
            randomTipText.text = tips[Random.Range(0, tips.Length)];

        // loadingCanvas.gameObject.SetActive(true);
        // loadingCanvas.alpha = 1f;

        // "Loading . . ." 애니메이션 시작
        StartCoroutine(LoadingDotAnimation());

        // 랜덤 팁 교체 시작 (중복 방지)
        if (tipCoroutine != null)
        {
            StopCoroutine(tipCoroutine);
        }
        tipCoroutine = StartCoroutine(RandomizeTips());
    }

    public void HideLoading()
    {
        if (tipCoroutine != null)
        {
            StopCoroutine(tipCoroutine);
            tipCoroutine = null;
        }
        StopAllCoroutines(); // (LoadingDotAnimation 등도 멈추려면 유지)
        // loadingCanvas.alpha = 0f;
        // loadingCanvas.gameObject.SetActive(false);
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

    private IEnumerator RandomizeTips()
    {
        while (true)
        {
            yield return new WaitForSeconds(5f);  // 5초마다
            if (randomTipText != null && tips.Length > 0)
            {
                string newTip = tips[Random.Range(0, tips.Length)];
                randomTipText.text = newTip;
            }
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
// //테스트용 딜레이
//     private IEnumerator LoadSceneRoutine(string sceneName)
//     {
//         // 테스트용 딜레이
//         yield return new WaitForSeconds(5f);

//         AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
//         while (!operation.isDone)
//         {
//             yield return null;
//         }
//     }
}

