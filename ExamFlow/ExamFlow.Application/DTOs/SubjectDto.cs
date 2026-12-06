namespace ExamFlow.Application.DTOs;

public class SubjectDto
{
    public long Id { get; set; }
    public string? Code { get; set; }
    public string Name { get; set; } = null!;
    public bool IsHidden { get; set; }
}
