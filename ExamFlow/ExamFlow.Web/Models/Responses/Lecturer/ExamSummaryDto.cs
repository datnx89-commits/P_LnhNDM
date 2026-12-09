namespace ExamFlow.Web.Models.Responses.Lecturer;

public class ExamSummaryDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int? FolderId { get; set; }
    public int? SubjectId { get; set; }
    public string? SubjectName { get; set; }
    public int? GradeLevelId { get; set; }
    public string? GradeLevelName { get; set; }
    public string MaterialType { get; set; } = string.Empty;
    public string PaperSize { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public string Visibility { get; set; } = string.Empty;
    public string ShareSlug { get; set; } = string.Empty;
    public int QuestionCount { get; set; }
    public int DownloadCount { get; set; }
    public int AttemptCount { get; set; }
    public DateTime UpdatedAt { get; set; }
}
