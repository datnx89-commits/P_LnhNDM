namespace ExamFlow.Web.Models.Responses.Lecturer;

public class HeaderTemplateDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string SchoolName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public string SubjectLabel { get; set; } = string.Empty;
    public bool ShowStudentFields { get; set; }
    public string? CustomNote { get; set; }
    public bool IsDefault { get; set; }
}
