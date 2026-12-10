namespace ExamFlow.Web.Models.Responses.Lecturer;

public class TrashResponseDto
{
    public List<FolderDto> Folders { get; set; } = new();
    public List<ExamSummaryDto> Exams { get; set; } = new();
}
