using System.ComponentModel.DataAnnotations;

namespace ExamFlow.Application.DTOs.Student;

public sealed class CreateStudentErrorReportDto
{
    [Required]
    public string ReportScope { get; set; } = string.Empty;

    [Required]
    public string Category { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;

    public long? ExamId { get; set; }

    public long? QuestionId { get; set; }
}

public sealed record StudentErrorReportDto(
    long Id, long? ExamId, long? QuestionId, string ReportScope,
    string Category, string Description, string Status, DateTime CreatedAt,
    string? HandlerNote = null, string? ExamTitle = null);
