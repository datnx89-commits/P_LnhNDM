namespace ExamFlow.Application.Common;

public static class StudentAnswerGrader
{
    public static bool IsCorrect(
        IReadOnlyCollection<long> correctOptionIds,
        IReadOnlyCollection<long> selectedOptionIds)
    {
        var correct = correctOptionIds.ToHashSet();
        return correct.Count > 0
            && selectedOptionIds.Distinct().Count() == selectedOptionIds.Count
            && correct.SetEquals(selectedOptionIds);
    }

    public static decimal Percentage(int correctCount, int totalQuestions) =>
        totalQuestions == 0 ? 0 : Math.Round(
            (decimal)correctCount * 100 / totalQuestions, 2,
            MidpointRounding.AwayFromZero);
}
