using UnityEngine;
using UnityEngine.UI;

public class ExamCanvasUI : MonoBehaviour
{
    [SerializeField] private ExamManager exam;

    [Header("Peek sheets")]
    [SerializeField] private GameObject peekPanel;
    [SerializeField] private GameObject[] peekSheets;

    [Header("Optional counter")]
    [SerializeField] private Text questionCounterText;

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
        if (peekPanel != null)
        {
            for (int i = 0; i < peekSheets.Length; i++)
            {
                if (peekSheets[i] != null)
                    peekSheets[i].SetActive(i == exam.PaperIndex);
            }

            peekPanel.SetActive(exam.IsRunning && !exam.IsSubmitted);
        }

        if (questionCounterText != null)
        {
            int current = Mathf.Min(
                exam.CurrentIndex + 1,
                exam.QuestionCount);

            questionCounterText.text =
                $"{current} / {exam.QuestionCount}";
        }
    }
}