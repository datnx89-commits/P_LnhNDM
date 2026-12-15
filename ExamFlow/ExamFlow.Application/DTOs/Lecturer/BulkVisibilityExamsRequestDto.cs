namespace ExamFlow.Application.DTOs.Lecturer;

public class BulkVisibilityExamsRequestDto
{
    public List<long> ExamIds { get; set; } = new();

    public string Visibility { get; set; } = "PRIVATE";

    public string AnswerVisibility { get; set; } = "NONE";
}
