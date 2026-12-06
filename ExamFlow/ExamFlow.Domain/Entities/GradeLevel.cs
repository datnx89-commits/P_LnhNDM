using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class GradeLevel
{
    public long Id { get; set; }

    public string Name { get; set; } = null!;

    public int SortOrder { get; set; }

    public bool IsHidden { get; set; }

    public long CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual User CreatedByNavigation { get; set; } = null!;

    public virtual ICollection<ExamCollection> ExamCollections { get; set; } = new List<ExamCollection>();

    public virtual ICollection<Folder> Folders { get; set; } = new List<Folder>();
}
