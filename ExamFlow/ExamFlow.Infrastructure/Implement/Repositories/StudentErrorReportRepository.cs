using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class StudentErrorReportRepository : IStudentErrorReportRepository
{
    private const string PendingStatus = "PENDING";

    private readonly ExamFlowDbContext _context;

    public StudentErrorReportRepository(ExamFlowDbContext context)
    {
        _context = context;
    }

    public async Task<(List<ExamErrorReport> Items, int TotalCount)> GetByReporterAsync(
        long reporterId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ExamErrorReports
            .AsNoTracking()
            .Include(r => r.Exam)
            .Include(r => r.Question)
            .Where(r => r.ReporterId == reporterId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalized = status.Trim().ToUpperInvariant();
            query = query.Where(r => r.Status == normalized);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 100);

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<bool> HasPendingReportAsync(
        long reporterId,
        long? examId,
        long? questionId,
        CancellationToken cancellationToken = default)
    {
        return await _context.ExamErrorReports
            .AsNoTracking()
            .AnyAsync(r => r.ReporterId == reporterId &&
                           r.ExamId == examId &&
                           r.QuestionId == questionId &&
                           r.Status == PendingStatus,
                cancellationToken);
    }

    public async Task<bool> QuestionBelongsToExamAsync(
        long examId,
        long questionId,
        CancellationToken cancellationToken = default)
    {
        return await _context.ExamQuestions
            .AsNoTracking()
            .AnyAsync(q => q.Id == questionId && q.ExamId == examId, cancellationToken);
    }

    public async Task AddReportAsync(
        ExamErrorReport report,
        Notification? notification,
        CancellationToken cancellationToken = default)
    {
        _context.ExamErrorReports.Add(report);
        if (notification is not null)
        {
            _context.Notifications.Add(notification);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
