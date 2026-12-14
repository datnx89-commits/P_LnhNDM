namespace ExamFlow.Application.DTOs.Lecturer;

public class ExportAnswerSheetPdfRequestDto
{
    public int QuestionCount { get; set; } = 40;

    public string PaperSize { get; set; } = "A4";

    public long? HeaderTemplateId { get; set; }

    public bool ShowIdBoxes { get; set; } = true;
}
