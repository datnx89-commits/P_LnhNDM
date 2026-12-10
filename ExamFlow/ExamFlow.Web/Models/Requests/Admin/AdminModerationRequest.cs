namespace ExamFlow.Web.Models.Requests.Admin;

public class AdminModerationRequest
{
    public string ModerationStatus { get; set; } = string.Empty;
    public string? Reason { get; set; }
}
