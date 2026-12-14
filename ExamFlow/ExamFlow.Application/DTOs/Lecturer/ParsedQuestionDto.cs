namespace ExamFlow.Application.DTOs.Lecturer;

public class ParsedQuestionDto
{
    public int QuestionOrder { get; set; }

    public string QuestionType { get; set; } = "SINGLE_CHOICE";

    public string Content { get; set; } = string.Empty;

    public string? Explanation { get; set; }

    public List<ParsedOptionDto> Options { get; set; } = new();
}
