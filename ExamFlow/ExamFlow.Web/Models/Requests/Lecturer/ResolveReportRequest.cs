namespace ExamFlow.Web.Models.Requests.Lecturer;

public class ResolveReportRequest
{
    public string Status { get; set; } = string.Empty;
    public string? HandlerNote { get; set; }
}
