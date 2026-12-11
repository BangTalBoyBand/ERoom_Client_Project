using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(AudioSource))]
public class PlayerFootsteps : MonoBehaviour
{
    [Header("사운드 설정")]
    public AudioClip[] footstepSounds;
    public float timeBetweenSteps = 0.5f;

    private AudioSource audioSource;
    private float stepTimer;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    void Update()
    {
        // 플레이어가 이동 중인지 확인
        if (IsMoving())
        {
            stepTimer -= Time.deltaTime;

            if (stepTimer <= 0f)
            {
                PlayFootstepSound();
                stepTimer = timeBetweenSteps;
            }
        }
    }

    // WASD 키가 눌리고 있는지 확인하는 함수
    private bool IsMoving()
    {
        if (Keyboard.current.wKey.isPressed ||
            Keyboard.current.sKey.isPressed ||
            Keyboard.current.aKey.isPressed ||
            Keyboard.current.dKey.isPressed)
        {
            return true;
        }
        return false;
    }

    // 발소리를 재생하는 함수
    private void PlayFootstepSound()
    {
        if (footstepSounds.Length == 0) return;

        int index = Random.Range(0, footstepSounds.Length);
        AudioClip clipToPlay = footstepSounds[index];
        
        audioSource.PlayOneShot(clipToPlay);
    }
}