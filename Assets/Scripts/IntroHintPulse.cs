using DG.Tweening;
using UnityEngine;

public class IntroHintPulse : MonoBehaviour
{
    [SerializeField] private float scaleMultiplier = 1.08f;
    [SerializeField] private float duration = 0.6f;

    private Vector3 originalScale;
    private Tween pulseTween;

    private void Awake()
    {
        originalScale = transform.localScale;
    }

    private void OnEnable()
    {
        transform.localScale = originalScale;

        pulseTween = transform
            .DOScale(originalScale * scaleMultiplier, duration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true);
    }

    private void OnDisable()
    {
        pulseTween?.Kill();
        transform.localScale = originalScale;
    }
}