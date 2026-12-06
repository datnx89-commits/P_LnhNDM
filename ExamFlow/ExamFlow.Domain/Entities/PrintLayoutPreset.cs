using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class PrintLayoutPreset
{
    public long Id { get; set; }

    public long OwnerId { get; set; }

    public string Name { get; set; } = null!;

    public string PaperSize { get; set; } = null!;

    public byte ColumnCount { get; set; }

    public decimal FontSize { get; set; }

    public short MarginTopMm { get; set; }

    public short MarginBottomMm { get; set; }

    public short MarginLeftMm { get; set; }

    public short MarginRightMm { get; set; }

    public short AnswerSpaceLines { get; set; }

    public bool IsDefault { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<Exam> Exams { get; set; } = new List<Exam>();

    public virtual User Owner { get; set; } = null!;
}
