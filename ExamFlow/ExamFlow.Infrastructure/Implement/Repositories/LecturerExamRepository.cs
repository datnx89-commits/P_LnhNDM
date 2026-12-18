using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class LecturerExamRepository : ILecturerExamRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public LecturerExamRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<Exam>> GetActiveByOwnerAsync(long ownerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Exams
            .AsNoTracking()
            .Where(e => e.OwnerId == ownerId && e.DeletedAt == null)
            .OrderByDescending(e => e.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<Exam?> GetByIdForOwnerAsync(
        long id,
        long ownerId,
        bool includeQuestions = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Exam> query = _dbContext.Exams
            .Where(e => e.Id == id && e.OwnerId == ownerId && e.DeletedAt == null);

        if (includeQuestions)
        {
            // Tách truy vấn để tránh lặp lại cột raw_source_text (NVARCHAR(MAX)) trên từng dòng option gây chậm/timeout với đề nhiều câu.
            query = query
                .Include(e => e.ExamQuestions)
                .ThenInclude(q => q.QuestionOptions)
                .AsSplitQuery();
        }

        return query.FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<Exam>> GetByIdsForOwnerAsync(List<long> ids, long ownerId, CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return Task.FromResult(new List<Exam>());
        }

        return _dbContext.Exams
            .Where(e => ids.Contains(e.Id) && e.OwnerId == ownerId && e.DeletedAt == null)
            .ToListAsync(cancellationToken);
    }

    public async Task<Dictionary<long, double>> GetAverageScoresByExamIdsAsync(
        List<long> examIds,
        CancellationToken cancellationToken = default)
    {
        if (examIds.Count == 0)
        {
            return new Dictionary<long, double>();
        }

        var rows = await _dbContext.ExamAttempts
            .AsNoTracking()
            .Where(a =>
                examIds.Contains(a.ExamId) &&
                a.Status == "SUBMITTED" &&
                a.ScorePercentage != null)
            .GroupBy(a => a.ExamId)
            .Select(g => new { ExamId = g.Key, Avg = g.Average(x => (double)x.ScorePercentage!) })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(x => x.ExamId, x => Math.Round(x.Avg, 1));
    }

    public Task<List<AttemptAnswer>> GetSubmittedAnswersByExamIdAsync(long examId, CancellationToken cancellationToken = default)
    {
        return _dbContext.AttemptAnswers
            .AsNoTracking()
            .Where(a => a.Attempt.ExamId == examId && a.Attempt.Status == "SUBMITTED")
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Exam exam, CancellationToken cancellationToken = default)
    {
        await _dbContext.Exams.AddAsync(exam, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
