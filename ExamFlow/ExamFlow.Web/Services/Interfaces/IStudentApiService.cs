using ExamFlow.Web.Models.Requests.Student;
using ExamFlow.Web.Models.Responses.Common;
using ExamFlow.Web.Models.Responses.Lecturer;
using ExamFlow.Web.Models.Responses.Student;

namespace ExamFlow.Web.Services.Interfaces;

public interface IStudentApiService
{
    Task<StudentDashboardDto?> GetDashboardAsync();
    Task<PagedResultDto<ExamSummaryDto>?> GetPublicLibraryAsync(string? keyword = null, int? subjectId = null, int? gradeLevelId = null, int page = 1, int pageSize = 12);
    Task<ExamDetailDto?> GetPublicExamDetailAsync(int examId);
    Task<CollectionDto?> GetPublicCollectionAsync(string collectionSlug);
    Task<AttemptResultDto?> OfflineCheckAsync(int examId, AnswerSubmissionRequest request);
    Task<AttemptStartDto?> StartAttemptAsync(int examId);
    Task<AttemptResultDto?> SubmitAttemptAsync(int attemptId, AnswerSubmissionRequest request);
    Task<AttemptResultDto?> GetAttemptResultAsync(int attemptId);
    Task<PagedResultDto<AttemptResultDto>?> GetHistoryAsync(int page = 1, int pageSize = 20);
    Task<List<ExamSummaryDto>> GetBookmarksAsync();
    Task AddBookmarkAsync(BookmarkRequest request);
    Task RemoveBookmarkAsync(int examId);
    Task<List<ErrorReportDto>> GetMyReportsAsync();
    Task<ErrorReportDto?> CreateReportAsync(CreateErrorReportRequest request);
}
