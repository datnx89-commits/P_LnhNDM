namespace ExamFlow.Application.DTOs.Student;

public class StudentErrorReportSubmitResultDto
{
    public bool Success { get; set; }
    public int StatusCode { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorTitle { get; set; }
    public string? ErrorDetail { get; set; }
    public StudentErrorReportResponseDto? Report { get; set; }
}
