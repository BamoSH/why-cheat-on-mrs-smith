using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// A grey score with a red copy that is written over it left to right.
// Used by the grading paper and the grading tutorial page.
public class ScoreReveal : MonoBehaviour
{
    [Serializable]
    private class ScoreVisual
    {
        public float targetScore;
        public Sprite greySprite;
        public Sprite redSprite;

        [Tooltip("Left edge of the inked strokes, as a fraction of the sprite width.")]
        [Range(0f, 1f)] public float inkLeft = 0.1f;

        [Tooltip("Right edge of the inked strokes, as a fraction of the sprite width.")]
        [Range(0f, 1f)] public float inkRight = 0.9f;
    }

    [Header("References")]
    [SerializeField] private Image greyImage;
    [SerializeField] private RectMask2D revealMask;
    [SerializeField] private Image redImage;

    [Header("Score Sprites")]
    [SerializeField] private ScoreVisual[] scoreVisuals;

    [Header("Red Reveal")]
    [Tooltip("Width of the soft edge, as a fraction of this score's width. The visible fade is about half of this.")]
    [SerializeField, Range(0f, 0.5f)] private float softness = 0.145f;

    [Header("Completion Pop")]
    [SerializeField] private float popStrength = 0.22f;
    [SerializeField] private float popDuration = 0.45f;

    private ScoreVisual shown;
    private Tween popTween;

    public bool HasScore => shown != null;
    public float TargetScore => shown != null ? shown.targetScore : 0f;
    public RectTransform Rect => (RectTransform)transform;

    // Shows the grey score for this target with no red. Returns false if there are no sprites for it.
    public bool Show(float targetScore)
    {
        shown = Find(targetScore);
        StopPop();

        bool valid = shown != null && greyImage != null && redImage != null && revealMask != null;
        if (greyImage != null) greyImage.enabled = valid;
        if (redImage != null) redImage.enabled = false;

        if (!valid)
        {
            shown = null;
            Debug.LogError($"[ScoreReveal] Missing sprites or references for score {targetScore:F0}.", this);
            return false;
        }

        greyImage.sprite = shown.greySprite;
        redImage.sprite = shown.redSprite;
        return true;
    }

    // Tilts the digits. The mask stays upright because RectMask2D clips to an axis-aligned box.
    public void SetTilt(float degrees)
    {
        Quaternion tilt = Quaternion.Euler(0f, 0f, degrees);
        if (greyImage != null) greyImage.rectTransform.localRotation = tilt;
        if (redImage != null) redImage.rectTransform.localRotation = tilt;
    }

    // Writes the red score left to right: 0 shows none of the ink, 1 shows all of it.
    public void SetReveal(float ratio)
    {
        if (shown == null)
            return;

        redImage.enabled = ratio > 0f;
        if (ratio <= 0f)
            return;

        float width = Rect.rect.width;
        int soft = Mathf.RoundToInt(width * softness);
        var softVector = new Vector2Int(soft, 0);
        if (revealMask.softness != softVector)
            revealMask.softness = softVector;

        float rightInset;
        if (ratio >= 1f)
        {
            rightInset = -soft;
        }
        else
        {
            float fade = soft * 0.5f;
            float edge = Mathf.Lerp(shown.inkLeft * width, shown.inkRight * width + fade, ratio);
            rightInset = width - edge;
        }

        // Negative left padding pushes the left soft edge off the ink.
        var padding = new Vector4(-soft, 0f, rightInset, 0f);
        if (revealMask.padding != padding)
            revealMask.padding = padding;
    }

    public void Pop()
    {
        StopPop();
        popTween = transform
            .DOPunchScale(Vector3.one * popStrength, popDuration, 2, 0.5f)
            .SetUpdate(true);
    }

    public void StopPop()
    {
        popTween?.Kill();
        popTween = null;
        transform.localScale = Vector3.one;
    }

    private void OnDisable()
    {
        StopPop();
    }

    private ScoreVisual Find(float targetScore)
    {
        if (scoreVisuals == null)
            return null;

        foreach (ScoreVisual visual in scoreVisuals)
        {
            if (visual != null && Mathf.Approximately(visual.targetScore, targetScore))
                return visual;
        }

        return null;
    }
}
