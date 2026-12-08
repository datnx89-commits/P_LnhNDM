using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Services;

public class StudentExamService : IStudentExamService
{
    private const string ExamContentScope = "EXAM_CONTENT";
    private const string ViolationOrSystemScope = "VIOLATION_OR_SYSTEM";
    private const string PendingStatus = "PENDING";
    private const string NotificationTypeErrorReport = "EXAM_ERROR_REPORTED";

    private static readonly HashSet<string> AllowedReportCategories = new(StringComparer.Ordinal)
    {
        "DISPLAY_ERROR",
        "MISSING_DATA",
        "WRONG_ANSWER",
        "POLICY_VIOLATION"
    };

    private readonly IStudentExamRepository _repository;

    public StudentExamService(IStudentExamRepository repository)
    {
        _repository = repository;
    }

    public async Task<List<GradeLevelDto>> GetActiveGradeLevelsAsync(CancellationToken cancellationToken = default)
    {
        var grades = await _repository.GetActiveGradeLevelsAsync(cancellationToken);
        return grades.Select(g => new GradeLevelDto
        {
            Id = g.Id,
            Name = g.Name,
            SortOrder = g.SortOrder
        }).ToList();
    }

    public async Task<List<StudentFolderDto>> GetPublicFoldersAsync(
        long? subjectId,
        long? gradeLevelId,
        CancellationToken cancellationToken = default)
    {
        var folders = await _repository.GetPublicFoldersAsync(subjectId, gradeLevelId, cancellationToken);
        return folders.Select(f =>
        {
            var (resolvedSubjectId, _, resolvedGradeId, _) = ResolveFolderHierarchy(f);
            return new StudentFolderDto
            {
                Id = f.Id,
                Name = f.Name,
                SubjectId = resolvedSubjectId,
                GradeLevelId = resolvedGradeId,
                ParentId = f.ParentId
            };
        }).ToList();
    }

    public async Task<PagedResultDto<PublicExamSummaryDto>> SearchPublicExamsAsync(
        long studentId,
        PublicExamFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var normalizedFilter = new PublicExamFilterRequest
        {
            SubjectId = filter.SubjectId,
            GradeLevelId = filter.GradeLevelId,
            FolderId = filter.FolderId,
            Keyword = filter.Keyword,
            LecturerName = filter.LecturerName,
            AnswerVisibility = filter.AnswerVisibility,
            MaterialType = filter.MaterialType,
            SortBy = filter.SortBy,
            Page = Math.Max(1, filter.Page),
            PageSize = Math.Clamp(filter.PageSize, 1, 100)
        };

        var (items, totalCount) = await _repository.SearchPublicExamsAsync(normalizedFilter, cancellationToken);
        var bookmarkedIds = await _repository.GetBookmarkedExamIdsAsync(
            studentId,
            items.Select(e => e.Id),
            cancellationToken);

        return new PagedResultDto<PublicExamSummaryDto>
        {
            Items = items.Select(e => MapToSummaryDto(e, bookmarkedIds.Contains(e.Id))).ToList(),
            TotalCount = totalCount,
            Page = normalizedFilter.Page,
            PageSize = normalizedFilter.PageSize
        };
    }

    public async Task<PublicExamDetailDto?> GetPublicExamDetailAsync(
        long studentId,
        long examId,
        CancellationToken cancellationToken = default)
    {
        var exam = await _repository.GetPublicExamDetailAsync(examId, cancellationToken);
        if (exam is null)
        {
            return null;
        }

        var isBookmarked = await _repository.BookmarkExistsAsync(studentId, examId, cancellationToken);
        var summary = MapToSummaryDto(exam, isBookmarked);

        // BR-12: Answer keys/explanations are never exposed in public exam detail browsing.
        return new PublicExamDetailDto
        {
            ExamId = summary.ExamId,
            Title = summary.Title,
            MaterialType = summary.MaterialType,
            DefaultPaperSize = summary.DefaultPaperSize,
            AnswerVisibility = summary.AnswerVisibility,
            HasAnswerKey = summary.HasAnswerKey,
            QuestionCount = summary.QuestionCount,
            ShareSlug = summary.ShareSlug,
            PdfDownloadCount = summary.PdfDownloadCount,
            OnlineAttemptCount = summary.OnlineAttemptCount,
            LecturerId = summary.LecturerId,
            LecturerName = summary.LecturerName,
            SubjectId = summary.SubjectId,
            SubjectName = summary.SubjectName,
            GradeLevelId = summary.GradeLevelId,
            GradeLevelName = summary.GradeLevelName,
            FolderId = summary.FolderId,
            FolderName = summary.FolderName,
            IsBookmarked = summary.IsBookmarked,
            UpdatedAt = summary.UpdatedAt,
            Questions = exam.ExamQuestions
                .OrderBy(q => q.QuestionOrder)
                .Select(q => new PublicExamQuestionDto
                {
                    Id = q.Id,
                    QuestionOrder = q.QuestionOrder,
                    QuestionType = q.QuestionType,
                    Content = q.Content,
                    Options = q.QuestionOptions
                        .OrderBy(o => o.OptionOrder)
                        .Select(o => new PublicQuestionOptionDto
                        {
                            Id = o.Id,
                            OptionOrder = o.OptionOrder,
                            OptionLabel = o.OptionLabel,
                            Content = o.Content
                        }).ToList()
                }).ToList()
        };
    }

