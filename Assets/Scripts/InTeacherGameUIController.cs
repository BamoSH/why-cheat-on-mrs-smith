using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class InTeacherGameUIController : MonoBehaviour
{
    private const int ChalkSpriteCount = 6;

    [Header("Game References")]
    [SerializeField] private TeacherController teacher;
    [SerializeField] private StartGameManager startGameManager;
    [SerializeField] private StudentGameManager roundManager;

    [Header("Visibility")]

    [SerializeField] private GameObject teacherInGameRoot;

    // display chalk ui image
    [SerializeField] private Image chalkCountImage;

    // chalk number UI sprite assets
    [SerializeField] private Sprite[] chalkCountSprites = new Sprite[ChalkSpriteCount];

    [Header("Rejected Throw Reminder")]
    [SerializeField, Min(1f)] private float reminderScaleMultiplier = 1.15f;
    [SerializeField, Min(0.01f)] private float reminderGrowDuration = 0.12f;
    [SerializeField, Min(0.01f)] private float reminderShakeDuration = 0.36f;
    [SerializeField, Min(0.01f)] private float reminderRestoreDuration = 0.18f;
    [SerializeField, Min(0f)] private float reminderShakeStrength = 7f;
    [SerializeField, Min(1)] private int reminderShakeVibrato = 8;

    [Header("Rejected Throw Hint (Screen Centre)")]
    [SerializeField] private CanvasGroup chalkHintGroup;
    [SerializeField] private Image chalkHintImage;
    [Tooltip("Mrs.Smith_ChalkHint_0 - shown when the chalk slot is empty.")]
    [SerializeField] private Sprite noChalkHintSprite;
    [Tooltip("Mrs.Smith_ChalkHint_1 - shown when the chalk was already thrown this stand-up.")]
    [SerializeField] private Sprite alreadyThrownHintSprite;
    [Tooltip("A visible hit result has priority over the hint.")]
    [SerializeField] private TeacherHitFeedbackUI hitFeedback;
    [SerializeField, Min(0.01f)] private float hintPopStartScale = 0.6f;
    [SerializeField, Min(0f)] private float hintPopDuration = 0.12f;
    [SerializeField, Min(0f)] private float hintHoldDuration = 0.8f;
    [SerializeField, Min(0f)] private float hintFadeDuration = 0.3f;

    private bool hasLoggedMissingSprite;
    private bool hasLoggedHintConfigError;
    private RectTransform chalkRect;
    private Vector3 originalChalkScale;
    private Quaternion originalChalkRotation;
    private Sequence chalkReminderTween;
    private Transform chalkHintTransform;
    private Vector3 originalHintScale = Vector3.one;
    private Sequence chalkHintTween;

    private void Awake()
    {
        if (chalkHintGroup != null)
        {
            chalkHintTransform = chalkHintGroup.transform;
            originalHintScale = chalkHintTransform.localScale;
        }

        if (chalkCountImage == null)
            return;

        chalkRect = chalkCountImage.rectTransform;
        originalChalkScale = chalkRect.localScale;
        originalChalkRotation = chalkRect.localRotation;
    }

    private void OnEnable()
    {
        startGameManager.OnGameStarted += RefreshInGameVisibility;

        roundManager.OnRoundOver += OnRoundOver;

        if (teacher == null)
        {
            Debug.LogError("[InGameUI] TeacherController is not assigned.", this);
        }
        else
        {
            teacher.OnChalkCountChanged += RefreshChalkCount;
            teacher.OnChalkThrow += RefreshChalkOpacity;
            teacher.OnChalkThrowRejected += PlayChalkReminder;
            teacher.OnPostureChanged += OnPostureChanged;

            RefreshChalkCount(teacher.ChalkCount);
            RefreshChalkOpacity();
        }

        if (hitFeedback != null)
            hitFeedback.OnFeedbackShown += StopChalkHint;

        StopChalkHint();
        RefreshInGameVisibility();
    }

    private void OnDisable()
    {
        StopChalkReminder();

        if (teacher != null)
        {
            teacher.OnChalkCountChanged -= RefreshChalkCount;
            teacher.OnChalkThrow -= RefreshChalkOpacity;
            teacher.OnChalkThrowRejected -= PlayChalkReminder;
            teacher.OnPostureChanged -= OnPostureChanged;
        }

        if (startGameManager != null)
            startGameManager.OnGameStarted -= RefreshInGameVisibility;

        if (roundManager != null)
            roundManager.OnRoundOver -= OnRoundOver;

        if (hitFeedback != null)
            hitFeedback.OnFeedbackShown -= StopChalkHint;
    }

    private void RefreshInGameVisibility()
    {
        if (teacherInGameRoot == null)
            return;

        bool gameHasStarted = startGameManager == null || startGameManager.Gamestart;
        bool roundIsRunning = roundManager == null || !roundManager.IsOver;
        if (!gameHasStarted || !roundIsRunning)
            StopChalkReminder();

        teacherInGameRoot.SetActive(gameHasStarted && roundIsRunning);
    }

    private void OnRoundOver(RoundResult result, ExamScore score)
    {
        StopChalkReminder();
        RefreshInGameVisibility();
    }

    private void OnPostureChanged(bool standing)
    {
        if (!standing)
            StopChalkReminder();

        RefreshChalkOpacity();
    }

    private bool CanShowChalkReminder()
    {
        return isActiveAndEnabled &&
            chalkRect != null &&
            chalkCountImage != null && chalkCountImage.isActiveAndEnabled &&
            chalkCountImage.sprite != null &&
            teacherInGameRoot != null && teacherInGameRoot.activeInHierarchy &&
            (startGameManager == null || startGameManager.Gamestart) &&
            (roundManager == null || !roundManager.IsOver);
    }

    private void PlayChalkReminder()
    {
        if (!CanShowChalkReminder() ||
            (chalkReminderTween != null && chalkReminderTween.IsActive()))
            return;

        RestoreChalkTransform();
        chalkReminderTween = DOTween.Sequence()
            .Append(chalkRect.DOScale(originalChalkScale * reminderScaleMultiplier,
                reminderGrowDuration).SetEase(Ease.OutQuad))
            .Append(DOVirtual.Float(0f, 1f, reminderShakeDuration, progress =>
            {
                // Alternate left/right around the UI's local Z axis only.
                float angle = Mathf.Sin(progress * Mathf.PI * reminderShakeVibrato)
                    * reminderShakeStrength * (1f - progress);
                chalkRect.localRotation = originalChalkRotation *
                    Quaternion.AngleAxis(angle, Vector3.forward);
            }).SetEase(Ease.Linear))
            .Append(chalkRect.DOScale(originalChalkScale,
                reminderRestoreDuration).SetEase(Ease.InOutSine))
            .SetUpdate(true)
            .SetAutoKill(true)
            .SetLink(chalkRect.gameObject, LinkBehaviour.KillOnDisable)
            .OnUpdate(() =>
            {
                // The image can be hidden independently of this controller.
                if (!CanShowChalkReminder())
                    StopChalkReminder();
            })
            .OnKill(() =>
            {
                chalkReminderTween = null;
                RestoreChalkTransform();
            });

        // The centre hint always starts together with the chalk slot reminder.
        PlayChalkHint();
    }

    private void StopChalkReminder()
    {
        chalkReminderTween?.Kill();
        chalkReminderTween = null;
        RestoreChalkTransform();
        StopChalkHint();
    }

    private void PlayChalkHint()
    {
        // A visible correct / wrong result has priority over the hint.
        if (hitFeedback != null && hitFeedback.IsShowing)
            return;

        if (teacher == null)
            return;

        // Empty slot wins when both apply (e.g. right after throwing the last chalk).
        Sprite hintSprite = teacher.ChalkCount <= 0 ? noChalkHintSprite : alreadyThrownHintSprite;
        if (!CanShowChalkHint(hintSprite))
            return;

        KillChalkHintTween();

        chalkHintImage.sprite = hintSprite;
        chalkHintImage.preserveAspect = true;
        Color color = chalkHintImage.color;
        color.a = 1f;
        chalkHintImage.color = color;

        chalkHintGroup.alpha = 1f;
        chalkHintTransform.localScale = originalHintScale * hintPopStartScale;
        chalkHintGroup.gameObject.SetActive(true);

        chalkHintTween = DOTween.Sequence()
            .Append(chalkHintTransform.DOScale(originalHintScale, hintPopDuration).SetEase(Ease.OutBack))
            .AppendInterval(hintHoldDuration)
            .Append(chalkHintGroup.DOFade(0f, hintFadeDuration))
            .SetUpdate(true)
            .OnComplete(() =>
            {
                chalkHintTween = null;
                HideChalkHint();
            });
    }

    private bool CanShowChalkHint(Sprite hintSprite)
    {
        if (chalkHintGroup != null && chalkHintTransform != null &&
            chalkHintImage != null && hintSprite != null)
            return true;

        if (!hasLoggedHintConfigError)
        {
            hasLoggedHintConfigError = true;
            Debug.LogError(
                "[InGameUI] Rejected throw hint is not fully assigned " +
                "(Chalk Hint Group, Chalk Hint Image, No Chalk / Already Thrown Hint Sprite).",
                this
            );
        }

        return false;
    }

    private void StopChalkHint()
    {
        KillChalkHintTween();
        HideChalkHint();
    }

    private void KillChalkHintTween()
    {
        chalkHintTween?.Kill();
        chalkHintTween = null;
    }

    private void HideChalkHint()
    {
        if (chalkHintGroup == null)
            return;

        chalkHintGroup.alpha = 0f;

        if (chalkHintTransform != null)
            chalkHintTransform.localScale = originalHintScale;

        // The hint is a child of this canvas: don't toggle it while this object is
        // itself being deactivated or destroyed (alpha 0 already hides it).
        if (chalkHintGroup.gameObject != gameObject && gameObject.activeInHierarchy)
            chalkHintGroup.gameObject.SetActive(false);
    }

    private void RestoreChalkTransform()
    {
        if (chalkRect == null)
            return;

        chalkRect.localScale = originalChalkScale;
        chalkRect.localRotation = originalChalkRotation;
    }

    private void OnDestroy()
    {
        StopChalkReminder();
    }

    private void RefreshChalkOpacity()
    {
        if (chalkCountImage == null || teacher == null)
            return;

        Color color = chalkCountImage.color;
        color.a = teacher.HasThrown ? 0.5f : 1f;
        chalkCountImage.color = color;
    }

    private void RefreshChalkCount(int chalkCount)
    {
        if (chalkCountImage == null)
            return;

        int spriteIndex = Mathf.Clamp(chalkCount, 0, ChalkSpriteCount - 1);
        Sprite sprite = chalkCountSprites != null && spriteIndex < chalkCountSprites.Length
            ? chalkCountSprites[spriteIndex]
            : null;

        chalkCountImage.sprite = sprite;
        chalkCountImage.enabled = sprite != null;
        //i have a feet fetish
        if (sprite == null && !hasLoggedMissingSprite)
        {
            hasLoggedMissingSprite = true;
            Debug.LogError(
                $"[InGameUI] Chalk sprite {spriteIndex} is not assigned. " +
                "Assign all six sprites in 0-5 order.",
                this
            );
        }
    }

    private void OnValidate()
    {
        if (chalkCountSprites == null)
            chalkCountSprites = new Sprite[ChalkSpriteCount];
        else if (chalkCountSprites.Length != ChalkSpriteCount)
            Array.Resize(ref chalkCountSprites, ChalkSpriteCount);
    }
    
    // todo refresh npc students stand up hints
    // 
}
