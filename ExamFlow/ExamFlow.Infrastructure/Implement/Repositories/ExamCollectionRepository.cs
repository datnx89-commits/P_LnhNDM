using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class ExamCollectionRepository : IExamCollectionRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public ExamCollectionRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<ExamCollection>> GetActiveByOwnerAsync(long ownerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.ExamCollections
            .AsNoTracking()
            .Include(c => c.Subject)
            .Include(c => c.GradeLevel)
            .Include(c => c.ExamCollectionItems)
            .Where(c => c.OwnerId == ownerId && c.DeletedAt == null)
            .OrderByDescending(c => c.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<ExamCollection?> GetByIdForOwnerAsync(
        long id,
        long ownerId,
        bool includeItems = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ExamCollection> query = _dbContext.ExamCollections
            .Include(c => c.Subject)
            .Include(c => c.GradeLevel)
            .Where(c => c.Id == id && c.OwnerId == ownerId && c.DeletedAt == null);

        if (includeItems)
        {
            query = query
                .Include(c => c.ExamCollectionItems)
                .ThenInclude(i => i.Exam);
        }

        return query.FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<Exam>> GetPublicExamsByIdsForOwnerAsync(
        long ownerId,
        List<long> examIds,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Exams
            .AsNoTracking()
            .Where(e =>
                e.OwnerId == ownerId &&
                e.DeletedAt == null &&
                e.Visibility == "PUBLIC" &&
                examIds.Contains(e.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(ExamCollection collection, CancellationToken cancellationToken = default)
    {
        await _dbContext.ExamCollections.AddAsync(collection, cancellationToken);
    }

    public void RemoveItems(IEnumerable<ExamCollectionItem> items)
    {
        _dbContext.ExamCollectionItems.RemoveRange(items);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
