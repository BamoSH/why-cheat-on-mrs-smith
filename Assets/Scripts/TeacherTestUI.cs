using DG.Tweening;
using TMPro;
using UnityEngine;
using Random = UnityEngine.Random;

public class TeacherTestUI : MonoBehaviour
{
    [Header("Game References")]
    [SerializeField] private TeacherController teacher;
    [SerializeField] private TeacherTest challenge;

    [Header("UI References")]
    [SerializeField] private GameObject panel;
    [SerializeField] private RectTransform paperRect;
    [SerializeField] private CanvasGroup paperGroup;
    [SerializeField] private ScoreReveal scoreReveal;
    [SerializeField] private TMP_Text valueText;
    [SerializeField] private TMP_Text targetText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private TMP_Text sliderResetHintText;

    [Header("Per-paper Randomness")]
    [SerializeField, Min(0f)] private float maxScoreTilt = 5f;
    [SerializeField] private Vector2 maxScoreOffset = new Vector2(15f, 19f);

    [Header("Paper Swap")]
    [Tooltip("How far the paper travels, as a fraction of its width.")]
    [SerializeField] private float swapDistance = 0.9f;
    [SerializeField] private float swapOutDuration = 0.24f;
    [SerializeField] private float swapInDuration = 0.26f;
    [SerializeField] private float swapOutTilt = -6f;
    [SerializeField] private float swapInTilt = 4f;

    private Vector2 paperHome;
    private Vector2 scoreHome;
    private TeacherTest.SlideState lastState = TeacherTest.SlideState.Idle;
    private bool wasVisible;
    private bool swappingOut;
    private Sequence swapSequence;

    private void Awake()
    {
        SetSliderResetHintVisible(false);

        if (teacher == null || challenge == null || panel == null ||
            paperRect == null || paperGroup == null || scoreReveal == null)
        {
            Debug.LogError("[TeacherTestUI] Required references are missing.", this);
            enabled = false;
            return;
        }

        paperHome = paperRect.anchoredPosition;
        scoreHome = scoreReveal.Rect.anchoredPosition;
    }

    private void LateUpdate()
    {
        TeacherTest.SlideState state = challenge.State;

        bool visible = !teacher.isStand &&
                       state != TeacherTest.SlideState.Idle;

        if (panel.activeSelf != visible)
            panel.SetActive(visible);

        bool needsZero = state == TeacherTest.SlideState.WaitForZero ||
                         state == TeacherTest.SlideState.ZeroConfirmed ||
                         state == TeacherTest.SlideState.WaitForReturn;
        SetSliderResetHintVisible(visible && panel.activeInHierarchy &&
                                  needsZero && teacher.SlideValue > challenge.Tolerance);

        if (!visible)
        {
            if (wasVisible)
                ResetPaperPose();

            wasVisible = false;
            lastState = state;
            return;
        }

        if (!wasVisible)
        {
            // Sitting down always starts a fresh paper.
            ShowNewPaper();
            PlaySlideIn();
        }
        else if (lastState == TeacherTest.SlideState.WaitForReturn &&
                 state == TeacherTest.SlideState.ZeroConfirmed)
        {
            // Returning to zero finishes the paper. The next target may equal the
            // last one, so the swap keys off the state change, not the target.
            PlaySwap();
        }

        if (state == TeacherTest.SlideState.WaitForReturn &&
            lastState != TeacherTest.SlideState.WaitForReturn)
        {
            scoreReveal.Pop();
        }

        wasVisible = true;
        lastState = state;

        RefreshReveal(state);
        RefreshText(state);
    }

    private void OnDisable()
    {
        SetSliderResetHintVisible(false);
        KillTweens();
        wasVisible = false;
    }

    private void OnDestroy()
    {
        KillTweens();
    }

    private void SetSliderResetHintVisible(bool visible)
    {
        if (sliderResetHintText == null)
            return;

        if (visible)
            sliderResetHintText.text = "slider back";

        if (sliderResetHintText.gameObject.activeSelf != visible)
            sliderResetHintText.gameObject.SetActive(visible);
    }

