using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public AuditLogRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(List<AdminAuditLogDto> Items, int TotalItems, AdminAuditLogMetaDto Meta)> SearchAsync(
        AdminAuditLogQueryDto query,
        CancellationToken cancellationToken = default)
    {
        (int page, int pageSize) = PaginationHelper.Normalize(query.Page, query.PageSize);

        IQueryable<AuditLog> baseQuery = _dbContext.AuditLogs.AsNoTracking();

        if (query.ActorId.HasValue)
        {
            baseQuery = baseQuery.Where(a => a.ActorId == query.ActorId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Action))
        {
            string action = query.Action.Trim().ToUpperInvariant();
            baseQuery = baseQuery.Where(a => a.Action == action);
        }

        if (!string.IsNullOrWhiteSpace(query.TargetType))
        {
            string targetType = query.TargetType.Trim().ToUpperInvariant();
            baseQuery = baseQuery.Where(a => a.TargetType == targetType);
        }

        if (query.From.HasValue)
        {
            DateTime fromUtc = DateTime.SpecifyKind(query.From.Value, DateTimeKind.Utc);
            baseQuery = baseQuery.Where(a => a.CreatedAt >= fromUtc);
        }

        if (query.To.HasValue)
        {
            DateTime toUtc = DateTime.SpecifyKind(query.To.Value, DateTimeKind.Utc);
            baseQuery = baseQuery.Where(a => a.CreatedAt <= toUtc);
        }

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            string keyword = query.Q.Trim().ToLower();
            baseQuery = baseQuery.Where(a =>
                a.Actor.FullName.ToLower().Contains(keyword)
                || a.Action.ToLower().Contains(keyword)
                || a.TargetType.ToLower().Contains(keyword)
                || (a.IpAddress != null && a.IpAddress.ToLower().Contains(keyword))
                || a.TargetId.ToString().Contains(keyword));
        }

        int totalItems = await baseQuery.CountAsync(cancellationToken);

        IOrderedQueryable<AuditLog> ordered = (query.Sort ?? "-createdAt").Trim() switch
        {
            "createdAt" => baseQuery.OrderBy(a => a.CreatedAt).ThenBy(a => a.Id),
            "action" => baseQuery.OrderBy(a => a.Action).ThenByDescending(a => a.CreatedAt),
            "-action" => baseQuery.OrderByDescending(a => a.Action).ThenByDescending(a => a.CreatedAt),
            "targetType" => baseQuery.OrderBy(a => a.TargetType).ThenByDescending(a => a.CreatedAt),
            "-targetType" => baseQuery.OrderByDescending(a => a.TargetType).ThenByDescending(a => a.CreatedAt),
            _ => baseQuery.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
        };

        List<AdminAuditLogDto> items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AdminAuditLogDto
            {
                Id = a.Id,
                ActorId = a.ActorId,
                ActorName = a.Actor.FullName,
                Action = a.Action,
                TargetType = a.TargetType,
                TargetId = a.TargetId,
                DetailsJson = a.DetailsJson,
                IpAddress = a.IpAddress,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync(cancellationToken);

        List<string> actions = await _dbContext.AuditLogs.AsNoTracking()
            .Select(a => a.Action)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(cancellationToken);

        List<string> targetTypes = await _dbContext.AuditLogs.AsNoTracking()
            .Select(a => a.TargetType)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(cancellationToken);

        return (items, totalItems, new AdminAuditLogMetaDto
        {
            Actions = actions,
            TargetTypes = targetTypes
        });
    }

    public async Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
    {
        await _dbContext.AuditLogs.AddAsync(auditLog, cancellationToken);
    }
}
