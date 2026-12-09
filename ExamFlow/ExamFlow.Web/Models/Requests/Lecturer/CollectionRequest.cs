namespace ExamFlow.Web.Models.Requests.Lecturer;

public class CollectionRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Visibility { get; set; } = string.Empty;
    public List<int>? ExamIds { get; set; }
}
