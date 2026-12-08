namespace ExamFlow.Application.DTOs.Student;

public class PublicExamFilterRequest
{
    public long? SubjectId { get; set; }
    public long? GradeLevelId { get; set; }
    public long? FolderId { get; set; }
    public string? Keyword { get; set; }
    public string? LecturerName { get; set; }
    public string? AnswerVisibility { get; set; }
    public string? MaterialType { get; set; }
    public string? SortBy { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class PagedResultDto<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
}

public class GradeLevelDto
{
    public long Id { get; set; }
    public string Name { get; set; } = null!;
    public int SortOrder { get; set; }
}

public class StudentFolderDto
{
    public long Id { get; set; }
    public string Name { get; set; } = null!;
    public long? SubjectId { get; set; }
    public long? GradeLevelId { get; set; }
    public long? ParentId { get; set; }
}

public class PublicExamSummaryDto
{
    public long ExamId { get; set; }
    public string Title { get; set; } = null!;
    public string MaterialType { get; set; } = null!;
    public string DefaultPaperSize { get; set; } = null!;
    public string AnswerVisibility { get; set; } = null!;
    public bool HasAnswerKey { get; set; }
    public int QuestionCount { get; set; }
    public string? ShareSlug { get; set; }
    public int PdfDownloadCount { get; set; }
    public int OnlineAttemptCount { get; set; }
    public long LecturerId { get; set; }
    public string LecturerName { get; set; } = null!;
    public long SubjectId { get; set; }
    public string SubjectName { get; set; } = null!;
    public long? GradeLevelId { get; set; }
    public string? GradeLevelName { get; set; }
    public long FolderId { get; set; }
    public string FolderName { get; set; } = null!;
    public bool IsBookmarked { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class PublicQuestionOptionDto
{
    public long Id { get; set; }
    public byte OptionOrder { get; set; }
    public string OptionLabel { get; set; } = null!;
    public string Content { get; set; } = null!;
}

public class PublicExamQuestionDto
{
    public long Id { get; set; }
    public int QuestionOrder { get; set; }
    public string QuestionType { get; set; } = null!;
    public string Content { get; set; } = null!;
    public List<PublicQuestionOptionDto> Options { get; set; } = new();
}

public class PublicExamDetailDto : PublicExamSummaryDto
{
    public List<PublicExamQuestionDto> Questions { get; set; } = new();
}

public class CreateErrorReportRequest
{
    public long ExamId { get; set; }
    public long? QuestionId { get; set; }
    public string Category { get; set; } = "DISPLAY_ERROR";
    public string Description { get; set; } = null!;
}

public class ErrorReportResultDto
{
    public long Id { get; set; }
    public long? ExamId { get; set; }
    public long? QuestionId { get; set; }
    public string ReportScope { get; set; } = null!;
    public string Category { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}

public class ErrorReportSubmissionResult
{
    public bool Success { get; set; }
    public int StatusCode { get; set; } = 200;
    public string? ErrorMessage { get; set; }
    public ErrorReportResultDto? Report { get; set; }
}
