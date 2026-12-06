using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class VPublicLibraryExam
{
    public long ExamId { get; set; }

    public string Title { get; set; } = null!;

    public string MaterialType { get; set; } = null!;

    public string DefaultPaperSize { get; set; } = null!;

    public string AnswerVisibility { get; set; } = null!;

    public bool HasAnswerKey { get; set; }

    public int QuestionCount { get; set; }

    public string? ShareSlug { get; set; }

    public int PdfDownloadCount { get; set; }

    public int OnlineAttemptCount { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public long LecturerId { get; set; }

    public string LecturerName { get; set; } = null!;

    public long SubjectId { get; set; }

    public string SubjectName { get; set; } = null!;

    public long? GradeLevelId { get; set; }

    public string? GradeLevelName { get; set; }
}
