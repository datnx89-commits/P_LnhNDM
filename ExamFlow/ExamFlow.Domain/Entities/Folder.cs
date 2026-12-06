using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class Folder
{
    public long Id { get; set; }

    public long OwnerId { get; set; }

    public long? ParentId { get; set; }

    public byte Level { get; set; }

    public long? SubjectId { get; set; }

    public long? GradeLevelId { get; set; }

    public string Name { get; set; } = null!;

    public int SortOrder { get; set; }

    public DateTime? DeletedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<Exam> Exams { get; set; } = new List<Exam>();

    public virtual GradeLevel? GradeLevel { get; set; }

    public virtual ICollection<Folder> InverseParent { get; set; } = new List<Folder>();

    public virtual User Owner { get; set; } = null!;

    public virtual Folder? Parent { get; set; }

    public virtual Subject? Subject { get; set; }
}
