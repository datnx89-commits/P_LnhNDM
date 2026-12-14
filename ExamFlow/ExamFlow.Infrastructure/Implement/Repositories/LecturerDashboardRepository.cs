using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class LecturerDashboardRepository : ILecturerDashboardRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public LecturerDashboardRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<Folder>> GetActiveFoldersAsync(long ownerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Folders
            .AsNoTracking()
            .Include(f => f.Subject)
            .Where(f => f.OwnerId == ownerId && f.DeletedAt == null)
            .ToListAsync(cancellationToken);
    }

    public Task<List<Exam>> GetActiveExamsAsync(long ownerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Exams
            .AsNoTracking()
            .Where(e => e.OwnerId == ownerId && e.DeletedAt == null)
            .OrderByDescending(e => e.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<List<ExamErrorReport>> GetPendingExamReportsAsync(long ownerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.ExamErrorReports
            .AsNoTracking()
            .Include(r => r.Exam)
            .Where(r =>
                r.ReportScope == "EXAM_CONTENT" &&
                r.Status == "PENDING" &&
                r.Exam != null &&
                r.Exam.OwnerId == ownerId &&
                r.Exam.DeletedAt == null)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}
