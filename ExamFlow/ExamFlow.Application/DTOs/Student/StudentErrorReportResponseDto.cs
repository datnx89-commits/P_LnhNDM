namespace ExamFlow.Application.DTOs.Student;

public class StudentErrorReportResponseDto
{
    public long Id { get; set; }
    public long? ExamId { get; set; }
    public string? ExamTitle { get; set; }
    public long? QuestionId { get; set; }
    public int? QuestionOrder { get; set; }
    public string ReportScope { get; set; } = null!;
    public string Category { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string Status { get; set; } = null!;
    public string? HandlerNote { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
