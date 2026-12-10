namespace ExamFlow.Application.DTOs.Student;

public class StudentLibraryExamFilterRequestDto
{
    public long? SubjectId { get; set; }
    public long? GradeLevelId { get; set; }
    public bool? HasAnswerKey { get; set; }
    public string? Q { get; set; }
    public string? LecturerName { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Sort { get; set; } = "-createdAt";
}
