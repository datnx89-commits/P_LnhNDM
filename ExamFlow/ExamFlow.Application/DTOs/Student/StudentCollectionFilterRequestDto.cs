namespace ExamFlow.Application.DTOs.Student;

public class StudentCollectionFilterRequestDto
{
    public long? SubjectId { get; set; }
    public long? GradeLevelId { get; set; }
    public string? Q { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
