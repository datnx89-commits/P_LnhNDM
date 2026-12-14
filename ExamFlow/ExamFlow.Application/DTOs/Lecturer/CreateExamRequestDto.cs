namespace ExamFlow.Application.DTOs.Lecturer;

public class CreateExamRequestDto
{
    public string Title { get; set; } = string.Empty;

    public long FolderId { get; set; }

    public string MaterialType { get; set; } = "MULTIPLE_CHOICE_EXAM";

    public string? RawSourceText { get; set; }

    public string DefaultPaperSize { get; set; } = "A4";

    public long? HeaderTemplateId { get; set; }

    public long? PrintLayoutPresetId { get; set; }

    public List<ParsedQuestionDto>? Questions { get; set; }
}
