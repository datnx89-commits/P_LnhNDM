using ExamFlow.Application.DTOs.Student;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IStudentExamService
{
    Task<List<GradeLevelDto>> GetActiveGradeLevelsAsync(CancellationToken cancellationToken = default);
    Task<List<StudentFolderDto>> GetPublicFoldersAsync(long? subjectId, long? gradeLevelId, CancellationToken cancellationToken = default);
    Task<PagedResultDto<PublicExamSummaryDto>> SearchPublicExamsAsync(long studentId, PublicExamFilterRequest filter, CancellationToken cancellationToken = default);
    Task<PublicExamDetailDto?> GetPublicExamDetailAsync(long studentId, long examId, CancellationToken cancellationToken = default);
    Task<List<PublicExamSummaryDto>> GetBookmarkedExamsAsync(long studentId, CancellationToken cancellationToken = default);
    Task<int> GetBookmarkedExamCountAsync(long studentId, CancellationToken cancellationToken = default);
    Task<bool> AddBookmarkAsync(long studentId, long examId, CancellationToken cancellationToken = default);
    Task<bool> RemoveBookmarkAsync(long studentId, long examId, CancellationToken cancellationToken = default);
    Task<ErrorReportSubmissionResult> SubmitErrorReportAsync(long studentId, CreateErrorReportRequest request, CancellationToken cancellationToken = default);
}