    public async Task<List<PublicExamSummaryDto>> GetBookmarkedExamsAsync(
        long studentId,
        CancellationToken cancellationToken = default)
    {
        var exams = await _repository.GetBookmarkedExamsAsync(studentId, cancellationToken);
        return exams.Select(e => MapToSummaryDto(e, isBookmarked: true)).ToList();
    }

    public Task<int> GetBookmarkedExamCountAsync(long studentId, CancellationToken cancellationToken = default)
    {
        return _repository.GetBookmarkedExamCountAsync(studentId, cancellationToken);
    }

    public async Task<bool> AddBookmarkAsync(long studentId, long examId, CancellationToken cancellationToken = default)
    {
        if (studentId <= 0 || !await _repository.IsExamPublicAsync(examId, cancellationToken))
        {
            return false;
        }

        if (await _repository.BookmarkExistsAsync(studentId, examId, cancellationToken))
        {
            return true;
        }

        var bookmark = new ExamBookmark
        {
            StudentId = studentId,
            ExamId = examId,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            await _repository.AddBookmarkAsync(bookmark, cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Handle concurrent duplicate bookmark safely (UQ_exam_bookmarks_pair).
            if (await _repository.BookmarkExistsAsync(studentId, examId, cancellationToken))
            {
                return true;
            }
            throw;
        }

        return true;
    }

    public Task<bool> RemoveBookmarkAsync(long studentId, long examId, CancellationToken cancellationToken = default)
    {
        return _repository.RemoveBookmarkAsync(studentId, examId, cancellationToken);
    }

    public async Task<ErrorReportSubmissionResult> SubmitErrorReportAsync(
        long studentId,
        CreateErrorReportRequest request,
        CancellationToken cancellationToken = default)
    {
        if (studentId <= 0)
        {
            return Fail(401, "Valid student identity is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Description))
        {
            return Fail(400, "Description is required.");
        }

        var category = string.IsNullOrWhiteSpace(request.Category)
            ? string.Empty
            : request.Category.Trim().ToUpperInvariant();

        if (!AllowedReportCategories.Contains(category))
        {
            return Fail(400, "Invalid report category. Allowed values: DISPLAY_ERROR, MISSING_DATA, WRONG_ANSWER, POLICY_VIOLATION.");
        }

        var exam = await _repository.GetPublicExamDetailAsync(request.ExamId, cancellationToken);
        if (exam is null)
        {
            return Fail(404, "Public exam not found or no longer available.");
        }

        if (request.QuestionId.HasValue &&
            !await _repository.QuestionBelongsToExamAsync(request.ExamId, request.QuestionId.Value, cancellationToken))
        {
            return Fail(400, "The specified question does not belong to this exam.");
        }

        // BR-16: Prevent duplicate pending report for the same (student, exam, question).
        if (await _repository.HasPendingErrorReportAsync(studentId, request.ExamId, request.QuestionId, cancellationToken))
        {
            return Fail(409, "You already have a pending error report for this item.");
        }

        var now = DateTime.UtcNow;
        var reportScope = category == "POLICY_VIOLATION" ? ViolationOrSystemScope : ExamContentScope;

        var report = new ExamErrorReport
        {
            ReporterId = studentId,
            ExamId = request.ExamId,
            QuestionId = request.QuestionId,
            ReportScope = reportScope,
            Category = category,
            Description = request.Description.Trim(),
            Status = PendingStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        var notification = new Notification
        {
            UserId = exam.OwnerId,
            Type = NotificationTypeErrorReport,
            Title = "New exam error report",
            Message = $"A student reported an issue ({category}) on exam \"{exam.Title}\".",
            ReferenceType = "EXAM",
            ReferenceId = exam.Id,
            IsRead = false,
            CreatedAt = now
        };

        try
        {
            await _repository.AddErrorReportAsync(report, notification, cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Concurrent request hit UQ_exam_error_reports_pending.
            if (await _repository.HasPendingErrorReportAsync(studentId, request.ExamId, request.QuestionId, cancellationToken))
            {
                return Fail(409, "You already have a pending error report for this item.");
            }
            throw;
        }

        return new ErrorReportSubmissionResult
        {
            Success = true,
            StatusCode = 200,
            Report = new ErrorReportResultDto
            {
                Id = report.Id,
                ExamId = report.ExamId,
                QuestionId = report.QuestionId,
                ReportScope = report.ReportScope,
                Category = report.Category,
                Description = report.Description,
                Status = report.Status,
                CreatedAt = report.CreatedAt
            }
        };
    }

    private static ErrorReportSubmissionResult Fail(int statusCode, string message) => new()
    {
        Success = false,
        StatusCode = statusCode,
        ErrorMessage = message
    };

    private static PublicExamSummaryDto MapToSummaryDto(Exam exam, bool isBookmarked)
    {
        var (subjectId, subjectName, gradeLevelId, gradeLevelName) = ResolveFolderHierarchy(exam.Folder);

        return new PublicExamSummaryDto
        {
            ExamId = exam.Id,
            Title = exam.Title,
            MaterialType = exam.MaterialType,
            DefaultPaperSize = exam.DefaultPaperSize,
            AnswerVisibility = exam.AnswerVisibility,
            HasAnswerKey = exam.HasAnswerKey,
            QuestionCount = exam.QuestionCount,
            ShareSlug = exam.ShareSlug,
            PdfDownloadCount = exam.PdfDownloadCount,
            OnlineAttemptCount = exam.OnlineAttemptCount,
            LecturerId = exam.OwnerId,
            LecturerName = exam.Owner?.FullName ?? string.Empty,
            SubjectId = subjectId ?? 0,
            SubjectName = subjectName ?? string.Empty,
            GradeLevelId = gradeLevelId,
            GradeLevelName = gradeLevelName,
            FolderId = exam.FolderId,
            FolderName = exam.Folder?.Name ?? string.Empty,
            IsBookmarked = isBookmarked,
            UpdatedAt = exam.UpdatedAt
        };
    }

    /// <summary>
    /// Walks up the folder hierarchy (Subfolder -> Grade -> Subject) so exams stored in Level 2/3 folders
    /// still resolve their ancestor Subject and GradeLevel accurately.
    /// </summary>
    private static (long? SubjectId, string? SubjectName, long? GradeLevelId, string? GradeLevelName) ResolveFolderHierarchy(Folder? folder)
    {
        long? subjectId = null;
        string? subjectName = null;
        long? gradeLevelId = null;
        string? gradeLevelName = null;

        var visited = new HashSet<long>();
        var current = folder;
        while (current is not null && visited.Add(current.Id))
        {
            if (subjectId is null && current.SubjectId.HasValue)
            {
                subjectId = current.SubjectId;
                subjectName = current.Subject?.Name;
            }
            else if (string.IsNullOrEmpty(subjectName) && current.Subject is not null)
            {
                subjectId ??= current.Subject.Id;
                subjectName = current.Subject.Name;
            }

            if (gradeLevelId is null && current.GradeLevelId.HasValue)
            {
                gradeLevelId = current.GradeLevelId;
                gradeLevelName = current.GradeLevel?.Name;
            }
            else if (string.IsNullOrEmpty(gradeLevelName) && current.GradeLevel is not null)
            {
                gradeLevelId ??= current.GradeLevel.Id;
                gradeLevelName = current.GradeLevel.Name;
            }

            current = current.Parent;
        }

        return (subjectId, subjectName, gradeLevelId, gradeLevelName);
    }
}
