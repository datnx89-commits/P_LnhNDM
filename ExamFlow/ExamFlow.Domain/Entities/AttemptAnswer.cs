using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class AttemptAnswer
{
    public long Id { get; set; }

    public long AttemptId { get; set; }

    public long QuestionId { get; set; }

    public string? TextAnswer { get; set; }

    public bool? IsCorrect { get; set; }

    public virtual ExamAttempt Attempt { get; set; } = null!;

    public virtual ICollection<AttemptAnswerOption> AttemptAnswerOptions { get; set; } = new List<AttemptAnswerOption>();

    public virtual ExamQuestion Question { get; set; } = null!;
}
