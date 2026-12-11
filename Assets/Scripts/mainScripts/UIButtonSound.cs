using UnityEngine;
using UnityEngine.UI; // Button 컴포넌트를 사용하기 위해 추가

[RequireComponent(typeof(Button))] // 이 스크립트는 Button이 있는 곳에만 추가되도록 강제
public class UIButtonSound : MonoBehaviour
{
    public AudioClip clickSound; // Inspector에서 설정할 클릭 사운드
    private Button button;

    void Start()
    {
        button = GetComponent<Button>();
        // 버튼의 onClick 이벤트에 PlayClickSound 함수를 등록
        button.onClick.AddListener(PlayClickSound);
    }

    void PlayClickSound()
    {
        // SFXManager를 통해 소리 재생
        SFXManager.instance.PlaySFX(clickSound);
    }
}