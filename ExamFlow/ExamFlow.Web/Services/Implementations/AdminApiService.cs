using ExamFlow.Web.Models.Requests.Admin;
using ExamFlow.Web.Models.Responses.Admin;
using ExamFlow.Web.Models.Responses.Auth;
using ExamFlow.Web.Models.Responses.Catalog;
using ExamFlow.Web.Models.Responses.Common;
using ExamFlow.Web.Models.Responses.Lecturer;
using ExamFlow.Web.Models.Responses.Student;
using ExamFlow.Web.Services.Interfaces;

namespace ExamFlow.Web.Services.Implementations;

/// <summary>
/// Service gọi các API Quản trị viên (Tài khoản, Danh mục chuẩn, Kiểm duyệt đề, Báo cáo, Audit Logs).
/// </summary>
public class AdminApiService : IAdminApiService
{
    private readonly IApiClientService _apiClient;

    public AdminApiService(IApiClientService apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<AdminDashboardDto?> GetDashboardAsync()
    {
        return await _apiClient.GetAsync<AdminDashboardDto>("/api/admin/dashboard");
    }

    // --- Người dùng ---

    public async Task<PagedResultDto<UserDto>?> GetUsersAsync(string? keyword = null, string? role = null, int page = 1, int pageSize = 20)
    {
        var endpoint = $"/api/admin/users?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            endpoint += $"&q={Uri.EscapeDataString(keyword)}";
        }
        if (!string.IsNullOrWhiteSpace(role))
        {
            endpoint += $"&role={Uri.EscapeDataString(role)}";
        }

        return await _apiClient.GetAsync<PagedResultDto<UserDto>>(endpoint);
    }

    public async Task<UserDto?> CreateUserAsync(AdminCreateUserRequest request)
    {
        return await _apiClient.PostAsync<AdminCreateUserRequest, UserDto>("/api/admin/users", request);
    }

    public async Task<UserDto?> UpdateUserAsync(int userId, AdminUpdateUserRequest request)
    {
        return await _apiClient.PutAsync<AdminUpdateUserRequest, UserDto>($"/api/admin/users/{userId}", request);
    }

    public async Task UpdateUserStatusAsync(int userId, AdminUserStatusRequest request)
    {
        await _apiClient.PatchAsync<AdminUserStatusRequest, object>($"/api/admin/users/{userId}/status", request);
    }

    // --- Danh mục chuẩn (Môn học & Khối lớp) ---

    public async Task<List<SubjectDto>> GetSubjectsAsync()
    {
        var subjects = await _apiClient.GetAsync<List<SubjectDto>>("/api/admin/subjects");
        return subjects ?? new List<SubjectDto>();
    }

    public async Task<SubjectDto?> CreateSubjectAsync(AdminCategoryRequest request)
    {
        return await _apiClient.PostAsync<AdminCategoryRequest, SubjectDto>("/api/admin/subjects", request);
    }

    public async Task<SubjectDto?> UpdateSubjectAsync(int subjectId, AdminCategoryRequest request)
    {
        return await _apiClient.PutAsync<AdminCategoryRequest, SubjectDto>($"/api/admin/subjects/{subjectId}", request);
    }

    public async Task DeleteSubjectAsync(int subjectId)
    {
        await _apiClient.DeleteAsync($"/api/admin/subjects/{subjectId}");
    }

    public async Task<List<GradeLevelDto>> GetGradeLevelsAsync()
    {
        var gradeLevels = await _apiClient.GetAsync<List<GradeLevelDto>>("/api/admin/grade-levels");
        return gradeLevels ?? new List<GradeLevelDto>();
    }

    public async Task<GradeLevelDto?> CreateGradeLevelAsync(AdminCategoryRequest request)
    {
        return await _apiClient.PostAsync<AdminCategoryRequest, GradeLevelDto>("/api/admin/grade-levels", request);
    }

    public async Task<GradeLevelDto?> UpdateGradeLevelAsync(int gradeLevelId, AdminCategoryRequest request)
    {
        return await _apiClient.PutAsync<AdminCategoryRequest, GradeLevelDto>($"/api/admin/grade-levels/{gradeLevelId}", request);
    }

    public async Task DeleteGradeLevelAsync(int gradeLevelId)
    {
        await _apiClient.DeleteAsync($"/api/admin/grade-levels/{gradeLevelId}");
    }

    // --- Kiểm duyệt, Báo cáo & Audit Logs ---

    public async Task<PagedResultDto<ExamSummaryDto>?> GetPublicExamsAsync(int page = 1, int pageSize = 20)
    {
        var endpoint = $"/api/admin/public-exams?page={page}&pageSize={pageSize}";
        return await _apiClient.GetAsync<PagedResultDto<ExamSummaryDto>>(endpoint);
    }

    public async Task ModerateExamAsync(int examId, AdminModerationRequest request)
    {
        await _apiClient.PatchAsync<AdminModerationRequest, object>($"/api/admin/public-exams/{examId}/moderation", request);
    }

    public async Task<PagedResultDto<ErrorReportDto>?> GetReportsAsync(int page = 1, int pageSize = 20)
    {
        var endpoint = $"/api/admin/reports?page={page}&pageSize={pageSize}";
        return await _apiClient.GetAsync<PagedResultDto<ErrorReportDto>>(endpoint);
    }

    public async Task<ErrorReportDto?> ResolveReportAsync(int reportId, AdminResolveReportRequest request)
    {
        return await _apiClient.PatchAsync<AdminResolveReportRequest, ErrorReportDto>($"/api/admin/reports/{reportId}", request);
    }

    public async Task<PagedResultDto<AuditLogDto>?> GetAuditLogsAsync(int page = 1, int pageSize = 20)
    {
        var endpoint = $"/api/admin/audit-logs?page={page}&pageSize={pageSize}";
        return await _apiClient.GetAsync<PagedResultDto<AuditLogDto>>(endpoint);
    }
}
