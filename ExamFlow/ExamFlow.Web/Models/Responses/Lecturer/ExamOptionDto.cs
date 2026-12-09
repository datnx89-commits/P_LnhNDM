namespace ExamFlow.Web.Models.Responses.Lecturer;

public class ExamOptionDto
{
    public int Id { get; set; }
    public int OptionOrder { get; set; }
    public string OptionLabel { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}
