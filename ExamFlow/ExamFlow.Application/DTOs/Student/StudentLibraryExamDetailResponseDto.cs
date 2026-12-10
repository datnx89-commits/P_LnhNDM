namespace ExamFlow.Application.DTOs.Student;

public class StudentLibraryExamDetailResponseDto : StudentLibraryExamSummaryResponseDto
{
    public int StudentAttemptCount { get; set; }
    public List<StudentExamQuestionPreviewDto> Questions { get; set; } = new();
}
