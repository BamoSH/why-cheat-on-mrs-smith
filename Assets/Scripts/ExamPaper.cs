using System;
using System.Collections.Generic;

[Serializable]
public class ExamQuestion
{
    public int[] answer;
    public int[] filled;
    public int FilledCount { get; private set; }
    public int SlotCount => answer.Length;
    public bool IsComplete => FilledCount >= SlotCount;
    public int CorrectSlotCount
    {
        get
        {
            int correct = 0;
            for (int i = 0; i < SlotCount; i++)
                if (filled[i] == answer[i]) correct++;
            return correct;
        }
    }
    public bool IsFullyCorrect => IsComplete && CorrectSlotCount == SlotCount;

    public ExamQuestion(int slotCount)
    {
        answer = new int[slotCount];
        filled = new int[slotCount];
        for (int i = 0; i < slotCount; i++) filled[i] = -1;
    }

    public bool Write(int symbolId)
    {
        if (IsComplete) return false;
        filled[FilledCount++] = symbolId;
        return true;
    }
}

public class ExamPaper
{
    public readonly List<ExamQuestion> Questions = new List<ExamQuestion>();
    public int Count => Questions.Count;
    public int TotalSlots
    {
        get
        {
            int total = 0;
            foreach (ExamQuestion question in Questions) total += question.SlotCount;
            return total;
        }
    }

    public int SlotsPerQuestion
    {
        get
        {
            int maximum = 0;
            foreach (ExamQuestion question in Questions)
                if (question.SlotCount > maximum) maximum = question.SlotCount;
            return maximum;
        }
    }

    public static ExamPaper GenerateFixed(int[][] answers)
    {
        var paper = new ExamPaper();
        foreach (int[] answer in answers)
        {
            var question = new ExamQuestion(answer.Length);
            Array.Copy(answer, question.answer, answer.Length);
            paper.Questions.Add(question);
        }
        return paper;
    }

    public static ExamPaper GenerateFixed(int[] answer)
    {
        return GenerateFixed(new[] { answer });
    }
}

public struct ExamScore
{
    public int totalQuestions, correctQuestions, totalSlots, correctSlots;
    public float accuracy, questionAccuracy, symbolAccuracy;
    public bool passed;

    public override string ToString() =>
        $"questions {correctQuestions}/{totalQuestions}, " +
        $"symbols {correctSlots}/{totalSlots}, " +
        $"accuracy {accuracy:P0}, passed {passed}";
}


