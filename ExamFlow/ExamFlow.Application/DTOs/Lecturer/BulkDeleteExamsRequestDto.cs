namespace ExamFlow.Application.DTOs.Lecturer;

public class BulkDeleteExamsRequestDto
{
    public List<long> ExamIds { get; set; } = new();
}
