using ExamFlow.Application.DTOs.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;

namespace ExamFlow.Infrastructure.Implement.Services;

public class StudentLibraryService : IStudentLibraryService
{
    private const string PublicVisibility = "PUBLIC";

    private readonly IStudentLibraryRepository _libraryRepository;
    private readonly IStudentBookmarkRepository _bookmarkRepository;

    public StudentLibraryService(
        IStudentLibraryRepository libraryRepository,
        IStudentBookmarkRepository bookmarkRepository)
    {
        _libraryRepository = libraryRepository;
        _bookmarkRepository = bookmarkRepository;
    }

    public async Task<PagedResponseDto<StudentLibraryExamSummaryResponseDto>> SearchPublicExamsAsync(
        long studentId,
        StudentLibraryExamFilterRequestDto filter,
        CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _libraryRepository.SearchPublicExamsAsync(filter, cancellationToken);
        var bookmarkedIds = await _bookmarkRepository.GetBookmarkedExamIdsAsync(
            studentId,
            items.Select(e => e.Id),
            cancellationToken);

        return new PagedResponseDto<StudentLibraryExamSummaryResponseDto>
        {
            Items = items.Select(e => StudentExamMapper.ToSummaryDto(e, bookmarkedIds.Contains(e.Id))).ToList(),
            Pagination = StudentExamMapper.BuildPagination(filter.Page, filter.PageSize, totalCount)
        };
    }

    public async Task<StudentLibraryExamDetailResponseDto?> GetPublicExamDetailAsync(
        long studentId,
        long examId,
        CancellationToken cancellationToken = default)
    {
        var exam = await _libraryRepository.GetPublicExamDetailAsync(examId, cancellationToken);
        if (exam is null)
        {
            return null;
        }

        var isBookmarked = await _bookmarkRepository.ExistsAsync(studentId, examId, cancellationToken);
        var attemptCount = await _libraryRepository.CountStudentAttemptsAsync(studentId, examId, cancellationToken);
        var summary = StudentExamMapper.ToSummaryDto(exam, isBookmarked);

        // BR-12 & BR-13: Never expose IsCorrect or Explanation in student preview.
        return new StudentLibraryExamDetailResponseDto
        {
            Id = summary.Id,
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
            IsBookmarked = summary.IsBookmarked,
            CreatedAt = summary.CreatedAt,
            UpdatedAt = summary.UpdatedAt,
            StudentAttemptCount = attemptCount,
            Questions = exam.ExamQuestions
                .OrderBy(q => q.QuestionOrder)
                .Select(q => new StudentExamQuestionPreviewDto
                {
                    Id = q.Id,
                    Number = q.QuestionOrder,
                    QuestionType = q.QuestionType,
                    Content = q.Content,
                    Options = q.QuestionOptions
                        .OrderBy(o => o.OptionOrder)
                        .Select(o => new StudentQuestionOptionPreviewDto
                        {
                            Id = o.Id,
                            OptionOrder = o.OptionOrder,
                            Label = o.OptionLabel,
                            Content = o.Content
                        }).ToList()
                }).ToList()
        };
    }

    public async Task<PagedResponseDto<StudentCollectionSummaryResponseDto>> SearchPublicCollectionsAsync(
        StudentCollectionFilterRequestDto filter,
        CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _libraryRepository.SearchPublicCollectionsAsync(filter, cancellationToken);

        return new PagedResponseDto<StudentCollectionSummaryResponseDto>
        {
            Items = items.Select(c => new StudentCollectionSummaryResponseDto
            {
                Id = c.Id,
                Title = c.Title,
                Description = c.Description,
                LecturerId = c.OwnerId,
                LecturerName = c.Owner?.FullName ?? string.Empty,
                SubjectId = c.SubjectId,
                SubjectName = c.Subject?.Name ?? string.Empty,
                GradeLevelId = c.GradeLevelId,
                GradeLevelName = c.GradeLevel?.Name,
                // BR-15: Count only active public exams inside the collection.
                ExamCount = c.ExamCollectionItems.Count(i =>
                    i.Exam is not null &&
                    i.Exam.Visibility == PublicVisibility &&
                    !i.Exam.IsModeratedHidden &&
                    i.Exam.DeletedAt == null),
                UpdatedAt = c.UpdatedAt
            }).ToList(),
            Pagination = StudentExamMapper.BuildPagination(filter.Page, filter.PageSize, totalCount)
        };
    }

    public async Task<StudentCollectionDetailResponseDto?> GetPublicCollectionDetailAsync(
        long studentId,
        long collectionId,
        CancellationToken cancellationToken = default)
    {
        var collection = await _libraryRepository.GetPublicCollectionDetailAsync(collectionId, cancellationToken);
        if (collection is null)
        {
            return null;
        }

        // BR-15: Auto-hide child exams that became PRIVATE, moderated-hidden, or soft-deleted.
        var visibleExams = collection.ExamCollectionItems
            .OrderBy(i => i.ItemOrder)
            .Select(i => i.Exam)
            .Where(e => e is not null && e.Visibility == PublicVisibility && !e.IsModeratedHidden && e.DeletedAt == null)
            .ToList();

        var bookmarkedIds = await _bookmarkRepository.GetBookmarkedExamIdsAsync(
            studentId,
            visibleExams.Select(e => e.Id),
            cancellationToken);

        return new StudentCollectionDetailResponseDto
        {
            Id = collection.Id,
            Title = collection.Title,
            Description = collection.Description,
            LecturerId = collection.OwnerId,
            LecturerName = collection.Owner?.FullName ?? string.Empty,
            SubjectId = collection.SubjectId,
            SubjectName = collection.Subject?.Name ?? string.Empty,
            GradeLevelId = collection.GradeLevelId,
            GradeLevelName = collection.GradeLevel?.Name,
            ExamCount = visibleExams.Count,
            UpdatedAt = collection.UpdatedAt,
            Exams = visibleExams.Select(e => StudentExamMapper.ToSummaryDto(e, bookmarkedIds.Contains(e.Id))).ToList()
        };
    }
}
