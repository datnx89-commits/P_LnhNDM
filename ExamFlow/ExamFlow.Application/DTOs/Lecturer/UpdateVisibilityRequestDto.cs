namespace ExamFlow.Application.DTOs.Lecturer;

public class UpdateVisibilityRequestDto
{
    public string Visibility { get; set; } = "PRIVATE";

    public string AnswerVisibility { get; set; } = "NONE";
}
