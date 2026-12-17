namespace ExamFlow.Application.DTOs.Lecturer;

public class LecturerExamDetailDto
{
    public long Id { get; set; }

    public long FolderId { get; set; }

    public string FolderPath { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string MaterialType { get; set; } = string.Empty;

    public string? RawSourceText { get; set; }

    public string DefaultPaperSize { get; set; } = string.Empty;

    public long? HeaderTemplateId { get; set; }

    public long? PrintLayoutPresetId { get; set; }

    public string Visibility { get; set; } = string.Empty;

    public string AnswerVisibility { get; set; } = string.Empty;

    public bool HasAnswerKey { get; set; }

    public bool IsModeratedHidden { get; set; }

    public string? ModerationReason { get; set; }

    public int QuestionCount { get; set; }

    public string? ShareSlug { get; set; }

    public int PdfDownloadCount { get; set; }

    public int OnlineAttemptCount { get; set; }

    public DateTime UpdatedAt { get; set; }

    public List<LecturerExamQuestionDto> Questions { get; set; } = new();
}
