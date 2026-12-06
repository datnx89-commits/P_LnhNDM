using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class Exam
{
    public long Id { get; set; }

    public long OwnerId { get; set; }

    public long FolderId { get; set; }

    public long? ClonedFromExamId { get; set; }

    public long? HeaderTemplateId { get; set; }

    public long? PrintLayoutPresetId { get; set; }

    public string Title { get; set; } = null!;

    public string MaterialType { get; set; } = null!;

    public string? RawSourceText { get; set; }

    public string SourceFileType { get; set; } = null!;

    public string DefaultPaperSize { get; set; } = null!;

    public string Visibility { get; set; } = null!;

    public string AnswerVisibility { get; set; } = null!;

    public bool HasAnswerKey { get; set; }

    public int QuestionCount { get; set; }

    public string? ShareSlug { get; set; }

    public bool QrEnabledOnPrint { get; set; }

    public bool IsModeratedHidden { get; set; }

    public string? ModerationReason { get; set; }

    public long? ModeratedBy { get; set; }

    public DateTime? ModeratedAt { get; set; }

    public int PdfDownloadCount { get; set; }

    public int OnlineAttemptCount { get; set; }

    public DateTime? DeletedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual Exam? ClonedFromExam { get; set; }

    public virtual ICollection<ExamAttempt> ExamAttempts { get; set; } = new List<ExamAttempt>();

    public virtual ICollection<ExamBookmark> ExamBookmarks { get; set; } = new List<ExamBookmark>();

    public virtual ICollection<ExamCollectionItem> ExamCollectionItems { get; set; } = new List<ExamCollectionItem>();

    public virtual ICollection<ExamErrorReport> ExamErrorReports { get; set; } = new List<ExamErrorReport>();

    public virtual ICollection<ExamQuestion> ExamQuestions { get; set; } = new List<ExamQuestion>();

    public virtual Folder Folder { get; set; } = null!;

    public virtual HeaderTemplate? HeaderTemplate { get; set; }

    public virtual ICollection<Exam> InverseClonedFromExam { get; set; } = new List<Exam>();

    public virtual User? ModeratedByNavigation { get; set; }

    public virtual User Owner { get; set; } = null!;

    public virtual PrintLayoutPreset? PrintLayoutPreset { get; set; }
}
