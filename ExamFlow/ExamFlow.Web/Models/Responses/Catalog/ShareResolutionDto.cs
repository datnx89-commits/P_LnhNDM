namespace ExamFlow.Web.Models.Responses.Catalog;

public class ShareResolutionDto
{
    public string ResourceType { get; set; } = string.Empty;
    public int? ExamId { get; set; }
    public int? CollectionId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? SubjectName { get; set; }
    public string? GradeLevelName { get; set; }
    public string? PaperSize { get; set; }
    public int? DurationMinutes { get; set; }
    public int? QuestionCount { get; set; }
    public string ShareSlug { get; set; } = string.Empty;
}
