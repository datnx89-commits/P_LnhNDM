namespace ExamFlow.Web.Models.Responses.Lecturer;

public class FolderDto
{
    public int Id { get; set; }
    public int? ParentId { get; set; }
    public int Level { get; set; }
    public int? SubjectId { get; set; }
    public int? GradeLevelId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public DateTime? DeletedAt { get; set; }
}
