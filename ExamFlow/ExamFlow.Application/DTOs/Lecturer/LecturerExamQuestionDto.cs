namespace ExamFlow.Application.DTOs.Lecturer;

public class LecturerExamQuestionDto
{
    public long Id { get; set; }

    public int QuestionOrder { get; set; }

    public string QuestionType { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public string? Explanation { get; set; }

    public List<LecturerQuestionOptionDto> Options { get; set; } = new();
}
