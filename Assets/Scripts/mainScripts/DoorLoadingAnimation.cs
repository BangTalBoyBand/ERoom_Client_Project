using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class DoorLoadingAnimation : MonoBehaviour
{
    public Image doorImage;         // 문 이미지를 표시할 UI Image
    public Sprite[] doorSprites;    // 문 단계별 스프라이트 배열
    public float frameDelay = 0.2f; // 프레임 간 딜레이

    private void OnEnable()
    {
        StartCoroutine(DoorAnimCoroutine());
    }

    private IEnumerator DoorAnimCoroutine()
    {
        int idx = 0;
        while (true)
        {
            doorImage.sprite = doorSprites[idx];
            idx = (idx + 1) % doorSprites.Length;
            yield return new WaitForSeconds(frameDelay);
        }
    }
}