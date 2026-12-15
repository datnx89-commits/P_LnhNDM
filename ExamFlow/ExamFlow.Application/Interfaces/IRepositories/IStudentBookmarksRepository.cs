using ExamFlow.Application.DTOs.Student;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IStudentBookmarksRepository
{
    Task<(IReadOnlyList<StudentExamSummaryDto> Items, int Total)> GetBookmarksAsync(
        long studentId, long? subjectId, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<StudentExamSummaryDto> Items, int Total)> SearchBookmarksAsync(
        long studentId, long? subjectId, string? query, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<bool> IsPublicExamAvailableAsync(long examId, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(long studentId, long examId, CancellationToken cancellationToken = default);

    Task<bool> TryAddIgnoreDuplicateAsync(ExamBookmark bookmark, CancellationToken cancellationToken = default);

    Task DeleteAsync(long studentId, long examId, CancellationToken cancellationToken = default);
}
