namespace ExamFlow.Application.DTOs.Student;

public class CreateStudentErrorReportRequestDto
{
    public long? ExamId { get; set; }
    public long? QuestionId { get; set; }
    public string ReportScope { get; set; } = "EXAM_CONTENT";
    public string Category { get; set; } = "OTHER";
    public string Description { get; set; } = null!;
}
