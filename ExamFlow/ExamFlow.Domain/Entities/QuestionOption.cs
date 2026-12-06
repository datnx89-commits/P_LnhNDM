using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class QuestionOption
{
    public long Id { get; set; }

    public long QuestionId { get; set; }

    public byte OptionOrder { get; set; }

    public string OptionLabel { get; set; } = null!;

    public string Content { get; set; } = null!;

    public bool IsCorrect { get; set; }

    public virtual ICollection<AttemptAnswerOption> AttemptAnswerOptions { get; set; } = new List<AttemptAnswerOption>();

    public virtual ExamQuestion Question { get; set; } = null!;
}
