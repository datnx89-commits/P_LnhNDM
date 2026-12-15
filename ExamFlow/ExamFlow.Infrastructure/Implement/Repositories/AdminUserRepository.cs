using System.Text.Json;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using ExamFlow.Infrastructure.Implement.Utilities;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class AdminUserRepository : IAdminUserRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public AdminUserRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(List<AdminUserDto> Items, int TotalItems)> SearchAsync(
        AdminUserQueryDto query,
        CancellationToken cancellationToken = default)
    {
        (int page, int pageSize) = PaginationHelper.Normalize(query.Page, query.PageSize);

        IQueryable<User> baseQuery = _dbContext.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            string role = query.Role.Trim().ToUpperInvariant();
            baseQuery = baseQuery.Where(u => u.Role == role);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            string status = query.Status.Trim().ToUpperInvariant();
            baseQuery = baseQuery.Where(u => u.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            string keyword = query.Q.Trim().ToLower();
            baseQuery = baseQuery.Where(u =>
                u.FullName.ToLower().Contains(keyword)
                || u.Email.ToLower().Contains(keyword));
        }

        int totalItems = await baseQuery.CountAsync(cancellationToken);

        IOrderedQueryable<User> ordered = (query.Sort ?? "-createdAt").Trim() switch
        {
            "createdAt" => baseQuery.OrderBy(u => u.CreatedAt).ThenBy(u => u.Id),
            "fullName" => baseQuery.OrderBy(u => u.FullName).ThenBy(u => u.Id),
            "-fullName" => baseQuery.OrderByDescending(u => u.FullName).ThenBy(u => u.Id),
            "email" => baseQuery.OrderBy(u => u.Email).ThenBy(u => u.Id),
            "-email" => baseQuery.OrderByDescending(u => u.Email).ThenBy(u => u.Id),
            "role" => baseQuery.OrderBy(u => u.Role).ThenBy(u => u.Id),
            "-role" => baseQuery.OrderByDescending(u => u.Role).ThenBy(u => u.Id),
            "status" => baseQuery.OrderBy(u => u.Status).ThenBy(u => u.Id),
            "-status" => baseQuery.OrderByDescending(u => u.Status).ThenBy(u => u.Id),
            _ => baseQuery.OrderByDescending(u => u.CreatedAt).ThenByDescending(u => u.Id)
        };

        List<AdminUserDto> items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new AdminUserDto
            {
                Id = u.Id,
                Email = u.Email,
                FullName = u.FullName,
                Phone = u.Phone,
                Role = u.Role,
                Status = u.Status,
                TokenVersion = u.TokenVersion,
                EmailVerifiedAt = u.EmailVerifiedAt,
                CreatedAt = u.CreatedAt,
                UpdatedAt = u.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        List<long> lockedUserIds = items
            .Where(u => u.Status == "LOCKED")
            .Select(u => u.Id)
            .ToList();

        if (lockedUserIds.Count > 0)
        {
            var latestLockLogs = await _dbContext.AuditLogs.AsNoTracking()
                .Where(a => a.TargetType == "USER" && a.Action == "LOCK_USER" && lockedUserIds.Contains(a.TargetId))
                .OrderByDescending(a => a.CreatedAt)
                .ThenByDescending(a => a.Id)
                .Select(a => new { a.TargetId, a.DetailsJson })
                .ToListAsync(cancellationToken);

            var reasonMap = new Dictionary<long, string?>();
            foreach (var log in latestLockLogs)
            {
                if (!reasonMap.ContainsKey(log.TargetId))
                {
                    reasonMap[log.TargetId] = ExtractReasonFromJson(log.DetailsJson);
                }
            }

            foreach (AdminUserDto user in items)
            {
                if (user.Status == "LOCKED" && reasonMap.TryGetValue(user.Id, out string? reason))
                {
                    user.LockReason = reason;
                }
            }
        }

        return (items, totalItems);
    }

    public Task<User?> GetByIdReadOnlyAsync(long id, CancellationToken cancellationToken = default)
    {
        return _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public Task<User?> GetByIdForUpdateAsync(long id, CancellationToken cancellationToken = default)
    {
        return _dbContext.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        return _dbContext.Users.AsNoTracking().AnyAsync(u => u.Email == email, cancellationToken);
    }

    public Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.Users.AsNoTracking()
            .CountAsync(u => u.Role == "ADMIN" && u.Status == "ACTIVE", cancellationToken);
    }

    public async Task<bool> HasBlockingReferencesAsync(long userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Folders.AsNoTracking().AnyAsync(f => f.OwnerId == userId, cancellationToken)
            || await _dbContext.Exams.AsNoTracking().AnyAsync(e => e.OwnerId == userId || e.ModeratedBy == userId, cancellationToken)
            || await _dbContext.ExamCollections.AsNoTracking().AnyAsync(c => c.OwnerId == userId, cancellationToken)
            || await _dbContext.HeaderTemplates.AsNoTracking().AnyAsync(h => h.OwnerId == userId, cancellationToken)
            || await _dbContext.PrintLayoutPresets.AsNoTracking().AnyAsync(p => p.OwnerId == userId, cancellationToken)
            || await _dbContext.ExamBookmarks.AsNoTracking().AnyAsync(b => b.StudentId == userId, cancellationToken)
            || await _dbContext.ExamAttempts.AsNoTracking().AnyAsync(a => a.StudentId == userId, cancellationToken)
            || await _dbContext.ExamErrorReports.AsNoTracking().AnyAsync(r => r.ReporterId == userId || r.HandlerId == userId, cancellationToken)
            || await _dbContext.Subjects.AsNoTracking().AnyAsync(s => s.CreatedBy == userId, cancellationToken)
            || await _dbContext.GradeLevels.AsNoTracking().AnyAsync(g => g.CreatedBy == userId, cancellationToken)
            || await _dbContext.AuditLogs.AsNoTracking().AnyAsync(l => l.ActorId == userId, cancellationToken);
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        await _dbContext.Users.AddAsync(user, cancellationToken);
    }

    public void Remove(User user)
    {
        _dbContext.Users.Remove(user);
    }

    private static string? ExtractReasonFromJson(string? detailsJson)
    {
        if (string.IsNullOrWhiteSpace(detailsJson))
        {
            return null;
        }

        try
        {
            using JsonDocument doc = JsonDocument.Parse(detailsJson);
            if (doc.RootElement.TryGetProperty("reason", out JsonElement reasonProp)
                && reasonProp.ValueKind == JsonValueKind.String)
            {
                return LegacyUtf8Repair.Decode(reasonProp.GetString());
            }

            if (doc.RootElement.TryGetProperty("after", out JsonElement afterProp)
                && afterProp.ValueKind == JsonValueKind.Object
                && afterProp.TryGetProperty("reason", out JsonElement nestedReason)
                && nestedReason.ValueKind == JsonValueKind.String)
            {
                return LegacyUtf8Repair.Decode(nestedReason.GetString());
            }
        }
        catch (JsonException)
        {
            // Ignore malformed JSON in legacy rows.
        }

        return null;
    }
}
