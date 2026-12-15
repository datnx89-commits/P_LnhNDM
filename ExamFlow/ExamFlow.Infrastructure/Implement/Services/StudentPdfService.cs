using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IServices;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ExamFlow.Infrastructure.Implement.Services;

public sealed class StudentPdfService : IStudentPdfService
{
    public byte[] GenerateResult(StudentAttemptDetailDto detail, IReadOnlyList<StudentQuestionDto> questions,
        StudentAnswerKeyDto? answerKey)
    {
        var answers = detail.Answers.ToDictionary(a => a.QuestionId);
        var questionMap = questions.ToDictionary(q => q.Id);
        var keys = answerKey?.Answers.ToDictionary(a => a.QuestionId);
        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(20, Unit.Millimetre);
            page.DefaultTextStyle(style => style.FontFamily("Lato").FontSize(11));
            page.Header().Text($"Kết quả: {detail.Attempt.ExamTitle}").Bold().FontSize(16);
            page.Content().PaddingTop(12).Column(column =>
            {
                var score = detail.Attempt.ScorePercentage is decimal value ? $"{value}%" : "Chưa chấm";
                column.Item().Text($"Lượt #{detail.Attempt.AttemptId} · Điểm: {score}");
                foreach (var (id, index) in detail.QuestionOrder.Select((id, index) => (id, index)))
                {
                    if (!questionMap.TryGetValue(id, out var question)) continue;
                    answers.TryGetValue(id, out var answer);
                    StudentAnswerKeyItemDto? key = null;
                    if (keys is not null) keys.TryGetValue(id, out key);
                    column.Item().PaddingTop(10).Text($"Câu {index + 1}: {question.Content}").Bold();
                    foreach (var option in question.Options)
                    {
                        var selected = answer?.SelectedOptionIds.Contains(option.Id) == true ? "[Đã chọn] " : "";
                        var correct = key?.CorrectOptionIds.Contains(option.Id) == true ? "[Đúng] " : "";
                        column.Item().PaddingLeft(12).Text($"{selected}{correct}{option.Label}. {option.Content}");
                    }
                    if (key?.Explanation is { Length: > 0 } explanation)
                        column.Item().PaddingLeft(12).Text($"Giải thích: {explanation}");
                }
            });
            page.Footer().AlignCenter().Text(text => { text.Span("Trang "); text.CurrentPageNumber(); });
        })).GeneratePdf();
    }

    static StudentPdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Generate(string title, string paperSize, IReadOnlyList<StudentQuestionDto> questions)
    {
        var size = paperSize switch
        {
            "A4" => PageSizes.A4,
            "A5" => PageSizes.A5,
            "B5" => PageSizes.B5,
            _ => throw new ArgumentOutOfRangeException(nameof(paperSize))
        };

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(size);
                page.Margin(20, Unit.Millimetre);
                page.DefaultTextStyle(style => style.FontFamily("Lato").FontSize(11));
                page.Header().Text(title).Bold().FontSize(16);
                page.Content().PaddingTop(12).Column(column =>
                {
                    foreach (var question in questions)
                    {
                        column.Item().PaddingBottom(8).Column(item =>
                        {
                            item.Item().Text($"Câu {question.Order} (Mã câu: {question.Id}): {question.Content}").Bold();
                            foreach (var option in question.Options)
                                item.Item().PaddingLeft(12).Text($"{option.Label}. {option.Content} (Mã lựa chọn: {option.Id})");
                        });
                    }
                });
                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Trang ");
                    text.CurrentPageNumber();
                });
            });
        }).GeneratePdf();
    }
}
