namespace ExamFlow.Application.DTOs.Lecturer;

public class SaveCollectionRequestDto
{
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public long? SubjectId { get; set; }

    public long? GradeLevelId { get; set; }

    public string Visibility { get; set; } = "PRIVATE";

    public List<long> ExamIds { get; set; } = new();
}
