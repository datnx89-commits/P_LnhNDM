namespace ExamFlow.Application.DTOs.Lecturer;

public class LecturerErrorReportDto
{
    public long Id { get; set; }

    public long? ExamId { get; set; }

    public string ExamTitle { get; set; } = string.Empty;

    public long? QuestionId { get; set; }

    public string QuestionLabel { get; set; } = string.Empty;

    public string ReporterName { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string? HandlerNote { get; set; }

    public DateTime CreatedAt { get; set; }
}
