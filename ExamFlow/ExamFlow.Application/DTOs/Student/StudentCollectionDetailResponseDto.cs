namespace ExamFlow.Application.DTOs.Student;

public class StudentCollectionDetailResponseDto : StudentCollectionSummaryResponseDto
{
    public List<StudentLibraryExamSummaryResponseDto> Exams { get; set; } = new();
}
