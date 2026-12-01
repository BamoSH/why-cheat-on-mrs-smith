using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;

public class DualDisplayIntroManager : MonoBehaviour
{
    [Header("Controllers")]
    [SerializeField] private StudentController student;
    [SerializeField] private TeacherController teacher;
    [SerializeField] private TeacherTest teacherTest;

    [Header("Menus and intro roots")]
    [SerializeField] private GameObject studentMainMenu;
    [SerializeField] private GameObject teacherMainMenu;
    [SerializeField] private GameObject studentIntro;
    [SerializeField] private GameObject teacherIntro;

    [Header("Camera Switching")]
    [SerializeField] private Camera studentMenuCamera;
    [SerializeField] private Camera teacherMenuCamera;
    [SerializeField] private Camera studentGameCamera;
    [SerializeField] private Camera teacherGameCamera;

    [Header("Student: 6 pages. Teacher: 7 pages.")]
    [SerializeField] private GameObject[] studentPages;
    [SerializeField] private GameObject[] teacherPages;

    [Header("Page 4 countdowns")]
    [SerializeField] private TMP_Text studentPage4CountdownText;
    [SerializeField] private TMP_Text teacherPage4CountdownText;

    [Header("Teacher page 2 sound")]
    [SerializeField] private AudioClip studentStandSound;

    [Header("Teacher page 6 grading")]
    [SerializeField] private ScoreReveal tutorialScore;
    [SerializeField] private GameObject tutorialSliderBackHint;

    [Header("Ready page exit")]
    [SerializeField] private float exitDuration = 0.6f;

    private const float SlideTutorialTarget = 75f;

    private enum SlideTutorialStep
    {
        None,
        HoldZero,
        WaitForTarget,
        WaitForReturn
    }

    private InputSystem_Actions input;
    private SlideTutorialStep slideStep;
    private bool started;
    private bool running;
    private bool studentDone;
    private bool teacherDone;
    private bool cameraBindingsValid;
    private Sequence exitTween;

    private float SlideValue =>
        Mathf.Clamp01(input.Teacher.Slide.ReadValue<float>()) * 100f;

    public bool BothReadyAndHolding =>
        running &&
        studentDone &&
        teacherDone &&
        input.Student.StandUp.IsPressed() &&
        input.Teacher.StandUp.IsPressed();

    private void Awake()
    {
        input = new InputSystem_Actions();
    }

    private void Start()
    {
        if (Display.displays.Length > 1)
            Display.displays[1].Activate();

        SetMenuCameraActive(true);

        studentMainMenu.SetActive(true);
        teacherMainMenu.SetActive(true);
        studentIntro.SetActive(false);
        teacherIntro.SetActive(false);
    }

    public void BeginIntro()
    {
        Debug.Log("Begin intro");
        if (started) return;

        started = true;
        SetMenuCameraActive(false);
        running = true;

        studentMainMenu.SetActive(false);
        teacherMainMenu.SetActive(false);
        studentIntro.SetActive(true);
        teacherIntro.SetActive(true);

        input.Student.StandUp.wantsInitialStateCheck = true;
        input.Teacher.StandUp.wantsInitialStateCheck = true;

        input.Student.Enable();
        input.Teacher.Enable();

        StartCoroutine(StudentIntro());
        StartCoroutine(TeacherIntro());
    }

    private void SetMenuCameraActive(bool showMenu)
    {

        studentGameCamera.enabled = !showMenu;
        teacherGameCamera.enabled = !showMenu;

        studentMenuCamera.enabled = showMenu;
        teacherMenuCamera.enabled = showMenu;
    }

    private void Update()
    {
        // if (!running) return;
        //
        // if (input.Student.StandUp.WasPressedThisFrame() ||
        //     input.Student.StandUp.WasReleasedThisFrame())
        // {
        //     student.SetSitting(input.Student.StandUp.IsPressed());
        // }
        //
        // if (input.Teacher.StandUp.WasPressedThisFrame() ||
        //     input.Teacher.StandUp.WasReleasedThisFrame())
        // {
        //     teacher.SetSitting(input.Teacher.StandUp.IsPressed());
        // }
    }

    private IEnumerator StudentIntro()
    {
        ShowPage(studentPages, 0);
        yield return new WaitUntil(
            () => input.Student.StandUp.IsPressed());

        ShowPage(studentPages, 1);
        yield return new WaitUntil(
            () => input.Student.SelectRight.WasPressedThisFrame());

        ShowPage(studentPages, 2);
        yield return new WaitForSecondsRealtime(3f);

        ShowPage(studentPages, 3);
        yield return PageCountdown(studentPage4CountdownText, 10f);

        ShowPage(studentPages, 4);
        yield return new WaitUntil(
            () => input.Student.StandUp.WasReleasedThisFrame());
        yield return new WaitForSecondsRealtime(1f);

        ShowPage(studentPages, 5);
        studentDone = true;
    }