    private void ShowNewPaper()
    {
        if (!scoreReveal.Show(challenge.TargetValue))
            return;

        scoreReveal.SetTilt(Random.Range(-maxScoreTilt, maxScoreTilt));
        scoreReveal.Rect.anchoredPosition = scoreHome + new Vector2(
            Random.Range(-maxScoreOffset.x, maxScoreOffset.x),
            Random.Range(-maxScoreOffset.y, maxScoreOffset.y));
    }

    private void RefreshReveal(TeacherTest.SlideState state)
    {
        if (!scoreReveal.HasScore)
            return;

        float ratio;

        if (swappingOut || state == TeacherTest.SlideState.WaitForReturn)
            ratio = 1f;
        else if (state == TeacherTest.SlideState.WaitForTarget)
            ratio = Mathf.Clamp01(teacher.SlideValue / scoreReveal.TargetScore);
        else
            ratio = 0f;

        scoreReveal.SetReveal(ratio);
    }

    private void PlaySlideIn()
    {
        KillSwap();

        float distance = paperRect.rect.width * swapDistance;
        paperRect.anchoredPosition = paperHome + Vector2.right * distance;
        paperRect.localRotation = Quaternion.Euler(0f, 0f, swapInTilt);
        paperGroup.alpha = 0f;

        swapSequence = DOTween.Sequence()
            .Append(paperRect.DOAnchorPos(paperHome, swapInDuration).SetEase(Ease.OutCubic))
            .Join(paperRect.DOLocalRotate(Vector3.zero, swapInDuration).SetEase(Ease.OutCubic))
            .Join(paperGroup.DOFade(1f, swapInDuration))
            .SetUpdate(true);
    }

    private void PlaySwap()
    {
        KillSwap();
        swappingOut = true;

        float distance = paperRect.rect.width * swapDistance;

        swapSequence = DOTween.Sequence()
            .Append(paperRect.DOAnchorPos(paperHome + Vector2.left * distance, swapOutDuration)
                .SetEase(Ease.InQuad))
            .Join(paperRect.DOLocalRotate(new Vector3(0f, 0f, swapOutTilt), swapOutDuration)
                .SetEase(Ease.InQuad))
            .Join(paperGroup.DOFade(0f, swapOutDuration))
            .SetUpdate(true)
            .OnComplete(() =>
            {
                swapSequence = null;
                swappingOut = false;
                ShowNewPaper();
                PlaySlideIn();
            });
    }

    private void ResetPaperPose()
    {
        KillTweens();
        paperRect.anchoredPosition = paperHome;
        paperRect.localRotation = Quaternion.identity;
        paperGroup.alpha = 1f;
    }

    private void KillSwap()
    {
        swapSequence?.Kill();
        swapSequence = null;
        swappingOut = false;
    }

    private void KillTweens()
    {
        KillSwap();
        if (scoreReveal != null)
            scoreReveal.StopPop();
    }

    private void RefreshText(TeacherTest.SlideState state)
    {
        if (valueText != null)
            valueText.text = $"当前值：{teacher.SlideValue:F0}";

        if (targetText != null)
            targetText.text = $"目标分数：{challenge.TargetValue:F0}";

        if (progressText != null)
            progressText.text = $"批改进度：{challenge.CompletedCount}/{challenge.RequiredCount}";

        if (feedbackText == null)
            return;

        switch (state)
        {
            case TeacherTest.SlideState.WaitForZero:
                feedbackText.text = "请先将滑块归零";
                break;

            case TeacherTest.SlideState.ZeroConfirmed:
                feedbackText.text = "请保持滑块归零";
                break;

            case TeacherTest.SlideState.WaitForTarget:
                feedbackText.text = $"请批改到 {challenge.TargetValue:F0} 分";
                break;

            case TeacherTest.SlideState.WaitForReturn:
                feedbackText.text = "批改完成！请将滑块归零";
                break;

            default:
                feedbackText.text = "";
                break;
        }
    }
}
