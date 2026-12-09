namespace ExamFlow.Web.Models.Responses.Lecturer;

public class CollectionDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Visibility { get; set; } = string.Empty;
    public string ShareSlug { get; set; } = string.Empty;
    public List<int> ExamIds { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}
