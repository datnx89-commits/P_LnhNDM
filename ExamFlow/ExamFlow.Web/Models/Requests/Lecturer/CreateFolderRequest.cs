namespace ExamFlow.Web.Models.Requests.Lecturer;

public class CreateFolderRequest
{
    public int? ParentId { get; set; }
    public int? SubjectId { get; set; }
    public int? GradeLevelId { get; set; }
    public string? Name { get; set; }
    public int SortOrder { get; set; }
}
