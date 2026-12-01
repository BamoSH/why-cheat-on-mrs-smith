using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameEndManager : MonoBehaviour
{
    public static bool RestartRequested { get; private set; }

    public AudioClip gameEndSound;

    [Header("Round")]
    [SerializeField] private StudentGameManager gameManager;
    [SerializeField] private StudentController student;
    [SerializeField] private TeacherController teacher;
    [SerializeField] private RoundResultUI studentSettlementUI;
    [SerializeField] private RoundResultUI teacherSettlementUI;

    [Header("Student end screens")]
    [SerializeField] private GameObject studentWinPanel;
    [SerializeField] private GameObject studentLosePanel;

    [Header("Teacher end screens")]
    [SerializeField] private GameObject teacherWinPanel;
    [SerializeField] private GameObject teacherLosePanel;

    private bool ending;
    private bool isGameOver;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRestartRequest()
    {
        RestartRequested = false;
    }

    private void Awake()
    {
        Time.timeScale = 1f;

        studentWinPanel.SetActive(false);
        studentLosePanel.SetActive(false);
        teacherWinPanel.SetActive(false);
        teacherLosePanel.SetActive(false);
    }

    private void OnEnable()
    {
        gameManager.OnRoundOver += OnRoundOver;
    }

    private void OnDisable()
    {
        gameManager.OnRoundOver -= OnRoundOver;
        StopAllCoroutines();
    }

    private void OnRoundOver(RoundResult result, ExamScore score)
    {
        if (ending || isGameOver) return;

        ending = true;
        Time.timeScale = 0f;

        student.DisableInput();
        teacher.DisableInput();

        StartCoroutine(ShowResult(result, score));
    }

    private IEnumerator ShowResult(RoundResult result, ExamScore score)
    {
        if (result != RoundResult.TeacherWinByCatch)
        {
            Coroutine studentRoutine =
                StartCoroutine(studentSettlementUI.Show(score));

            Coroutine teacherRoutine =
                StartCoroutine(teacherSettlementUI.Show(score));

            yield return studentRoutine;
            yield return teacherRoutine;
        }

        EndGame(result == RoundResult.StudentWin ? "Student" : "Teacher");
    }

    public void EndGame(string winnerName)
    {
        if (isGameOver) return;

        isGameOver = true;
        Time.timeScale = 0f;

        bool studentWon = winnerName == "Student";

        studentWinPanel.SetActive(studentWon);
        studentLosePanel.SetActive(!studentWon);
        teacherWinPanel.SetActive(!studentWon);
        teacherLosePanel.SetActive(studentWon);

        if (gameEndSound != null)
            AudioManager.Instance.PlaySFX(gameEndSound);
    }

    public void RestartGame()
    {
        RestartRequested = true;
        ReloadScene();
    }

    public void ReturnToMenu()
    {
        RestartRequested = false;
        ReloadScene();
    }

    public static void ClearRestartRequest()
    {
        RestartRequested = false;
    }

    private void ReloadScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
