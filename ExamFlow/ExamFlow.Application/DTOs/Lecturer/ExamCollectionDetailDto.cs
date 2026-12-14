namespace ExamFlow.Application.DTOs.Lecturer;

public class ExamCollectionDetailDto : ExamCollectionSummaryDto
{
    public List<LecturerExamSummaryDto> Exams { get; set; } = new();
}
