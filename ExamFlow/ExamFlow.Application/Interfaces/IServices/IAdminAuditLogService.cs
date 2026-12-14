using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IAdminAuditLogService
{
    Task<PagedResultDto<AdminAuditLogDto>> GetAuditLogsAsync(
        AdminAuditLogQueryDto query,
        CancellationToken cancellationToken = default);
}
