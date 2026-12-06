using System;
using System.Collections.Generic;

namespace ExamFlow.Domain.Entities;

public partial class User
{
    public long Id { get; set; }

    public string Email { get; set; } = null!;

    public string? PasswordHash { get; set; }

    public string FullName { get; set; } = null!;

    public string? AvatarUrl { get; set; }

    public string? Phone { get; set; }

    public string Role { get; set; } = null!;

    public string Status { get; set; } = null!;

    public int TokenVersion { get; set; }

    public DateTime? EmailVerifiedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    public virtual ICollection<ExamAttempt> ExamAttempts { get; set; } = new List<ExamAttempt>();

    public virtual ICollection<ExamBookmark> ExamBookmarks { get; set; } = new List<ExamBookmark>();

    public virtual ICollection<ExamCollection> ExamCollections { get; set; } = new List<ExamCollection>();

    public virtual ICollection<ExamErrorReport> ExamErrorReportHandlers { get; set; } = new List<ExamErrorReport>();

    public virtual ICollection<ExamErrorReport> ExamErrorReportReporters { get; set; } = new List<ExamErrorReport>();

    public virtual ICollection<Exam> ExamModeratedByNavigations { get; set; } = new List<Exam>();

    public virtual ICollection<Exam> ExamOwners { get; set; } = new List<Exam>();

    public virtual ICollection<Folder> Folders { get; set; } = new List<Folder>();

    public virtual ICollection<GradeLevel> GradeLevels { get; set; } = new List<GradeLevel>();

    public virtual ICollection<HeaderTemplate> HeaderTemplates { get; set; } = new List<HeaderTemplate>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<PrintLayoutPreset> PrintLayoutPresets { get; set; } = new List<PrintLayoutPreset>();

    public virtual ICollection<Subject> Subjects { get; set; } = new List<Subject>();

    public virtual ICollection<UserOauthAccount> UserOauthAccounts { get; set; } = new List<UserOauthAccount>();

    public virtual ICollection<UserSession> UserSessions { get; set; } = new List<UserSession>();

    public virtual ICollection<VerificationToken> VerificationTokens { get; set; } = new List<VerificationToken>();
}
