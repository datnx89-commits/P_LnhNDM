using ExamFlow.Application.DTOs.Student;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IStudentExamRepository
{
    Task<List<GradeLevel>> GetActiveGradeLevelsAsync(CancellationToken cancellationToken = default);
    Task<List<Folder>> GetPublicFoldersAsync(long? subjectId, long? gradeLevelId, CancellationToken cancellationToken = default);
    Task<(List<Exam> Items, int TotalCount)> SearchPublicExamsAsync(PublicExamFilterRequest filter, CancellationToken cancellationToken = default);
    Task<Exam?> GetPublicExamDetailAsync(long examId, CancellationToken cancellationToken = default);
    Task<HashSet<long>> GetBookmarkedExamIdsAsync(long studentId, IEnumerable<long> examIds, CancellationToken cancellationToken = default);
    Task<List<Exam>> GetBookmarkedExamsAsync(long studentId, CancellationToken cancellationToken = default);
    Task<int> GetBookmarkedExamCountAsync(long studentId, CancellationToken cancellationToken = default);
    Task<bool> IsExamPublicAsync(long examId, CancellationToken cancellationToken = default);
    Task<bool> BookmarkExistsAsync(long studentId, long examId, CancellationToken cancellationToken = default);
    Task AddBookmarkAsync(ExamBookmark bookmark, CancellationToken cancellationToken = default);
    Task<bool> RemoveBookmarkAsync(long studentId, long examId, CancellationToken cancellationToken = default);
    Task<bool> HasPendingErrorReportAsync(long reporterId, long examId, long? questionId, CancellationToken cancellationToken = default);
    Task<bool> QuestionBelongsToExamAsync(long examId, long questionId, CancellationToken cancellationToken = default);
    Task AddErrorReportAsync(ExamErrorReport report, Notification? lecturerNotification, CancellationToken cancellationToken = default);
}
