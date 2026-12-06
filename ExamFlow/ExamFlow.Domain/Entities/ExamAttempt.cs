using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class ExamAttempt
{
    public long Id { get; set; }

    public long StudentId { get; set; }

    public long ExamId { get; set; }

    public string AttemptMode { get; set; } = null!;

    public bool IsShuffled { get; set; }

    public string? QuestionOrderSnapshot { get; set; }

    public string Status { get; set; } = null!;

    public int TotalQuestions { get; set; }

    public int? CorrectCount { get; set; }

    public decimal? ScorePercentage { get; set; }

    public DateTime StartedAt { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public virtual ICollection<AttemptAnswer> AttemptAnswers { get; set; } = new List<AttemptAnswer>();

    public virtual Exam Exam { get; set; } = null!;

    public virtual User Student { get; set; } = null!;
}