    private IEnumerator TeacherIntro()
    {
        ShowPage(teacherPages, 0);
        yield return new WaitUntil(
            () => input.Teacher.StandUp.IsPressed());

        ShowPage(teacherPages, 1);
        StartCoroutine(PlayStudentStandSound());
        yield return new WaitUntil(
            () => input.Teacher.StandUp.WasReleasedThisFrame());

        ShowPage(teacherPages, 2);
        yield return new WaitUntil(() =>
            input.Teacher.SelectLeft.WasPressedThisFrame() ||
            input.Teacher.SelectMid.WasPressedThisFrame() ||
            input.Teacher.SelectRight.WasPressedThisFrame());

        ShowPage(teacherPages, 3);
        yield return PageCountdown(teacherPage4CountdownText, 10f);

        ShowPage(teacherPages, 4);
        yield return new WaitUntil(
            () => input.Teacher.StandUp.IsPressed());

        ShowPage(teacherPages, 5);
        yield return SlideTutorial();

        ShowPage(teacherPages, 6);
        teacherDone = true;
    }

    private IEnumerator PageCountdown(TMP_Text countdownText, float duration)
    {
        double endTime = Time.realtimeSinceStartupAsDouble + duration;
        int displayedSeconds = -1;

        while (true)
        {
            double remaining = endTime - Time.realtimeSinceStartupAsDouble;
            if (remaining <= 0d) break;

            int seconds = Mathf.CeilToInt((float)remaining);
            if (countdownText != null && seconds != displayedSeconds)
            {
                countdownText.SetText("Next in {0}s", seconds);
                displayedSeconds = seconds;
            }

            yield return null;
        }

        if (countdownText != null)
            countdownText.text = string.Empty;
    }

    private IEnumerator PlayStudentStandSound()
    {
        yield return new WaitForSecondsRealtime(2f);

        if (studentStandSound != null)
            AudioManager.Instance.PlaySFX(studentStandSound);
    }

    private IEnumerator SlideTutorial()
    {
        float zeroTime = 0f;

        if (tutorialScore != null)
            tutorialScore.Show(SlideTutorialTarget);

        slideStep = SlideTutorialStep.HoldZero;

        while (zeroTime < teacherTest.FeedbackDuration)
        {
            yield return null;

            zeroTime = SlideValue <= teacherTest.Tolerance
                ? zeroTime + Time.unscaledDeltaTime
                : 0f;
        }

        slideStep = SlideTutorialStep.WaitForTarget;

        yield return new WaitUntil(() =>
            Mathf.Abs(SlideValue - SlideTutorialTarget) <= teacherTest.Tolerance);

        slideStep = SlideTutorialStep.WaitForReturn;

        if (tutorialScore != null)
            tutorialScore.Pop();

        yield return new WaitUntil(() =>
            SlideValue <= teacherTest.Tolerance);

        slideStep = SlideTutorialStep.None;
        SetTutorialSliderBackHintVisible(false);
    }

    private void LateUpdate()
    {
        RefreshSlideTutorialUI();
    }

    // Same feedback as the grading paper: red follows the slider, full once graded.
    private void RefreshSlideTutorialUI()
    {
        if (slideStep == SlideTutorialStep.None)
            return;

        float value = SlideValue;

        // Like the grading paper, the hint shows whenever this step needs zero
        // and the slider is still up.
        bool needsZero = slideStep != SlideTutorialStep.WaitForTarget;
        SetTutorialSliderBackHintVisible(needsZero && value > teacherTest.Tolerance);

        if (tutorialScore == null)
            return;

        float ratio = slideStep switch
        {
            SlideTutorialStep.WaitForTarget => Mathf.Clamp01(value / SlideTutorialTarget),
            SlideTutorialStep.WaitForReturn => 1f,
            _ => 0f
        };

        tutorialScore.SetReveal(ratio);
    }

    private void SetTutorialSliderBackHintVisible(bool visible)
    {
        if (tutorialSliderBackHint != null &&
            tutorialSliderBackHint.activeSelf != visible)
        {
            tutorialSliderBackHint.SetActive(visible);
        }
    }

    private void ShowPage(GameObject[] pages, int index)
    {
        for (int i = 0; i < pages.Length; i++)
            pages[i].SetActive(i == index);
    }

    public IEnumerator ExitIntro()
    {
        running = false;
        input.Disable();

        RectTransform studentPage =
            studentPages[5].GetComponent<RectTransform>();

        RectTransform teacherPage =
            teacherPages[6].GetComponent<RectTransform>();

        exitTween = DOTween.Sequence().SetUpdate(true);

        exitTween.Join(
            studentPage.DOAnchorPosY(ExitY(studentPage), exitDuration)
                .SetEase(Ease.InCubic));

        exitTween.Join(
            teacherPage.DOAnchorPosY(ExitY(teacherPage), exitDuration)
                .SetEase(Ease.InCubic));

        yield return exitTween.WaitForCompletion();

        studentIntro.SetActive(false);
        teacherIntro.SetActive(false);
    }

    private float ExitY(RectTransform page)
    {
        return page.anchoredPosition.y +
            ((RectTransform)page.parent).rect.height +
            page.rect.height;
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDisable()
    {
        running = false;
        slideStep = SlideTutorialStep.None;
        StopAllCoroutines();
        exitTween?.Kill();
        input?.Disable();
    }

    private void OnDestroy()
    {
        input?.Dispose();
    }
}

