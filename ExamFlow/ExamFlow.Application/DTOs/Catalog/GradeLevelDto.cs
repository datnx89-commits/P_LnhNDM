namespace ExamFlow.Application.DTOs.Catalog;

public class GradeLevelDto
{
    public long Id { get; set; }
    public string Name { get; set; } = null!;
    public int SortOrder { get; set; }
}
