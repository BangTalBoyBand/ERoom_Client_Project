using UnityEngine;
using UnityEngine.SceneManagement; // 씬 관리를 위해 추가

// 씬 이름과 BGM 클립을 묶어서 관리하기 위한 클래스
[System.Serializable]
public class SceneBGM
{
    public string sceneName;
    public AudioClip bgmClip;
}

public class BgmManager : MonoBehaviour
{
    public static BgmManager instance;

    public SceneBGM[] sceneBgms; // 여러 씬의 BGM 정보를 담을 배열
    private AudioSource audioSource;
    private string currentSceneName; // 현재 재생 중인 BGM의 씬 이름

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            audioSource = GetComponent<AudioSource>(); // AudioSource 컴포넌트를 미리 가져옴
            // 씬이 로드될 때마다 OnSceneLoaded 함수가 호출되도록 이벤트에 등록
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // 씬이 로드되었을 때 호출되는 함수
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // 새로 로드된 씬의 이름
        string newSceneName = scene.name;

        // 이전에 재생하던 씬과 다른 씬이라면 BGM을 교체
        if (newSceneName != currentSceneName)
        {
            AudioClip bgmToPlay = FindBGMForScene(newSceneName);

            if (bgmToPlay != null)
            {
                // 현재 재생 중인 BGM과 다를 경우에만 새로 재생
                if (audioSource.clip != bgmToPlay)
                {
                    audioSource.clip = bgmToPlay;
                    audioSource.Play();
                    currentSceneName = newSceneName; // 현재 씬 이름 업데이트
                }
            }
            else
            {
                // 해당 씬에 맞는 BGM이 없으면 음악을 멈춤
                audioSource.Stop();
                audioSource.clip = null;
                currentSceneName = ""; // 현재 씬 이름 초기화
            }
        }
    }

    // 씬 이름에 맞는 AudioClip을 찾아 반환하는 함수
    AudioClip FindBGMForScene(string sceneName)
    {
        foreach (var sceneBgm in sceneBgms)
        {
            if (sceneBgm.sceneName == sceneName)
            {
                return sceneBgm.bgmClip;
            }
        }
        return null; // 맞는 BGM이 없으면 null 반환
    }

    // 스크립트가 파괴될 때 이벤트 리스너를 제거 (메모리 누수 방지)
    void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }
}