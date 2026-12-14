namespace ExamFlow.Application.DTOs.Lecturer;

public class HeaderTemplateDto
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? SchoolName { get; set; }

    public string? DepartmentName { get; set; }

    public string? SubjectLabel { get; set; }

    public bool ShowStudentFields { get; set; }

    public string? CustomNote { get; set; }

    public bool IsDefault { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
