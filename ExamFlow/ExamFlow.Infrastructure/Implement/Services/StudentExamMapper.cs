using ExamFlow.Application.DTOs.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

internal static class StudentExamMapper
{
    internal static StudentLibraryExamSummaryResponseDto ToSummaryDto(Exam exam, bool isBookmarked)
    {
        return new StudentLibraryExamSummaryResponseDto
        {
            Id = exam.Id,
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
            SubjectId = exam.Folder?.SubjectId ?? 0,
            SubjectName = exam.Folder?.Subject?.Name ?? string.Empty,
            GradeLevelId = exam.Folder?.GradeLevelId,
            GradeLevelName = exam.Folder?.GradeLevel?.Name,
            IsBookmarked = isBookmarked,
            CreatedAt = exam.CreatedAt,
            UpdatedAt = exam.UpdatedAt
        };
    }

    internal static PaginationMetadataDto BuildPagination(int page, int pageSize, int totalItems)
    {
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 100);
        var totalPages = totalItems == 0 ? 0 : (int)Math.Ceiling(totalItems / (double)safeSize);

        return new PaginationMetadataDto
        {
            Page = safePage,
            PageSize = safeSize,
            TotalItems = totalItems,
            TotalPages = totalPages
        };
    }
}
