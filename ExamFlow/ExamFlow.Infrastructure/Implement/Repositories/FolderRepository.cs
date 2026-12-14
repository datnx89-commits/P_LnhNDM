using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class FolderRepository : IFolderRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public FolderRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<Folder>> GetActiveByOwnerAsync(long ownerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Folders
            .Include(f => f.Subject)
            .Include(f => f.GradeLevel)
            .Where(f => f.OwnerId == ownerId && f.DeletedAt == null)
            .OrderBy(f => f.Level)
            .ThenBy(f => f.SortOrder)
            .ThenBy(f => f.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<Folder?> GetByIdForOwnerAsync(
        long id,
        long ownerId,
        bool includeDeleted = false,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Folder> query = _dbContext.Folders
            .Include(f => f.Subject)
            .Include(f => f.GradeLevel)
            .Where(f => f.Id == id && f.OwnerId == ownerId);

        if (!includeDeleted)
        {
            query = query.Where(f => f.DeletedAt == null);
        }

        return query.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Dictionary<long, int>> GetActiveExamCountsByOwnerAsync(long ownerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Exams
            .AsNoTracking()
            .Where(e => e.OwnerId == ownerId && e.DeletedAt == null)
            .GroupBy(e => e.FolderId)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), cancellationToken);
    }

    public Task<List<Exam>> GetActiveExamsInFoldersAsync(long ownerId, List<long> folderIds, CancellationToken cancellationToken = default)
    {
        return _dbContext.Exams
            .Where(e => e.OwnerId == ownerId && e.DeletedAt == null && folderIds.Contains(e.FolderId))
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Folder folder, CancellationToken cancellationToken = default)
    {
        await _dbContext.Folders.AddAsync(folder, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
