using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class ExamCollectionItem
{
    public long Id { get; set; }

    public long CollectionId { get; set; }

    public long ExamId { get; set; }

    public int ItemOrder { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ExamCollection Collection { get; set; } = null!;

    public virtual Exam Exam { get; set; } = null!;
}
