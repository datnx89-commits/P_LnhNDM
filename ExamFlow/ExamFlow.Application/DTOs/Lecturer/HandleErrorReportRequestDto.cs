namespace ExamFlow.Application.DTOs.Lecturer;

public class HandleErrorReportRequestDto
{
    public string Status { get; set; } = "RESOLVED";

    public string? HandlerNote { get; set; }
}
