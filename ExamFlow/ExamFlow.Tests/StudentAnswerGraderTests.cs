using ExamFlow.Application.Common;

namespace ExamFlow.Tests;

public sealed class StudentAnswerGraderTests
{
    [Theory]
    [InlineData(new long[] { 1, 3 }, new long[] { 3, 1 }, true)]
    [InlineData(new long[] { 1, 3 }, new long[] { 1 }, false)]
    [InlineData(new long[] { 1, 3 }, new long[] { 1, 2, 3 }, false)]
    [InlineData(new long[] { 1, 3 }, new long[] { 1, 1, 3 }, false)]
    [InlineData(new long[] { }, new long[] { }, false)]
    public void RequiresExactAnswerSet(long[] correct, long[] selected, bool expected)
    {
        Assert.Equal(expected, StudentAnswerGrader.IsCorrect(correct, selected));
    }

    [Theory]
    [InlineData(1, 3, 33.33)]
    [InlineData(2, 3, 66.67)]
    [InlineData(0, 3, 0)]
    [InlineData(0, 0, 0)]
    public void RoundsPercentageToTwoDecimals(int correct, int total, double expected)
    {
        Assert.Equal((decimal)expected, StudentAnswerGrader.Percentage(correct, total));
    }
}
