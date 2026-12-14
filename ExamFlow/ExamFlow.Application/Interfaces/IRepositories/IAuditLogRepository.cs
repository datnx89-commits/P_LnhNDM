using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IAuditLogRepository
{
    Task<(List<AdminAuditLogDto> Items, int TotalItems, AdminAuditLogMetaDto Meta)> SearchAsync(
        AdminAuditLogQueryDto query,
        CancellationToken cancellationToken = default);

    Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default);
}
