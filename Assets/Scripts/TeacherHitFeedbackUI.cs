using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Shows a single correct / wrong image in the centre of the teacher's screen
// whenever a thrown chalk hits a student.
public class TeacherHitFeedbackUI : MonoBehaviour
{
    [Header("Game References")]
    [SerializeField] private ChooseStudentManager chooseStudentManager;
    [SerializeField] private StudentGameManager roundManager;

    [Header("Feedback Sprites")]
    [SerializeField] private Sprite correctSprite;
    [SerializeField] private Sprite wrongSprite;

    [Header("Screen-Centre Feedback (Teacher Display)")]
    [Tooltip("CanvasGroup on the centred feedback object; it is faded and scaled as a whole.")]
    [SerializeField] private CanvasGroup feedbackGroup;
    [SerializeField] private Image feedbackImage;

    [Header("Animation")]
    [SerializeField, Min(0.01f)] private float popStartScale = 0.6f;
    [SerializeField, Min(0f)] private float popDuration = 0.12f;
    [SerializeField, Min(0f)] private float holdDuration = 0.58f;
    [SerializeField, Min(0f)] private float fadeDuration = 0.3f;

    private readonly HashSet<string> loggedErrors = new HashSet<string>();
    private Sequence feedbackTween;
    private Transform feedbackTransform;
    private Vector3 originalScale = Vector3.one;

    // Raised when a correct / wrong result starts showing; other centre-screen UI yields to it.
    public event Action OnFeedbackShown;

    public bool IsShowing => feedbackTween != null;

    private void Awake()
    {
        if (feedbackGroup == null)
            return;

        feedbackTransform = feedbackGroup.transform;
        originalScale = feedbackTransform.localScale;
    }

    private void OnEnable()
    {
        if (chooseStudentManager != null)
            chooseStudentManager.OnStudentHitResolved += OnStudentHitResolved;
        else
            LogErrorOnce("missing-choose", "[TeacherHitFeedbackUI] ChooseStudentManager is not assigned.");

        if (roundManager != null)
            roundManager.OnRoundOver += OnRoundOver;
        else
            LogErrorOnce("missing-round", "[TeacherHitFeedbackUI] StudentGameManager is not assigned; " +
                                          "feedback will not hide when the round ends.");

        StopFeedbackAndHide();
    }

    private void OnDisable()
    {
        if (chooseStudentManager != null)
            chooseStudentManager.OnStudentHitResolved -= OnStudentHitResolved;

        if (roundManager != null)
            roundManager.OnRoundOver -= OnRoundOver;

        StopFeedbackAndHide();
    }

    private void OnDestroy()
    {
        KillFeedbackTween();
    }

    private void OnRoundOver(RoundResult result, ExamScore score)
    {
        StopFeedbackAndHide();
    }

    private void OnStudentHitResolved(HitStudent student, bool correct)
    {
        // Guard only: a new hit restarts the feedback from the beginning.
        StopFeedbackAndHide();

        Sprite feedbackSprite = correct ? correctSprite : wrongSprite;
        if (!CanShowFeedback(feedbackSprite, correct))
            return;

        feedbackImage.sprite = feedbackSprite;
        feedbackImage.preserveAspect = true;
        Color color = feedbackImage.color;
        color.a = 1f;
        feedbackImage.color = color;

        feedbackGroup.alpha = 1f;
        feedbackTransform.localScale = originalScale * popStartScale;
        feedbackGroup.gameObject.SetActive(true);

        feedbackTween = DOTween.Sequence()
            .Append(feedbackTransform.DOScale(originalScale, popDuration).SetEase(Ease.OutBack))
            .AppendInterval(holdDuration)
            .Append(feedbackGroup.DOFade(0f, fadeDuration))
            .SetUpdate(true)
            .OnComplete(() =>
            {
                feedbackTween = null;
                HideFeedback();
            });

        OnFeedbackShown?.Invoke();
    }

    private bool CanShowFeedback(Sprite feedbackSprite, bool correct)
    {
        bool valid = true;

        if (feedbackGroup == null || feedbackTransform == null)
        {
            LogErrorOnce("runtime-group", "[TeacherHitFeedbackUI] Feedback CanvasGroup is not assigned.");
            valid = false;
        }

        if (feedbackImage == null)
        {
            LogErrorOnce("runtime-image", "[TeacherHitFeedbackUI] Feedback Image is not assigned.");
            valid = false;
        }

        if (feedbackSprite == null)
        {
            string resultName = correct ? "Correct" : "Wrong";
            LogErrorOnce($"runtime-sprite-{resultName}",
                $"[TeacherHitFeedbackUI] The {resultName} Sprite is not assigned.");
            valid = false;
        }

        return valid;
    }

    private void StopFeedbackAndHide()
    {
        KillFeedbackTween();
        HideFeedback();
    }

    private void HideFeedback()
    {
        if (feedbackGroup == null)
            return;

        feedbackGroup.alpha = 0f;

        if (feedbackTransform != null)
            feedbackTransform.localScale = originalScale;

        // Never deactivate the object this manager lives on.
        if (feedbackGroup.gameObject != gameObject)
            feedbackGroup.gameObject.SetActive(false);
    }

    private void KillFeedbackTween()
    {
        if (feedbackTween == null)
            return;

        feedbackTween.Kill();
        feedbackTween = null;
    }

    private void LogErrorOnce(string key, string message)
    {
        if (loggedErrors.Add(key))
            Debug.LogError(message, this);
    }
}
