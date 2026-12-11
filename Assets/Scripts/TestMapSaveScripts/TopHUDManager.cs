using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class TopHUDManager : MonoBehaviour
{
    public TextMeshProUGUI timeText;
    public TextMeshProUGUI goalText;
    public Button pauseButton;

    public float remainingTime = 4200f; // 70분
    private bool isPaused = false;

    public AudioSource warningSound;
    // public CameraShaker cameraShaker;
    public Image timePanelBackground; // 시간 배경 깜빡이게 할 경우
    private bool isCritical = false;
    private Coroutine blinkCoroutine;

    void Start()
    {
        pauseButton.onClick.AddListener(OnPauseClicked);
        UpdateGoalText("find the key and escape");
    }

    void Update()
    {
        if (isPaused) return;

        remainingTime -= Time.deltaTime;
        remainingTime = Mathf.Max(remainingTime, 0);
        UpdateTimeText();

        if (!isCritical && remainingTime <= 60f)
        {
            EnterCriticalTime();
        }
    }

    void UpdateTimeText()
    {
        int minutes = Mathf.FloorToInt(remainingTime / 60f);
        int seconds = Mathf.FloorToInt(remainingTime % 60f);
        timeText.text = $"left time: {minutes:00}:{seconds:00}";

        if (isCritical)
        {
            timeText.color = Color.Lerp(Color.white, Color.red, Mathf.PingPong(Time.time * 2, 1));
        }
        else
        {
            timeText.color = Color.white;
        }
    }

    public void UpdateGoalText(string goal)
    {
        goalText.text = $"goal: {goal}";
    }

    void OnPauseClicked()
    {
        isPaused = true;
        Time.timeScale = 0f;
        // PausePanel 활성화
        Debug.Log("paused");
    }

    public void Resume()
    {
        isPaused = false;
        Time.timeScale = 1f;
    }

    void EnterCriticalTime()
    {
        isCritical = true;
        if (warningSound != null) warningSound.Play();
        // if (cameraShaker != null) cameraShaker.Shake();
        if (blinkCoroutine == null && timePanelBackground != null)
            blinkCoroutine = StartCoroutine(BlinkTimeBackground());
    }

    IEnumerator BlinkTimeBackground()
    {
        while (remainingTime > 0 && isCritical)
        {
            if (timePanelBackground != null)
                timePanelBackground.color = new Color(1, 0, 0, Mathf.PingPong(Time.time * 3f, 0.5f) + 0.5f);
            yield return null;
        }
        if (timePanelBackground != null)
            timePanelBackground.color = Color.white;
    }
        public void GoToTestScene()
{
    LoaderManager.Instance.LoadSceneAsync("MainGameScene");
}
}
