using System;
using DG.Tweening;
using UnityEngine;

public class HitStudent : MonoBehaviour
{
    [SerializeField] private SelectDirection direction;
    [Header("Hit Color")] 
    [SerializeField] private Color hitColor;
    [SerializeField] private float changeColorDuration = 0.2f;
    [SerializeField] private float holdColorDuration = 1f;
    [SerializeField] private ChooseStudentManager chooseStudentManager;
    private Renderer targetRender;
    private Color originalColor;
    public SelectDirection Direction => direction;
    private Tween colorTween;

    private void Awake()
    {
        targetRender = GetComponent<Renderer>();
        // originalColor = targetRender.material.color;
    }

    public void OnHit()
    {
        // ChangeColor();
        chooseStudentManager.IsHitStudentValid(this);
    }

    private void ChangeColor()
    {
        colorTween?.Kill();
        Sequence sequence = DOTween.Sequence();
        sequence
            .Append(targetRender.material.DOColor(hitColor, changeColorDuration))
            .AppendInterval(holdColorDuration)
            .Append(targetRender.material.DOColor(originalColor, changeColorDuration));
        colorTween = sequence;
    }

    private void OnDestroy()
    {
        colorTween?.Kill();
    }
}
