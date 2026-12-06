using System;
using System.Collections.Generic;
using ExamFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.DbContext;

public partial class ExamFlowDbContext : Microsoft.EntityFrameworkCore.DbContext
{
    public ExamFlowDbContext(DbContextOptions<ExamFlowDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AttemptAnswer> AttemptAnswers { get; set; }

    public virtual DbSet<AttemptAnswerOption> AttemptAnswerOptions { get; set; }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<Exam> Exams { get; set; }

    public virtual DbSet<ExamAttempt> ExamAttempts { get; set; }

    public virtual DbSet<ExamBookmark> ExamBookmarks { get; set; }

    public virtual DbSet<ExamCollection> ExamCollections { get; set; }

    public virtual DbSet<ExamCollectionItem> ExamCollectionItems { get; set; }

    public virtual DbSet<ExamErrorReport> ExamErrorReports { get; set; }

    public virtual DbSet<ExamQuestion> ExamQuestions { get; set; }

    public virtual DbSet<Folder> Folders { get; set; }

    public virtual DbSet<GradeLevel> GradeLevels { get; set; }

    public virtual DbSet<HeaderTemplate> HeaderTemplates { get; set; }

    public virtual DbSet<Notification> Notifications { get; set; }

    public virtual DbSet<PrintLayoutPreset> PrintLayoutPresets { get; set; }

    public virtual DbSet<QuestionOption> QuestionOptions { get; set; }

    public virtual DbSet<Subject> Subjects { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserOauthAccount> UserOauthAccounts { get; set; }

    public virtual DbSet<UserSession> UserSessions { get; set; }

    public virtual DbSet<VPublicLibraryExam> VPublicLibraryExams { get; set; }

    public virtual DbSet<VerificationToken> VerificationTokens { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AttemptAnswer>(entity =>
        {
            entity.ToTable("attempt_answers");

            entity.HasIndex(e => new { e.AttemptId, e.QuestionId }, "UQ_attempt_answers_pair").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.AttemptId).HasColumnName("attempt_id");
            entity.Property(e => e.IsCorrect).HasColumnName("is_correct");
            entity.Property(e => e.QuestionId).HasColumnName("question_id");
            entity.Property(e => e.TextAnswer).HasColumnName("text_answer");

            entity.HasOne(d => d.Attempt).WithMany(p => p.AttemptAnswers)
                .HasForeignKey(d => d.AttemptId)
                .HasConstraintName("FK_attempt_answers_attempt");

            entity.HasOne(d => d.Question).WithMany(p => p.AttemptAnswers)
                .HasForeignKey(d => d.QuestionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_attempt_answers_question");
        });

        modelBuilder.Entity<AttemptAnswerOption>(entity =>
        {
            entity.ToTable("attempt_answer_options");

            entity.HasIndex(e => new { e.AttemptAnswerId, e.SelectedOptionId }, "UQ_attempt_answer_options_pair").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.AttemptAnswerId).HasColumnName("attempt_answer_id");
            entity.Property(e => e.SelectedOptionId).HasColumnName("selected_option_id");

            entity.HasOne(d => d.AttemptAnswer).WithMany(p => p.AttemptAnswerOptions)
                .HasForeignKey(d => d.AttemptAnswerId)
                .HasConstraintName("FK_attempt_answer_options_answer");

            entity.HasOne(d => d.SelectedOption).WithMany(p => p.AttemptAnswerOptions)
                .HasForeignKey(d => d.SelectedOptionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_attempt_answer_options_option");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_logs", tb => tb.HasTrigger("TR_audit_logs_immutable"));

            entity.HasIndex(e => new { e.CreatedAt, e.ActorId }, "IX_audit_logs_created_at").IsDescending(true, false);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Action)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("action");
            entity.Property(e => e.ActorId).HasColumnName("actor_id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.DetailsJson).HasColumnName("details_json");
            entity.Property(e => e.IpAddress)
                .HasMaxLength(45)
                .IsUnicode(false)
                .HasColumnName("ip_address");
            entity.Property(e => e.TargetId).HasColumnName("target_id");
            entity.Property(e => e.TargetType)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("target_type");

            entity.HasOne(d => d.Actor).WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.ActorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_audit_logs_actor");
        });

        modelBuilder.Entity<Exam>(entity =>
        {
            entity.ToTable("exams");

            entity.HasIndex(e => new { e.OwnerId, e.DeletedAt, e.FolderId }, "IX_exams_owner_trash");

            entity.HasIndex(e => new { e.Visibility, e.IsModeratedHidden, e.DeletedAt, e.FolderId }, "IX_exams_public_library");

            entity.HasIndex(e => e.ShareSlug, "UQ_exams_share_slug")
                .IsUnique()
                .HasFilter("([share_slug] IS NOT NULL)");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.AnswerVisibility)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("NONE")
                .HasColumnName("answer_visibility");
            entity.Property(e => e.ClonedFromExamId).HasColumnName("cloned_from_exam_id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.DefaultPaperSize)
                .HasMaxLength(15)
                .IsUnicode(false)
                .HasDefaultValue("A4")
                .HasColumnName("default_paper_size");
            entity.Property(e => e.DeletedAt)
                .HasPrecision(3)
                .HasColumnName("deleted_at");
            entity.Property(e => e.FolderId).HasColumnName("folder_id");
            entity.Property(e => e.HasAnswerKey).HasColumnName("has_answer_key");
            entity.Property(e => e.HeaderTemplateId).HasColumnName("header_template_id");
            entity.Property(e => e.IsModeratedHidden).HasColumnName("is_moderated_hidden");
            entity.Property(e => e.MaterialType)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("MULTIPLE_CHOICE_EXAM")
                .HasColumnName("material_type");
            entity.Property(e => e.ModeratedAt)
                .HasPrecision(3)
                .HasColumnName("moderated_at");
            entity.Property(e => e.ModeratedBy).HasColumnName("moderated_by");
            entity.Property(e => e.ModerationReason)
                .HasMaxLength(500)
                .HasColumnName("moderation_reason");
            entity.Property(e => e.OnlineAttemptCount).HasColumnName("online_attempt_count");
            entity.Property(e => e.OwnerId).HasColumnName("owner_id");
            entity.Property(e => e.PdfDownloadCount).HasColumnName("pdf_download_count");
            entity.Property(e => e.PrintLayoutPresetId).HasColumnName("print_layout_preset_id");
            entity.Property(e => e.QrEnabledOnPrint).HasColumnName("qr_enabled_on_print");
            entity.Property(e => e.QuestionCount).HasColumnName("question_count");
            entity.Property(e => e.RawSourceText).HasColumnName("raw_source_text");
            entity.Property(e => e.ShareSlug)
                .HasMaxLength(64)
                .IsUnicode(false)
                .HasColumnName("share_slug");
            entity.Property(e => e.SourceFileType)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasDefaultValue("TEXT")
                .HasColumnName("source_file_type");
            entity.Property(e => e.Title)
                .HasMaxLength(255)
                .HasColumnName("title");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("updated_at");
            entity.Property(e => e.Visibility)
                .HasMaxLength(15)
                .IsUnicode(false)
                .HasDefaultValue("PRIVATE")
                .HasColumnName("visibility");

            entity.HasOne(d => d.ClonedFromExam).WithMany(p => p.InverseClonedFromExam)
                .HasForeignKey(d => d.ClonedFromExamId)
                .HasConstraintName("FK_exams_cloned_from");

            entity.HasOne(d => d.Folder).WithMany(p => p.Exams)
                .HasForeignKey(d => d.FolderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_exams_folder");

            entity.HasOne(d => d.HeaderTemplate).WithMany(p => p.Exams)
                .HasForeignKey(d => d.HeaderTemplateId)
                .HasConstraintName("FK_exams_header_template");

            entity.HasOne(d => d.ModeratedByNavigation).WithMany(p => p.ExamModeratedByNavigations)
                .HasForeignKey(d => d.ModeratedBy)
                .HasConstraintName("FK_exams_moderated_by");

            entity.HasOne(d => d.Owner).WithMany(p => p.ExamOwners)
                .HasForeignKey(d => d.OwnerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_exams_owner");

            entity.HasOne(d => d.PrintLayoutPreset).WithMany(p => p.Exams)
                .HasForeignKey(d => d.PrintLayoutPresetId)
                .HasConstraintName("FK_exams_print_preset");
        });

        modelBuilder.Entity<ExamAttempt>(entity =>
        {
            entity.ToTable("exam_attempts");

            entity.HasIndex(e => new { e.StudentId, e.AttemptMode, e.Status, e.SubmittedAt }, "IX_exam_attempts_student_stats").IsDescending(false, false, false, true);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.AttemptMode)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("attempt_mode");
            entity.Property(e => e.CorrectCount).HasColumnName("correct_count");
            entity.Property(e => e.ExamId).HasColumnName("exam_id");
            entity.Property(e => e.IsShuffled).HasColumnName("is_shuffled");
            entity.Property(e => e.QuestionOrderSnapshot).HasColumnName("question_order_snapshot");
            entity.Property(e => e.ScorePercentage)
                .HasColumnType("decimal(5, 2)")
                .HasColumnName("score_percentage");
            entity.Property(e => e.StartedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("started_at");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("IN_PROGRESS")
                .HasColumnName("status");
            entity.Property(e => e.StudentId).HasColumnName("student_id");
            entity.Property(e => e.SubmittedAt)
                .HasPrecision(3)
                .HasColumnName("submitted_at");
            entity.Property(e => e.TotalQuestions).HasColumnName("total_questions");

            entity.HasOne(d => d.Exam).WithMany(p => p.ExamAttempts)
                .HasForeignKey(d => d.ExamId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_exam_attempts_exam");

            entity.HasOne(d => d.Student).WithMany(p => p.ExamAttempts)
                .HasForeignKey(d => d.StudentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_exam_attempts_student");
        });

        modelBuilder.Entity<ExamBookmark>(entity =>
        {
            entity.ToTable("exam_bookmarks");

            entity.HasIndex(e => new { e.StudentId, e.ExamId }, "UQ_exam_bookmarks_pair").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.ExamId).HasColumnName("exam_id");
            entity.Property(e => e.StudentId).HasColumnName("student_id");

            entity.HasOne(d => d.Exam).WithMany(p => p.ExamBookmarks)
                .HasForeignKey(d => d.ExamId)
                .HasConstraintName("FK_exam_bookmarks_exam");

            entity.HasOne(d => d.Student).WithMany(p => p.ExamBookmarks)
                .HasForeignKey(d => d.StudentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_exam_bookmarks_student");
        });

        modelBuilder.Entity<ExamCollection>(entity =>
        {
            entity.ToTable("exam_collections");

            entity.HasIndex(e => e.ShareSlug, "UQ_exam_collections_share_slug")
                .IsUnique()
                .HasFilter("([share_slug] IS NOT NULL)");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.DeletedAt)
                .HasPrecision(3)
                .HasColumnName("deleted_at");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.GradeLevelId).HasColumnName("grade_level_id");
            entity.Property(e => e.OwnerId).HasColumnName("owner_id");
            entity.Property(e => e.ShareSlug)
                .HasMaxLength(64)
                .IsUnicode(false)
                .HasColumnName("share_slug");
            entity.Property(e => e.SubjectId).HasColumnName("subject_id");
            entity.Property(e => e.Title)
                .HasMaxLength(255)
                .HasColumnName("title");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("updated_at");
            entity.Property(e => e.Visibility)
                .HasMaxLength(15)
                .IsUnicode(false)
                .HasDefaultValue("PRIVATE")
                .HasColumnName("visibility");

            entity.HasOne(d => d.GradeLevel).WithMany(p => p.ExamCollections)
                .HasForeignKey(d => d.GradeLevelId)
                .HasConstraintName("FK_exam_collections_grade");

            entity.HasOne(d => d.Owner).WithMany(p => p.ExamCollections)
                .HasForeignKey(d => d.OwnerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_exam_collections_owner");

            entity.HasOne(d => d.Subject).WithMany(p => p.ExamCollections)
                .HasForeignKey(d => d.SubjectId)
                .HasConstraintName("FK_exam_collections_subject");
        });

        modelBuilder.Entity<ExamCollectionItem>(entity =>
        {
            entity.ToTable("exam_collection_items");

            entity.HasIndex(e => new { e.CollectionId, e.ExamId }, "UQ_exam_collection_items_pair").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CollectionId).HasColumnName("collection_id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.ExamId).HasColumnName("exam_id");
            entity.Property(e => e.ItemOrder).HasColumnName("item_order");

            entity.HasOne(d => d.Collection).WithMany(p => p.ExamCollectionItems)
                .HasForeignKey(d => d.CollectionId)
                .HasConstraintName("FK_exam_collection_items_collection");

            entity.HasOne(d => d.Exam).WithMany(p => p.ExamCollectionItems)
                .HasForeignKey(d => d.ExamId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_exam_collection_items_exam");
        });

        modelBuilder.Entity<ExamErrorReport>(entity =>
        {
            entity.ToTable("exam_error_reports");

            entity.HasIndex(e => new { e.ReporterId, e.ExamId, e.QuestionId }, "UQ_exam_error_reports_pending")
                .IsUnique()
                .HasFilter("([status]='PENDING' AND [question_id] IS NOT NULL)");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Category)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("category");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.Description).HasColumnName("description");
            entity.Property(e => e.ExamId).HasColumnName("exam_id");
            entity.Property(e => e.HandlerId).HasColumnName("handler_id");
            entity.Property(e => e.HandlerNote).HasColumnName("handler_note");
            entity.Property(e => e.QuestionId).HasColumnName("question_id");
            entity.Property(e => e.ReportScope)
                .HasMaxLength(25)
                .IsUnicode(false)
                .HasDefaultValue("EXAM_CONTENT")
                .HasColumnName("report_scope");
            entity.Property(e => e.ReporterId).HasColumnName("reporter_id");
            entity.Property(e => e.ResolvedAt)
                .HasPrecision(3)
                .HasColumnName("resolved_at");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasDefaultValue("PENDING")
                .HasColumnName("status");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.Exam).WithMany(p => p.ExamErrorReports)
                .HasForeignKey(d => d.ExamId)
                .HasConstraintName("FK_error_reports_exam");

            entity.HasOne(d => d.Handler).WithMany(p => p.ExamErrorReportHandlers)
                .HasForeignKey(d => d.HandlerId)
                .HasConstraintName("FK_error_reports_handler");

            entity.HasOne(d => d.Question).WithMany(p => p.ExamErrorReports)
                .HasForeignKey(d => d.QuestionId)
                .HasConstraintName("FK_error_reports_question");

            entity.HasOne(d => d.Reporter).WithMany(p => p.ExamErrorReportReporters)
                .HasForeignKey(d => d.ReporterId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_error_reports_reporter");
        });

        modelBuilder.Entity<ExamQuestion>(entity =>
        {
            entity.ToTable("exam_questions");

            entity.HasIndex(e => new { e.ExamId, e.QuestionOrder }, "UQ_exam_questions_order").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Content).HasColumnName("content");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.ExamId).HasColumnName("exam_id");
            entity.Property(e => e.Explanation).HasColumnName("explanation");
            entity.Property(e => e.QuestionOrder).HasColumnName("question_order");
            entity.Property(e => e.QuestionType)
                .HasMaxLength(25)
                .IsUnicode(false)
                .HasDefaultValue("SINGLE_CHOICE")
                .HasColumnName("question_type");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.Exam).WithMany(p => p.ExamQuestions)
                .HasForeignKey(d => d.ExamId)
                .HasConstraintName("FK_exam_questions_exam");
        });

        modelBuilder.Entity<Folder>(entity =>
        {
            entity.ToTable("folders");

            entity.HasIndex(e => new { e.OwnerId, e.ParentId, e.DeletedAt }, "IX_folders_owner_parent");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.DeletedAt)
                .HasPrecision(3)
                .HasColumnName("deleted_at");
            entity.Property(e => e.GradeLevelId).HasColumnName("grade_level_id");
            entity.Property(e => e.Level).HasColumnName("level");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .HasColumnName("name");
            entity.Property(e => e.OwnerId).HasColumnName("owner_id");
            entity.Property(e => e.ParentId).HasColumnName("parent_id");
            entity.Property(e => e.SortOrder).HasColumnName("sort_order");
            entity.Property(e => e.SubjectId).HasColumnName("subject_id");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.GradeLevel).WithMany(p => p.Folders)
                .HasForeignKey(d => d.GradeLevelId)
                .HasConstraintName("FK_folders_grade_level");

            entity.HasOne(d => d.Owner).WithMany(p => p.Folders)
                .HasForeignKey(d => d.OwnerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_folders_owner");

            entity.HasOne(d => d.Parent).WithMany(p => p.InverseParent)
                .HasForeignKey(d => d.ParentId)
                .HasConstraintName("FK_folders_parent");

            entity.HasOne(d => d.Subject).WithMany(p => p.Folders)
                .HasForeignKey(d => d.SubjectId)
                .HasConstraintName("FK_folders_subject");
        });

