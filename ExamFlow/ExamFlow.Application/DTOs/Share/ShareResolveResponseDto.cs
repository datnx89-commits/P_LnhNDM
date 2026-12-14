namespace ExamFlow.Application.DTOs.Share;

public class ShareResolveResponseDto
{
    public string ResourceType { get; set; } = "EXAM";

    public string ShareSlug { get; set; } = string.Empty;

    public long ResourceId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? SubjectName { get; set; }

    public string? GradeLevelName { get; set; }

    public string LecturerName { get; set; } = string.Empty;

    public string? AnswerVisibility { get; set; }

    public bool HasAnswerKey { get; set; }

    public int QuestionCount { get; set; }

    public List<SharedCollectionExamItemDto> Exams { get; set; } = new();
}
