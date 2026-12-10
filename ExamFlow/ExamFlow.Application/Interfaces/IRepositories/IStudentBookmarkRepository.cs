using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IStudentBookmarkRepository
{
    Task<HashSet<long>> GetBookmarkedExamIdsAsync(
        long studentId,
        IEnumerable<long> examIds,
        CancellationToken cancellationToken = default);

    Task<(List<Exam> Items, int TotalCount)> GetBookmarkedExamsAsync(
        long studentId,
        long? subjectId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(long studentId, long examId, CancellationToken cancellationToken = default);
    Task AddAsync(ExamBookmark bookmark, CancellationToken cancellationToken = default);
    Task<bool> RemoveAsync(long studentId, long examId, CancellationToken cancellationToken = default);
}
