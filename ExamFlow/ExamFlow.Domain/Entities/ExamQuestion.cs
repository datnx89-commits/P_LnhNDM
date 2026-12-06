using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class ExamQuestion
{
    public long Id { get; set; }

    public long ExamId { get; set; }

    public int QuestionOrder { get; set; }

    public string QuestionType { get; set; } = null!;

    public string Content { get; set; } = null!;

    public string? Explanation { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<AttemptAnswer> AttemptAnswers { get; set; } = new List<AttemptAnswer>();

    public virtual Exam Exam { get; set; } = null!;

    public virtual ICollection<ExamErrorReport> ExamErrorReports { get; set; } = new List<ExamErrorReport>();

    public virtual ICollection<QuestionOption> QuestionOptions { get; set; } = new List<QuestionOption>();
}
