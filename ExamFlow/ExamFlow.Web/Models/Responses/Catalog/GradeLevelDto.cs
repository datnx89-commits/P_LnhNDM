namespace ExamFlow.Web.Models.Responses.Catalog;

public class GradeLevelDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsHidden { get; set; }
    public int SortOrder { get; set; }
}
