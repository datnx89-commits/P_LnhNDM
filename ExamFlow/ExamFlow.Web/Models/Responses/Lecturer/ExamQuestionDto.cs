namespace ExamFlow.Web.Models.Responses.Lecturer;

public class ExamQuestionDto
{
    public int Id { get; set; }
    public int QuestionOrder { get; set; }
    public string QuestionType { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Explanation { get; set; }
    public List<ExamOptionDto> Options { get; set; } = new();
}