        modelBuilder.Entity<GradeLevel>(entity =>
        {
            entity.ToTable("grade_levels");

            entity.HasIndex(e => e.Name, "UQ_grade_levels_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.CreatedBy).HasColumnName("created_by");
            entity.Property(e => e.IsHidden).HasColumnName("is_hidden");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .HasColumnName("name");
            entity.Property(e => e.SortOrder).HasColumnName("sort_order");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.GradeLevels)
                .HasForeignKey(d => d.CreatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_grade_levels_created_by");
        });

        modelBuilder.Entity<HeaderTemplate>(entity =>
        {
            entity.ToTable("header_templates");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.CustomNote)
                .HasMaxLength(500)
                .HasColumnName("custom_note");
            entity.Property(e => e.DepartmentName)
                .HasMaxLength(255)
                .HasColumnName("department_name");
            entity.Property(e => e.IsDefault).HasColumnName("is_default");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .HasColumnName("name");
            entity.Property(e => e.OwnerId).HasColumnName("owner_id");
            entity.Property(e => e.SchoolName)
                .HasMaxLength(255)
                .HasColumnName("school_name");
            entity.Property(e => e.ShowStudentFields)
                .HasDefaultValue(true)
                .HasColumnName("show_student_fields");
            entity.Property(e => e.SubjectLabel)
                .HasMaxLength(150)
                .HasColumnName("subject_label");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.Owner).WithMany(p => p.HeaderTemplates)
                .HasForeignKey(d => d.OwnerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_header_templates_owner");
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("notifications");

            entity.HasIndex(e => new { e.UserId, e.IsRead, e.CreatedAt }, "IX_notifications_user_unread").IsDescending(false, false, true);

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.IsRead).HasColumnName("is_read");
            entity.Property(e => e.Message).HasColumnName("message");
            entity.Property(e => e.ReadAt)
                .HasPrecision(3)
                .HasColumnName("read_at");
            entity.Property(e => e.ReferenceId).HasColumnName("reference_id");
            entity.Property(e => e.ReferenceType)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("reference_type");
            entity.Property(e => e.Title)
                .HasMaxLength(255)
                .HasColumnName("title");
            entity.Property(e => e.Type)
                .HasMaxLength(40)
                .IsUnicode(false)
                .HasColumnName("type");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithMany(p => p.Notifications)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_notifications_users");
        });

        modelBuilder.Entity<PrintLayoutPreset>(entity =>
        {
            entity.ToTable("print_layout_presets");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.AnswerSpaceLines).HasColumnName("answer_space_lines");
            entity.Property(e => e.ColumnCount)
                .HasDefaultValue((byte)1)
                .HasColumnName("column_count");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.FontSize)
                .HasDefaultValue(12.0m)
                .HasColumnType("decimal(4, 1)")
                .HasColumnName("font_size");
            entity.Property(e => e.IsDefault).HasColumnName("is_default");
            entity.Property(e => e.MarginBottomMm)
                .HasDefaultValue((short)15)
                .HasColumnName("margin_bottom_mm");
            entity.Property(e => e.MarginLeftMm)
                .HasDefaultValue((short)15)
                .HasColumnName("margin_left_mm");
            entity.Property(e => e.MarginRightMm)
                .HasDefaultValue((short)15)
                .HasColumnName("margin_right_mm");
            entity.Property(e => e.MarginTopMm)
                .HasDefaultValue((short)15)
                .HasColumnName("margin_top_mm");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .HasColumnName("name");
            entity.Property(e => e.OwnerId).HasColumnName("owner_id");
            entity.Property(e => e.PaperSize)
                .HasMaxLength(15)
                .IsUnicode(false)
                .HasDefaultValue("A4")
                .HasColumnName("paper_size");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.Owner).WithMany(p => p.PrintLayoutPresets)
                .HasForeignKey(d => d.OwnerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_print_layout_presets_owner");
        });

        modelBuilder.Entity<QuestionOption>(entity =>
        {
            entity.ToTable("question_options");

            entity.HasIndex(e => new { e.QuestionId, e.OptionOrder }, "UQ_question_options_order").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Content).HasColumnName("content");
            entity.Property(e => e.IsCorrect).HasColumnName("is_correct");
            entity.Property(e => e.OptionLabel)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("option_label");
            entity.Property(e => e.OptionOrder).HasColumnName("option_order");
            entity.Property(e => e.QuestionId).HasColumnName("question_id");

            entity.HasOne(d => d.Question).WithMany(p => p.QuestionOptions)
                .HasForeignKey(d => d.QuestionId)
                .HasConstraintName("FK_question_options_question");
        });

        modelBuilder.Entity<Subject>(entity =>
        {
            entity.ToTable("subjects");

            entity.HasIndex(e => e.Code, "UQ_subjects_code")
                .IsUnique()
                .HasFilter("([code] IS NOT NULL)");

            entity.HasIndex(e => e.Name, "UQ_subjects_name").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Code)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("code");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.CreatedBy).HasColumnName("created_by");
            entity.Property(e => e.IsHidden).HasColumnName("is_hidden");
            entity.Property(e => e.Name)
                .HasMaxLength(150)
                .HasColumnName("name");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("updated_at");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.Subjects)
                .HasForeignKey(d => d.CreatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_subjects_created_by");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");

            entity.HasIndex(e => e.Email, "UQ_users_email").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.AvatarUrl)
                .HasMaxLength(500)
                .IsUnicode(false)
                .HasColumnName("avatar_url");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.Email)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("email");
            entity.Property(e => e.EmailVerifiedAt)
                .HasPrecision(3)
                .HasColumnName("email_verified_at");
            entity.Property(e => e.FullName)
                .HasMaxLength(150)
                .HasColumnName("full_name");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("password_hash");
            entity.Property(e => e.Phone)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("phone");
            entity.Property(e => e.Role)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("role");
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasDefaultValue("PENDING_EMAIL")
                .HasColumnName("status");
            entity.Property(e => e.TokenVersion)
                .HasDefaultValue(1)
                .HasColumnName("token_version");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("updated_at");
        });

        modelBuilder.Entity<UserOauthAccount>(entity =>
        {
            entity.ToTable("user_oauth_accounts");

            entity.HasIndex(e => new { e.Provider, e.ProviderUserId }, "UQ_user_oauth_provider_uid").IsUnique();

            entity.HasIndex(e => new { e.UserId, e.Provider }, "UQ_user_oauth_user_provider").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.Provider)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("provider");
            entity.Property(e => e.ProviderEmail)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("provider_email");
            entity.Property(e => e.ProviderUserId)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("provider_user_id");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithMany(p => p.UserOauthAccounts)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_user_oauth_accounts_users");
        });

        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.ToTable("user_sessions");

            entity.HasIndex(e => e.RefreshTokenHash, "UQ_user_sessions_token_hash").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.ExpiresAt)
                .HasPrecision(3)
                .HasColumnName("expires_at");
            entity.Property(e => e.RefreshTokenHash)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("refresh_token_hash");
            entity.Property(e => e.RevokedAt)
                .HasPrecision(3)
                .HasColumnName("revoked_at");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithMany(p => p.UserSessions)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_user_sessions_users");
        });

        modelBuilder.Entity<VPublicLibraryExam>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("v_public_library_exams");

            entity.Property(e => e.AnswerVisibility)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("answer_visibility");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasColumnName("created_at");
            entity.Property(e => e.DefaultPaperSize)
                .HasMaxLength(15)
                .IsUnicode(false)
                .HasColumnName("default_paper_size");
            entity.Property(e => e.ExamId).HasColumnName("exam_id");
            entity.Property(e => e.GradeLevelId).HasColumnName("grade_level_id");
            entity.Property(e => e.GradeLevelName)
                .HasMaxLength(100)
                .HasColumnName("grade_level_name");
            entity.Property(e => e.HasAnswerKey).HasColumnName("has_answer_key");
            entity.Property(e => e.LecturerId).HasColumnName("lecturer_id");
            entity.Property(e => e.LecturerName)
                .HasMaxLength(150)
                .HasColumnName("lecturer_name");
            entity.Property(e => e.MaterialType)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("material_type");
            entity.Property(e => e.OnlineAttemptCount).HasColumnName("online_attempt_count");
            entity.Property(e => e.PdfDownloadCount).HasColumnName("pdf_download_count");
            entity.Property(e => e.QuestionCount).HasColumnName("question_count");
            entity.Property(e => e.ShareSlug)
                .HasMaxLength(64)
                .IsUnicode(false)
                .HasColumnName("share_slug");
            entity.Property(e => e.SubjectId).HasColumnName("subject_id");
            entity.Property(e => e.SubjectName)
                .HasMaxLength(150)
                .HasColumnName("subject_name");
            entity.Property(e => e.Title)
                .HasMaxLength(255)
                .HasColumnName("title");
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(3)
                .HasColumnName("updated_at");
        });

        modelBuilder.Entity<VerificationToken>(entity =>
        {
            entity.ToTable("verification_tokens");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(3)
                .HasDefaultValueSql("(sysutcdatetime())")
                .HasColumnName("created_at");
            entity.Property(e => e.ExpiresAt)
                .HasPrecision(3)
                .HasColumnName("expires_at");
            entity.Property(e => e.TokenHash)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("token_hash");
            entity.Property(e => e.TokenPurpose)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("token_purpose");
            entity.Property(e => e.UsedAt)
                .HasPrecision(3)
                .HasColumnName("used_at");
            entity.Property(e => e.UserId).HasColumnName("user_id");

            entity.HasOne(d => d.User).WithMany(p => p.VerificationTokens)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_verification_tokens_users");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
