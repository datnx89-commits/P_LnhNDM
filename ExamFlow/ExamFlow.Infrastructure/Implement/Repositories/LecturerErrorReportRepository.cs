using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class LecturerErrorReportRepository : ILecturerErrorReportRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public LecturerErrorReportRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<ExamErrorReport>> GetByLecturerAsync(
        long lecturerId,
        string? status,
        long? examId,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ExamErrorReport> query = _dbContext.ExamErrorReports
            .AsNoTracking()
            .Include(r => r.Exam)
            .Include(r => r.Question)
            .Include(r => r.Reporter)
            .Where(r =>
                r.ReportScope == "EXAM_CONTENT" &&
                r.Exam != null &&
                r.Exam.OwnerId == lecturerId &&
                r.Exam.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(status))
        {
            string normalized = status.Trim().ToUpperInvariant();
            query = query.Where(r => r.Status == normalized);
        }

        if (examId.HasValue)
        {
            query = query.Where(r => r.ExamId == examId.Value);
        }

        return query
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<ExamErrorReport?> GetByIdForLecturerAsync(long reportId, long lecturerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.ExamErrorReports
            .Include(r => r.Exam)
            .Include(r => r.Question)
            .Include(r => r.Reporter)
            .FirstOrDefaultAsync(r =>
                r.Id == reportId &&
                r.ReportScope == "EXAM_CONTENT" &&
                r.Exam != null &&
                r.Exam.OwnerId == lecturerId,
                cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
