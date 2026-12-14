using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;

namespace ExamFlow.Infrastructure.Implement.Services;

public class AdminAuditLogService : IAdminAuditLogService
{
    private readonly IAuditLogRepository _auditLogRepository;

    public AdminAuditLogService(IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    public async Task<PagedResultDto<AdminAuditLogDto>> GetAuditLogsAsync(
        AdminAuditLogQueryDto query,
        CancellationToken cancellationToken = default)
    {
        (int page, int pageSize) = PaginationHelper.Normalize(query.Page, query.PageSize);
        var normalizedQuery = new AdminAuditLogQueryDto
        {
            ActorId = query.ActorId,
            Action = query.Action,
            TargetType = query.TargetType,
            Q = query.Q,
            From = query.From,
            To = query.To,
            Page = page,
            PageSize = pageSize,
            Sort = query.Sort
        };

        var (items, totalItems, meta) = await _auditLogRepository.SearchAsync(normalizedQuery, cancellationToken);
        return PaginationHelper.CreateResult(items, page, pageSize, totalItems, meta);
    }
}
