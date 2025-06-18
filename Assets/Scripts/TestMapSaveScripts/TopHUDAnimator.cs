using UnityEngine;
using DG.Tweening;

public class TopHUDAnimator : MonoBehaviour
{
    public float slideDuration = 0.5f;

    private RectTransform rect;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
    }

    private void Start()
    {
        Vector2 startPos = rect.anchoredPosition;
        rect.anchoredPosition = new Vector2(startPos.x, startPos.y + 200); // 위로 숨김
        rect.DOAnchorPos(startPos, slideDuration).SetEase(Ease.OutBack);
    }
}
