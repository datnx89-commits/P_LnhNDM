using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class AdminDashboardRepository : IAdminDashboardRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public AdminDashboardRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<AdminDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        int totalLecturers = await _dbContext.Users.AsNoTracking()
            .CountAsync(u => u.Role == "LECTURER", cancellationToken);
        int totalStudents = await _dbContext.Users.AsNoTracking()
            .CountAsync(u => u.Role == "STUDENT", cancellationToken);
        int totalUsers = await _dbContext.Users.AsNoTracking()
            .CountAsync(cancellationToken);

        int totalExams = await _dbContext.Exams.AsNoTracking()
            .CountAsync(e => e.DeletedAt == null, cancellationToken);
        int publicExams = await _dbContext.Exams.AsNoTracking()
            .CountAsync(e => e.DeletedAt == null && e.Visibility == "PUBLIC" && !e.IsModeratedHidden, cancellationToken);

        int pendingReports = await _dbContext.ExamErrorReports.AsNoTracking()
            .CountAsync(
                r => r.ReportScope == AdminErrorReportRepository.ScopeViolationOrSystem && r.Status == "PENDING",
                cancellationToken);

        var folderNodes = await _dbContext.Folders.AsNoTracking()
            .Select(f => new AdminModerationRepository.FolderNodeInfo(
                f.Id,
                f.ParentId,
                f.SubjectId,
                f.Subject != null ? f.Subject.Name : null,
                f.GradeLevelId,
                f.GradeLevel != null ? f.GradeLevel.Name : null))
            .ToListAsync(cancellationToken);

        var folderMap = folderNodes.ToDictionary(f => f.Id);

        List<long> examFolderIds = await _dbContext.Exams.AsNoTracking()
            .Where(e => e.DeletedAt == null)
            .Select(e => e.FolderId)
            .ToListAsync(cancellationToken);

        var subjectCounts = new Dictionary<long, (string Name, int Count)>();
        foreach (long folderId in examFolderIds)
        {
            var meta = AdminModerationRepository.ResolveFolderMetadata(folderId, folderMap);
            if (meta.SubjectId.HasValue && !string.IsNullOrWhiteSpace(meta.SubjectName))
            {
                long sid = meta.SubjectId.Value;
                subjectCounts[sid] = subjectCounts.TryGetValue(sid, out var existing)
                    ? (existing.Name, existing.Count + 1)
                    : (meta.SubjectName, 1);
            }
        }

        List<AdminSubjectDistributionDto> distribution = subjectCounts
            .Select(kvp => new AdminSubjectDistributionDto
            {
                SubjectId = kvp.Key,
                Name = kvp.Value.Name,
                ExamCount = kvp.Value.Count
            })
            .OrderByDescending(x => x.ExamCount)
            .ThenBy(x => x.Name)
            .Take(6)
            .ToList();

        List<AdminAuditLogDto> recentLogs = await _dbContext.AuditLogs.AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .ThenByDescending(a => a.Id)
            .Take(5)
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

        return new AdminDashboardDto
        {
            TotalLecturers = totalLecturers,
            TotalStudents = totalStudents,
            TotalUsers = totalUsers,
            TotalExams = totalExams,
            PublicExams = publicExams,
            PendingReports = pendingReports,
            SubjectDistribution = distribution,
            RecentAuditLogs = recentLogs
        };
    }
}
