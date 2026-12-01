using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RoundResultUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ExamManager exam;
    [SerializeField] private StudentGameManager gameManager;
    [SerializeField] private RectTransform panel;

    [Header("Paper preview: 50 slots, row by row")]
    [SerializeField] private Image[] answerSlots;
    [SerializeField] private Sprite emptySlotSprite;

    [Header("Question marks")]
    [SerializeField] private Image[] questionMarks;
    [SerializeField] private Sprite correctSprite;
    [SerializeField] private Sprite wrongSprite;

    [Header("Grading and penalty")]
    [SerializeField] private TMP_Text gradingText;
    [SerializeField] private TMP_Text penaltyText;
    [SerializeField] private int penaltyPerHit = 10;

    [Header("Final score")]
    [SerializeField] private Image finalScoreImage;
    [SerializeField] private Image scoreImage;
    [SerializeField] private Sprite[] scoreSprites = new Sprite[11];

    [Header("Timing")]
    [SerializeField] private float slideDuration = 0.6f;
    [SerializeField] private float markInterval = 0.5f;
    [SerializeField] private float penaltyDuration = 3f;
    [SerializeField] private float scoreDuration = 3f;

    private Vector2 centerPosition;
    private Tween slideTween;

    private void Awake()
    {
        centerPosition = panel.anchoredPosition;
        panel.gameObject.SetActive(false);
    }

    public IEnumerator Show(ExamScore score)
    {
        DrawPaper();

        foreach (Image mark in questionMarks)
            mark.enabled = false;

        gradingText.text = "Grading...";
        gradingText.gameObject.SetActive(true);
        penaltyText.gameObject.SetActive(false);
        finalScoreImage.gameObject.SetActive(false);
        scoreImage.gameObject.SetActive(false);

        float distance =
            ((RectTransform)panel.parent).rect.height + panel.rect.height;

        panel.anchoredPosition =
            centerPosition + Vector2.down * distance;

        panel.gameObject.SetActive(true);

        slideTween = panel.DOAnchorPos(centerPosition, slideDuration)
            .SetEase(Ease.OutCubic)
            .SetUpdate(true);

        yield return slideTween.WaitForCompletion();

        for (int i = 0; i < exam.Paper.Count; i++)
        {
            yield return new WaitForSecondsRealtime(markInterval);

            questionMarks[i].sprite =
                exam.Paper.Questions[i].IsFullyCorrect
                    ? correctSprite
                    : wrongSprite;

            questionMarks[i].enabled = true;
        }

        yield return new WaitForSecondsRealtime(markInterval);

        int hits = gameManager.hitCount;
        int penalty = hits * penaltyPerHit;
        int finalScore = Mathf.Clamp(
            score.correctQuestions * 10 - penalty, 0, 100);

        penaltyText.text =
            $"The teacher caught the student {hits} " +
            $"{(hits == 1 ? "time" : "times")} and decided to deduct " +
            $"{penalty} {(penalty == 1 ? "point" : "points")}.";

        penaltyText.gameObject.SetActive(true);

        yield return new WaitForSecondsRealtime(penaltyDuration);

        gradingText.gameObject.SetActive(false);
        penaltyText.gameObject.SetActive(false);

        finalScoreImage.gameObject.SetActive(true);
        scoreImage.sprite = scoreSprites[finalScore / 10];
        scoreImage.gameObject.SetActive(true);

        yield return new WaitForSecondsRealtime(scoreDuration);

        panel.gameObject.SetActive(false);
    }

    private void DrawPaper()
    {
        for (int i = 0; i < answerSlots.Length; i++)
        {
            int row = i / 5;
            int column = i % 5;

            Image slot = answerSlots[i];
            slot.sprite = null;

            if (row < exam.Paper.Count)
            {
                ExamQuestion question = exam.Paper.Questions[row];

                if (column < question.SlotCount)
                {
                    int symbol = question.filled[column];

                    slot.sprite = symbol >= 0
                        ? exam.GetSprite(symbol)
                        : emptySlotSprite;
                }
            }

            slot.enabled = slot.sprite != null;
        }
    }

    private void OnDestroy()
    {
        slideTween?.Kill();
    }
}

