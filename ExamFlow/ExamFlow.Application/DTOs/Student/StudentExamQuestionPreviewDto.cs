namespace ExamFlow.Application.DTOs.Student;

public class StudentExamQuestionPreviewDto
{
    public long Id { get; set; }
    public int Number { get; set; }
    public string QuestionType { get; set; } = null!;
    public string Content { get; set; } = null!;
    public List<StudentQuestionOptionPreviewDto> Options { get; set; } = new();
}
