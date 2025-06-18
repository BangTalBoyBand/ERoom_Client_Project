using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class ResultPanelController : MonoBehaviour
{
    public GameObject resultPanel;

    public TMPro.TextMeshProUGUI resultText;
    public TMPro.TextMeshProUGUI timeText;
    public TMPro.TextMeshProUGUI scenarioTitleText;
    public TMPro.TextMeshProUGUI scenarioContentText;

    private void Start()
    {
        resultPanel.SetActive(false);
    }

    public void ShowResult(bool isSuccess, float timeRemaining, string scenario)
    {
        resultPanel.SetActive(true);

        // 결과 텍스트 설정
        if (isSuccess)
        {
            resultText.text = "탈출 성공!";
            resultText.color = Color.green;
        }
        else
        {
            resultText.text = "탈출 실패!";
            resultText.color = Color.red;
        }

        // 시간 표시
        int minutes = Mathf.FloorToInt(timeRemaining / 60f);
        int seconds = Mathf.FloorToInt(timeRemaining % 60f);
        timeText.text = $"⏱ 남은 시간: {minutes:00}:{seconds:00}";

        // 시나리오 표시
        scenarioTitleText.text = "📜 이번 방의 시나리오";
        scenarioContentText.text = scenario;
    }

    public void OnRetry()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void OnExit()
    {
        SceneManager.LoadScene("MainScene");
    }
}
