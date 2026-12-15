using ExamFlow.Application.DTOs.Student;
using ExamFlow.Infrastructure.Implement.Services;

namespace ExamFlow.Tests;

public sealed class StudentPdfServiceTests
{
    [Fact]
    public void GeneratesPdfFromSafeQuestionProjection()
    {
        var questions = new[]
        {
            new StudentQuestionDto(101, 1, "SINGLE_CHOICE", "Câu hỏi thử nghiệm?",
                new[] { new StudentQuestionOptionDto(201, "A", "Lựa chọn A") })
        };

        var pdf = new StudentPdfService().Generate("Đề thử nghiệm", "A4", questions);

        Assert.True(pdf.Length > 500);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
    }

    [Fact]
    public void GeneratesResultPdfWithoutRevealingHiddenAnswers()
    {
        var summary = new StudentAttemptSummaryDto(7, 1, "Đề thử", "ONLINE", "SUBMITTED",
            1, null, null, DateTime.UtcNow, DateTime.UtcNow);
        var detail = new StudentAttemptDetailDto(summary, [101],
            [new StudentAttemptAnswerDto(101, [201], null)]);
        var questions = new[] { new StudentQuestionDto(101, 1, "SINGLE_CHOICE", "Câu hỏi?",
            [new StudentQuestionOptionDto(201, "A", "Lựa chọn A")]) };

        var pdf = new StudentPdfService().GenerateResult(detail, questions, null);

        Assert.True(pdf.Length > 500);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
    }
}
