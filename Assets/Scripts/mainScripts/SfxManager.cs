using UnityEngine;

public class SFXManager : MonoBehaviour
{
    public static SFXManager instance;

    private AudioSource sfxSource;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            sfxSource = GetComponent<AudioSource>();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // 하나의 오디오 클립을 받아서 재생하는 함수
    public void PlaySFX(AudioClip clip)
    {
        if (clip != null)
        {
            // PlayOneShot은 기존에 재생 중이던 소리를 멈추지 않고 겹쳐서 재생합니다.
            // 버튼을 여러 번 눌러도 소리가 잘 들립니다.
            sfxSource.PlayOneShot(clip);
        }
    }
}