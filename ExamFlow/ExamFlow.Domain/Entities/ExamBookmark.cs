using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class ExamBookmark
{
    public long Id { get; set; }

    public long StudentId { get; set; }

    public long ExamId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Exam Exam { get; set; } = null!;

    public virtual User Student { get; set; } = null!;
}
