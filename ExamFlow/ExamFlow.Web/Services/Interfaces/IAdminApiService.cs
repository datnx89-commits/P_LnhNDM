using ExamFlow.Web.Models.Requests.Admin;
using ExamFlow.Web.Models.Responses.Admin;
using ExamFlow.Web.Models.Responses.Auth;
using ExamFlow.Web.Models.Responses.Catalog;
using ExamFlow.Web.Models.Responses.Common;
using ExamFlow.Web.Models.Responses.Lecturer;
using ExamFlow.Web.Models.Responses.Student;

namespace ExamFlow.Web.Services.Interfaces;

public interface IAdminApiService
{
    Task<AdminDashboardDto?> GetDashboardAsync();
    Task<PagedResultDto<UserDto>?> GetUsersAsync(string? keyword = null, string? role = null, int page = 1, int pageSize = 20);
    Task<UserDto?> CreateUserAsync(AdminCreateUserRequest request);
    Task<UserDto?> UpdateUserAsync(int userId, AdminUpdateUserRequest request);
    Task UpdateUserStatusAsync(int userId, AdminUserStatusRequest request);

    Task<List<SubjectDto>> GetSubjectsAsync();
    Task<SubjectDto?> CreateSubjectAsync(AdminCategoryRequest request);
    Task<SubjectDto?> UpdateSubjectAsync(int subjectId, AdminCategoryRequest request);
    Task DeleteSubjectAsync(int subjectId);

    Task<List<GradeLevelDto>> GetGradeLevelsAsync();
    Task<GradeLevelDto?> CreateGradeLevelAsync(AdminCategoryRequest request);
    Task<GradeLevelDto?> UpdateGradeLevelAsync(int gradeLevelId, AdminCategoryRequest request);
    Task DeleteGradeLevelAsync(int gradeLevelId);

    Task<PagedResultDto<ExamSummaryDto>?> GetPublicExamsAsync(int page = 1, int pageSize = 20);
    Task ModerateExamAsync(int examId, AdminModerationRequest request);
    Task<PagedResultDto<ErrorReportDto>?> GetReportsAsync(int page = 1, int pageSize = 20);
    Task<ErrorReportDto?> ResolveReportAsync(int reportId, AdminResolveReportRequest request);
    Task<PagedResultDto<AuditLogDto>?> GetAuditLogsAsync(int page = 1, int pageSize = 20);
}
