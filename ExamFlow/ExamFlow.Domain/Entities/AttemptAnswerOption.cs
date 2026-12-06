using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class AttemptAnswerOption
{
    public long Id { get; set; }

    public long AttemptAnswerId { get; set; }

    public long SelectedOptionId { get; set; }

    public virtual AttemptAnswer AttemptAnswer { get; set; } = null!;

    public virtual QuestionOption SelectedOption { get; set; } = null!;
}
