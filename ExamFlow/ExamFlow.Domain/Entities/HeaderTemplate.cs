using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class HeaderTemplate
{
    public long Id { get; set; }

    public long OwnerId { get; set; }

    public string Name { get; set; } = null!;

    public string? SchoolName { get; set; }

    public string? DepartmentName { get; set; }

    public string? SubjectLabel { get; set; }

    public bool ShowStudentFields { get; set; }

    public string? CustomNote { get; set; }

    public bool IsDefault { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<Exam> Exams { get; set; } = new List<Exam>();

    public virtual User Owner { get; set; } = null!;
}
