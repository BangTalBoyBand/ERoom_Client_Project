using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections;

public class StarRatingAnimator : MonoBehaviour
{
    public GameObject[] starFilledObjects; // Star_Filled 오브젝트들만 연결
    public float delayBetweenStars = 0.4f;

    public void PlayStarAnimation(int starCount)
    {
        StartCoroutine(PlayStars(starCount));
    }

    private IEnumerator PlayStars(int count)
    {
        for (int i = 0; i < starFilledObjects.Length; i++)
        {
            starFilledObjects[i].SetActive(false); // 초기화
        }

        yield return new WaitForSeconds(0.5f); // 약간 딜레이 후 시작

        for (int i = 0; i < count; i++)
        {
            GameObject star = starFilledObjects[i];
            star.SetActive(true);
            star.transform.localScale = Vector3.zero;

            // 땅! 효과 (Scale)
            star.transform.DOScale(1.2f, 0.3f).SetEase(Ease.OutBack);

            yield return new WaitForSeconds(delayBetweenStars);
        }
    }
}
