using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class ExamErrorReport
{
    public long Id { get; set; }

    public long ReporterId { get; set; }

    public long? ExamId { get; set; }

    public long? QuestionId { get; set; }

    public string ReportScope { get; set; } = null!;

    public string Category { get; set; } = null!;

    public string Description { get; set; } = null!;

    public string Status { get; set; } = null!;

    public long? HandlerId { get; set; }

    public string? HandlerNote { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual Exam? Exam { get; set; }

    public virtual User? Handler { get; set; }

    public virtual ExamQuestion? Question { get; set; }

    public virtual User Reporter { get; set; } = null!;
}
