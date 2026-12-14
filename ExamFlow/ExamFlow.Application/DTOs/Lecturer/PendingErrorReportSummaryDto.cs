namespace ExamFlow.Application.DTOs.Lecturer;

public class PendingErrorReportSummaryDto
{
    public long Id { get; set; }

    public long? ExamId { get; set; }

    public string ExamTitle { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
