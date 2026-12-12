namespace ExamFlow.Application.DTOs.Admin;

public class AdminErrorReportDto
{
    public long Id { get; set; }

    public long ReporterId { get; set; }

    public string ReporterName { get; set; } = string.Empty;

    public long? ExamId { get; set; }

    public string? ExamTitle { get; set; }

    public string ReportScope { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public long? HandlerId { get; set; }

    public string? HandlerName { get; set; }

    public string? HandlerNote { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}

public class AdminErrorReportQueryDto
{
    public string? Status { get; set; }

    public string? Category { get; set; }

    public string? Q { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;

    public string? Sort { get; set; } = "-createdAt";
}

public class AdminResolveErrorReportRequestDto
{
    public string Status { get; set; } = string.Empty;

    public string HandlerNote { get; set; } = string.Empty;
}
