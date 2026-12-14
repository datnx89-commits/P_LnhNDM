namespace ExamFlow.Application.DTOs.Lecturer;

public class ExamAuthoringResponseDto
{
    public long Id { get; set; }

    public long FolderId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string MaterialType { get; set; } = string.Empty;

    public string? RawSourceText { get; set; }

    public string SourceFileType { get; set; } = "TEXT";

    public string DefaultPaperSize { get; set; } = "A4";

    public long? HeaderTemplateId { get; set; }

    public long? PrintLayoutPresetId { get; set; }

    public string Visibility { get; set; } = "PRIVATE";

    public string AnswerVisibility { get; set; } = "NONE";

    public bool HasAnswerKey { get; set; }

    public int QuestionCount { get; set; }

    public string? ShareSlug { get; set; }

    public bool QrEnabledOnPrint { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public List<ParsedQuestionDto> Questions { get; set; } = new();
}
