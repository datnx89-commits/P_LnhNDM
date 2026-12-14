namespace ExamFlow.Application.DTOs.Lecturer;

public class SubjectDistributionDto
{
    public string SubjectName { get; set; } = string.Empty;

    public int ExamCount { get; set; }

    public int Percentage { get; set; }
}
