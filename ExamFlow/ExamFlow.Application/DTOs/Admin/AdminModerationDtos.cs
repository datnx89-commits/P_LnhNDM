namespace ExamFlow.Application.DTOs.Admin;

public class AdminPublicExamDto
{
    public long Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public long LecturerId { get; set; }

    public string LecturerName { get; set; } = string.Empty;

    public long? SubjectId { get; set; }

    public string SubjectName { get; set; } = string.Empty;

    public long? GradeLevelId { get; set; }

    public string? GradeLevelName { get; set; }

    public string MaterialType { get; set; } = string.Empty;

    public string AnswerVisibility { get; set; } = string.Empty;

    public int QuestionCount { get; set; }

    public int PdfDownloadCount { get; set; }

    public int OnlineAttemptCount { get; set; }

    public bool IsModeratedHidden { get; set; }

    public bool IsPendingReview { get; set; }

    public string? ModerationReason { get; set; }

    public long? ModeratedBy { get; set; }

    public DateTime? ModeratedAt { get; set; }

    public DateTime CreatedAt { get; set; }
}

public class AdminModerationQueryDto
{
    public bool? IsModeratedHidden { get; set; }

    public string? Status { get; set; }

    public long? SubjectId { get; set; }

    public string? Q { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;

    public string? Sort { get; set; } = "-createdAt";
}

public class AdminModerateExamRequestDto
{
    public bool IsModeratedHidden { get; set; }

    public string? ModerationReason { get; set; }
}

public class AdminModerationExamReviewDto
{
    public long Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string MaterialType { get; set; } = string.Empty;

    public string? RawSourceText { get; set; }

    public string Visibility { get; set; } = string.Empty;

    public bool IsModeratedHidden { get; set; }

    public bool IsPendingReview { get; set; }

    public string? ModerationReason { get; set; }

    public string AnswerVisibility { get; set; } = string.Empty;

    public bool HasAnswerKey { get; set; }

    public List<AdminModerationQuestionDto> Questions { get; set; } = new();
}

public class AdminModerationQuestionDto
{
    public long Id { get; set; }

    public int QuestionOrder { get; set; }

    public string QuestionType { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string? Explanation { get; set; }

    public List<AdminModerationOptionDto> Options { get; set; } = new();
}

public class AdminModerationOptionDto
{
    public string OptionLabel { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public bool IsCorrect { get; set; }
}
