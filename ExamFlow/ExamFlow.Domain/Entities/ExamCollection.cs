using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class ExamCollection
{
    public long Id { get; set; }

    public long OwnerId { get; set; }

    public long? SubjectId { get; set; }

    public long? GradeLevelId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public string Visibility { get; set; } = null!;

    public string? ShareSlug { get; set; }

    public DateTime? DeletedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<ExamCollectionItem> ExamCollectionItems { get; set; } = new List<ExamCollectionItem>();

    public virtual GradeLevel? GradeLevel { get; set; }

    public virtual User Owner { get; set; } = null!;

    public virtual Subject? Subject { get; set; }
}
