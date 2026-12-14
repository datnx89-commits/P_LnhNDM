namespace ExamFlow.Application.DTOs.Admin;

public class AdminAuditLogDto
{
    public long Id { get; set; }

    public long ActorId { get; set; }

    public string ActorName { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public string TargetType { get; set; } = string.Empty;

    public long TargetId { get; set; }

    public string? DetailsJson { get; set; }

    public string? IpAddress { get; set; }

    public DateTime CreatedAt { get; set; }
}

public class AdminAuditLogQueryDto
{
    public long? ActorId { get; set; }

    public string? Action { get; set; }

    public string? TargetType { get; set; }

    public string? Q { get; set; }

    public DateTime? From { get; set; }

    public DateTime? To { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;

    public string? Sort { get; set; } = "-createdAt";
}

public class AdminAuditLogMetaDto
{
    public List<string> Actions { get; set; } = new();

    public List<string> TargetTypes { get; set; } = new();
}
