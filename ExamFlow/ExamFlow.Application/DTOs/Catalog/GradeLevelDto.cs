namespace ExamFlow.Application.DTOs.Catalog;

public class GradeLevelDto
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}
