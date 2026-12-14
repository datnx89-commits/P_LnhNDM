namespace ExamFlow.Application.DTOs.Lecturer;

public class ExportExamPdfRequestDto
{
    public string PaperSize { get; set; } = "A4";

    public long? HeaderTemplateId { get; set; }

    public long? PrintLayoutPresetId { get; set; }

    public bool ShuffleQuestions { get; set; }

    public bool ShuffleOptions { get; set; }

    public int VariantCount { get; set; } = 1;

    public bool IncludeAnswerKey { get; set; } = true;

    public bool QrEnabled { get; set; }
}
