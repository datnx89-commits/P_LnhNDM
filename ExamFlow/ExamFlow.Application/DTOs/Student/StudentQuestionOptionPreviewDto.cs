namespace ExamFlow.Application.DTOs.Student;

public class StudentQuestionOptionPreviewDto
{
    public long Id { get; set; }
    public byte OptionOrder { get; set; }
    public string Label { get; set; } = null!;
    public string Content { get; set; } = null!;
}
