namespace ExamFlow.Application.DTOs.Lecturer;

public class BulkMoveExamsRequestDto
{
    public List<long> ExamIds { get; set; } = new();

    public long TargetFolderId { get; set; }
}
