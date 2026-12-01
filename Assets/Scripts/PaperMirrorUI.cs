using UnityEngine;
using UnityEngine.UI;

public class PaperMirrorUI : MonoBehaviour
{
    [SerializeField] private ExamManager exam;
    [SerializeField] private Image[] answerSlots;
    [SerializeField] private Sprite emptySlotSprite;

    private void OnEnable()
    {
        exam.OnPaperChanged += Redraw;
        Redraw();
    }

    private void Start()
    {
        Redraw();
    }

    private void OnDisable()
    {
        exam.OnPaperChanged -= Redraw;
    }

    private void Redraw()
    {
        if (exam.Paper == null) return;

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
}