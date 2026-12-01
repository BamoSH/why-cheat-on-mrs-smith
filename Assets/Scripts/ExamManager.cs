using System;
using UnityEngine;

public enum ScoringMode { PerQuestion, PerSymbol }

public class ExamManager : MonoBehaviour
{
    [Header("0 = Circle / A, 1 = Square / X, 2 = Triangle / B")]
    [SerializeField] private Sprite[] symbolSprites = new Sprite[3];
    
    [Header("Scoring")]
    [SerializeField] private ScoringMode scoringMode = ScoringMode.PerQuestion;
    [SerializeField, Range(0f, 1f)] private float passAccuracy = 0.6f;
    [SerializeField] private bool mustExceedLine = true;
    [SerializeField] private float timeLimit;
    [SerializeField] private int hitCount;

    public int HitCount
    {
        get => hitCount;
        set => hitCount = value;
    }
    // One row per paper, one string per question.
    private static readonly string[][] Answers =
    {
        new[] { "0", "21", "021", "1020", "02", "1", "21012", "120", "01", "20" },
        new[] { "201", "0", "1212", "01", "20102", "12", "0", "210", "10", "21" },
        new[] { "12", "02102", "1", "201", "0120", "21", "102", "0", "20", "12" },
        new[] { "21", "021", "1200", "2", "01210", "201", "12", "01", "0", "21" }
    };

    public event Action OnPaperChanged;
    public event Action<int, int, int> OnSlotFilled;
    public event Action<int> OnQuestionCompleted;
    public event Action<ExamScore> OnExamSubmitted;

    private bool canPeek;
    private float elapsed;

    public ExamPaper Paper { get; private set; }
    public ExamScore Score { get; private set; }
    public int PaperIndex { get; private set; }
    public int CurrentIndex { get; private set; }
    public bool IsSubmitted { get; private set; }
    public bool IsRunning { get; private set; }
    public int QuestionCount => Paper?.Count ?? 0;
    public int SlotsPerQuestion => 5; // UI row width.
    public int SymbolTypeCount => 3;
    public float TimeRemaining => timeLimit > 0 ? Mathf.Max(0, timeLimit - elapsed) : -1;
    public ExamQuestion CurrentQuestion =>
        Paper != null && CurrentIndex < Paper.Count ? Paper.Questions[CurrentIndex] : null;

    public bool CanPeek
    {
        get => canPeek;
        set
        {
            if (canPeek == value) return;
            canPeek = value;
            OnPaperChanged?.Invoke();
        }
    }

    private void Awake() => BuildPaper();

    public void BuildPaper()
    {
        PaperIndex = UnityEngine.Random.Range(0, Answers.Length);
        Paper = new ExamPaper();
        foreach (string answer in Answers[PaperIndex])
        {
            var question = new ExamQuestion(answer.Length);
            for (int i = 0; i < answer.Length; i++)
                question.answer[i] = answer[i] - '0';
            Paper.Questions.Add(question);
        }
        CurrentIndex = 0;
        elapsed = 0;
        IsSubmitted = false;
        IsRunning = false;
        Score = default;
        OnPaperChanged?.Invoke();
    }

    public void BeginExam()
    {
        if (IsRunning || IsSubmitted) return;
        IsRunning = true;
        elapsed = 0;
        OnPaperChanged?.Invoke();
    }

    public void StopExam()
    {
        IsRunning = false;
        OnPaperChanged?.Invoke();
    }

    private void Update()
    {
        if (!IsRunning || timeLimit <= 0) return;
        elapsed += Time.deltaTime;
        if (elapsed >= timeLimit) Submit();
    }

    public Sprite GetSprite(int id) =>
        symbolSprites != null && id >= 0 && id < symbolSprites.Length ? symbolSprites[id] : null;

    public string GetSymbol(int id) =>
        id == 0 ? "Circle" : id == 1 ? "Square" : id == 2 ? "Triangle" : "?";

    public int[] GetPeekedAnswer() =>
        IsRunning && CanPeek ? CurrentQuestion?.answer ?? Array.Empty<int>() : Array.Empty<int>();

    public bool TryFill(int symbolId)
    {
        if (!IsRunning || IsSubmitted || CanPeek || symbolId < 0 || symbolId >= 3)
            return false;

        ExamQuestion question = CurrentQuestion;
        if (question == null) return false;
        int slot = question.FilledCount;
        if (!question.Write(symbolId)) return false;

        OnSlotFilled?.Invoke(CurrentIndex, slot, symbolId);
        if (question.IsComplete)
        {
            int completed = CurrentIndex++;
            OnQuestionCompleted?.Invoke(completed);
            if (CurrentIndex == Paper.Count)
            {
                Submit();
                return true;
            }
        }
        OnPaperChanged?.Invoke();
        return true;
    }

    public ExamScore Submit()
    {
        if (IsSubmitted || Paper == null) return Score;
        Debug.Log("1. Exam submitted");
        IsSubmitted = true;
        IsRunning = false;

        var score = new ExamScore
        {
            totalQuestions = Paper.Count,
            totalSlots = Paper.TotalSlots
        };
        foreach (ExamQuestion question in Paper.Questions)
        {
            int correct = question.CorrectSlotCount;
            score.correctSlots += correct;
            if (question.IsComplete && correct == question.SlotCount)
                score.correctQuestions++;
        }
        score.questionAccuracy = (float)score.correctQuestions / score.totalQuestions;
        score.symbolAccuracy = (float)score.correctSlots / score.totalSlots;
        score.accuracy = scoringMode == ScoringMode.PerQuestion
            ? score.questionAccuracy : score.symbolAccuracy;
        score.passed = mustExceedLine
            ? score.accuracy > passAccuracy : score.accuracy >= passAccuracy;

        Score = score;
        OnPaperChanged?.Invoke();
        OnExamSubmitted?.Invoke(score);
        return score;
    }
}



