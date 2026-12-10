using ExamFlow.Web.Models.Requests.Student;
using ExamFlow.Web.Models.Responses.Common;
using ExamFlow.Web.Models.Responses.Lecturer;
using ExamFlow.Web.Models.Responses.Student;
using ExamFlow.Web.Services.Interfaces;

namespace ExamFlow.Web.Services.Implementations;

/// <summary>
/// Service gọi các API dành cho Sinh viên (Thư viện đề, Thi thử, Dò đáp án, Lịch sử, Bookmarks, Báo lỗi).
/// </summary>
public class StudentApiService : IStudentApiService
{
    private readonly IApiClientService _apiClient;

    public StudentApiService(IApiClientService apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<StudentDashboardDto?> GetDashboardAsync()
    {
        return await _apiClient.GetAsync<StudentDashboardDto>("/api/student/dashboard");
    }

    public async Task<PagedResultDto<ExamSummaryDto>?> GetPublicLibraryAsync(string? keyword = null, int? subjectId = null, int? gradeLevelId = null, int page = 1, int pageSize = 12)
    {
        var endpoint = $"/api/student/exams?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            endpoint += $"&q={Uri.EscapeDataString(keyword)}";
        }
        if (subjectId.HasValue)
        {
            endpoint += $"&subjectId={subjectId.Value}";
        }
        if (gradeLevelId.HasValue)
        {
            endpoint += $"&gradeLevelId={gradeLevelId.Value}";
        }

        return await _apiClient.GetAsync<PagedResultDto<ExamSummaryDto>>(endpoint);
    }

    public async Task<ExamDetailDto?> GetPublicExamDetailAsync(int examId)
    {
        return await _apiClient.GetAsync<ExamDetailDto>($"/api/student/exams/{examId}");
    }

    public async Task<CollectionDto?> GetPublicCollectionAsync(string collectionSlug)
    {
        var endpoint = $"/api/student/collections/{Uri.EscapeDataString(collectionSlug)}";
        return await _apiClient.GetAsync<CollectionDto>(endpoint);
    }

    public async Task<AttemptResultDto?> OfflineCheckAsync(int examId, AnswerSubmissionRequest request)
    {
        return await _apiClient.PostAsync<AnswerSubmissionRequest, AttemptResultDto>($"/api/student/exams/{examId}/offline-check", request);
    }

    public async Task<AttemptStartDto?> StartAttemptAsync(int examId)
    {
        return await _apiClient.PostAsync<object, AttemptStartDto>($"/api/student/exams/{examId}/attempts", new { });
    }

    public async Task<AttemptResultDto?> SubmitAttemptAsync(int attemptId, AnswerSubmissionRequest request)
    {
        return await _apiClient.PostAsync<AnswerSubmissionRequest, AttemptResultDto>($"/api/student/attempts/{attemptId}/submit", request);
    }

    public async Task<AttemptResultDto?> GetAttemptResultAsync(int attemptId)
    {
        return await _apiClient.GetAsync<AttemptResultDto>($"/api/student/attempts/{attemptId}/result");
    }

    public async Task<PagedResultDto<AttemptResultDto>?> GetHistoryAsync(int page = 1, int pageSize = 20)
    {
        var endpoint = $"/api/student/history?page={page}&pageSize={pageSize}";
        return await _apiClient.GetAsync<PagedResultDto<AttemptResultDto>>(endpoint);
    }

    public async Task<List<ExamSummaryDto>> GetBookmarksAsync()
    {
        var bookmarks = await _apiClient.GetAsync<List<ExamSummaryDto>>("/api/student/bookmarks");
        return bookmarks ?? new List<ExamSummaryDto>();
    }

    public async Task AddBookmarkAsync(BookmarkRequest request)
    {
        await _apiClient.PostNoResultAsync("/api/student/bookmarks", request);
    }

    public async Task RemoveBookmarkAsync(int examId)
    {
        await _apiClient.DeleteAsync($"/api/student/bookmarks/{examId}");
    }

    public async Task<List<ErrorReportDto>> GetMyReportsAsync()
    {
        var reports = await _apiClient.GetAsync<List<ErrorReportDto>>("/api/student/error-reports");
        return reports ?? new List<ErrorReportDto>();
    }

    public async Task<ErrorReportDto?> CreateReportAsync(CreateErrorReportRequest request)
    {
        return await _apiClient.PostAsync<CreateErrorReportRequest, ErrorReportDto>("/api/student/error-reports", request);
    }
}
