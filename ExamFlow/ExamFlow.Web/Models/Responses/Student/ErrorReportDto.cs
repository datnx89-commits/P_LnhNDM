namespace ExamFlow.Web.Models.Responses.Student;

public class ErrorReportDto
{
    public int Id { get; set; }
    public int ExamId { get; set; }
    public int? QuestionId { get; set; }
    public int ReporterId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? HandlerNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}
