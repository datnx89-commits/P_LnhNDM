namespace ExamFlow.Web.Models.Responses.Admin;

public class AuditLogDto
{
    public int Id { get; set; }
    public int ActorId { get; set; }
    public string ActorEmail { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
