namespace ExamFlow.Application.DTOs.Lecturer;

public class SaveHeaderTemplateRequestDto
{
    public string Name { get; set; } = string.Empty;

    public string? SchoolName { get; set; }

    public string? DepartmentName { get; set; }

    public string? SubjectLabel { get; set; }

    public bool ShowStudentFields { get; set; } = true;

    public string? CustomNote { get; set; }

    public bool IsDefault { get; set; }
}
