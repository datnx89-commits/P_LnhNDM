namespace ExamFlow.Application.DTOs.Admin;

public class AdminErrorReportDto
{
    public long Id { get; set; }

    public long ReporterId { get; set; }

    public string ReporterName { get; set; } = string.Empty;

    public long? ExamId { get; set; }

    public long? QuestionId { get; set; }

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

public class AdminReportExamReviewDto
{
    public long Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string MaterialType { get; set; } = string.Empty;

    public string? RawSourceText { get; set; }

    public string Visibility { get; set; } = string.Empty;

    public bool IsModeratedHidden { get; set; }

    public string? ModerationReason { get; set; }

    public string AnswerVisibility { get; set; } = string.Empty;

    public bool HasAnswerKey { get; set; }

    public List<AdminReportExamQuestionDto> Questions { get; set; } = new();
}

public class AdminReportExamQuestionDto
{
    public long Id { get; set; }

    public int QuestionOrder { get; set; }

    public string QuestionType { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string? Explanation { get; set; }

    public List<AdminReportExamOptionDto> Options { get; set; } = new();
}

public class AdminReportExamOptionDto
{
    public string OptionLabel { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }
}
