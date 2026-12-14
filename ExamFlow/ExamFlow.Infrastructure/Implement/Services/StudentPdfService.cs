using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IServices;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ExamFlow.Infrastructure.Implement.Services;

public sealed class StudentPdfService : IStudentPdfService
{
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
