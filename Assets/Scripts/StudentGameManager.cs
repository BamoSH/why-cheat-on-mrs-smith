using System;
using UnityEngine;

public enum RoundResult
{
    None,
    StudentWin,
    TeacherWinByScore,
    TeacherWinByCatch
}

public class StudentGameManager : MonoBehaviour
{
    public static StudentGameManager Instance { get; private set; }

    [Header("Refs")]
    [SerializeField] private StudentController student;
    [SerializeField] private ExamManager exam;
    [SerializeField] private ClassroomManager classroom;

    [Header("Standalone testing")]
    [SerializeField] private bool autoStartForTesting = true;

    public event Action<RoundResult, ExamScore> OnRoundOver;

    public RoundResult Result { get; private set; } = RoundResult.None;
    public ExamScore FinalScore { get; private set; }
    public bool IsOver => Result != RoundResult.None;

    public int hitCount;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnEnable()
    {
        if (exam != null)
            exam.OnExamSubmitted += OnExamSubmitted;
    }

    private void OnDisable()
    {
        if (exam != null)
            exam.OnExamSubmitted -= OnExamSubmitted;
    }



    private void Start()
    {
        if (classroom == null)
        {
            Debug.LogWarning("[Round] No ClassroomManager assigned - NPCs will never receive " +
                             "BeginRound()/EndRound() and will just sit there.");
        }

        if (autoStartForTesting) BeginRound();
    }
    
    public void BeginRound()
    {
        if (IsOver) return;
        student?.EnableInput();
        exam?.BeginExam();
        classroom?.BeginRound();
        Debug.Log("[Round] student gameplay started");
    }
    
    private void OnExamSubmitted(ExamScore score)
    {
        Finish(
            score.passed
                ? RoundResult.StudentWin
                : RoundResult.TeacherWinByScore,
            score);
    }

    private void Finish(RoundResult result, ExamScore score)
    {
        if (IsOver) return;

        Result = result;
        FinalScore = score;

        student?.DisableInput();
        exam?.StopExam();
        classroom?.EndRound();

        OnRoundOver?.Invoke(result, score);
    }


}

