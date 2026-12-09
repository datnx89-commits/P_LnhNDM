namespace ExamFlow.Web.Models.Requests.Admin;

public class AdminResolveReportRequest
{
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
}
