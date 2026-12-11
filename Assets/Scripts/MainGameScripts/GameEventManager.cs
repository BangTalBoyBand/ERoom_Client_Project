using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI; 
using TMPro; // TextMeshPro를 사용하고 있으므로 이 using 문을 사용합니다.

public class GameEventManager : MonoBehaviour
{
    public static GameEventManager Instance;

    [Header("타이머 설정")]
    public float limitTime = 90f; // 제한 시간 (초 단위), 예시로 90초 설정
    public TextMeshProUGUI timerText; // TextMeshPro 컴포넌트를 연결

    private float currentTime;     // 현재 남은 시간
    private bool isTimerRunning = false; // 타이머 실행 여부

    public void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        StartTimer();
    }

    void Update()
    {
        if (isTimerRunning)
        {
            if (currentTime > 0)
            {
                currentTime -= Time.deltaTime;
                UpdateTimerUI();
            }
            else
            {
                currentTime = 0;
                isTimerRunning = false;
                UpdateTimerUI(); // 시간이 00:00으로 표시되도록 마지막으로 한번 더 호출
                HandleFailure();
            }
        }
    }

    //==============================================================//
    // 아래 함수가 '분:초' 형식으로 표시하도록 수정되었습니다.
    //==============================================================//
    private void UpdateTimerUI()
    {
        if (timerText != null)
        {
            // 남은 시간을 분과 초로 변환합니다.
            int minutes = Mathf.FloorToInt(currentTime / 60);
            int seconds = Mathf.FloorToInt(currentTime % 60);

            // "00:00" 형식(두 자리 수)으로 텍스트를 포맷팅합니다.
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
        }
    }

    public void StartTimer()
    {
        currentTime = limitTime;
        isTimerRunning = true;
        Debug.Log("타이머를 시작합니다.");
    }
    
    public void HandleFailure()
    {
        Debug.Log("시간 초과! 탈출에 실패했습니다.");
        // 예: SceneManager.LoadScene("GameOverScene");
    }

    public void HandleExit()
    {
        isTimerRunning = false;
        Debug.Log("탈출 성공!");
        SceneManager.LoadScene("MainScene");
    }
    
    public void ShowExitDoorKeyPad()
    {
        Debug.Log("[GameEventManager] 키패드 시작");
    }

    public void CloseExitDoorKeyPad()
    {
        Debug.Log("[GameEventManager] 키패드 종료");
    }

    public void ExitComplete()
    {
        isTimerRunning = false;
        Debug.Log("탈출 성공!");
        SceneManager.LoadScene("MainScene");
    }
}