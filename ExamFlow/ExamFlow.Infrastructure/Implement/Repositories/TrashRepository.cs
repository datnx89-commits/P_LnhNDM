using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class TrashRepository : ITrashRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public TrashRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<Folder>> GetDeletedFoldersAsync(long ownerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Folders
            .Where(f => f.OwnerId == ownerId && f.DeletedAt != null)
            .OrderByDescending(f => f.DeletedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<List<Exam>> GetDeletedExamsAsync(long ownerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Exams
            .Where(e => e.OwnerId == ownerId && e.DeletedAt != null)
            .OrderByDescending(e => e.DeletedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<List<ExamCollection>> GetDeletedCollectionsAsync(long ownerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.ExamCollections
            .Where(c => c.OwnerId == ownerId && c.DeletedAt != null)
            .OrderByDescending(c => c.DeletedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<Folder?> GetDeletedFolderByIdAsync(long id, long ownerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Folders
            .FirstOrDefaultAsync(f => f.Id == id && f.OwnerId == ownerId && f.DeletedAt != null, cancellationToken);
    }

    public Task<Exam?> GetDeletedExamByIdAsync(long id, long ownerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Exams
            .FirstOrDefaultAsync(e => e.Id == id && e.OwnerId == ownerId && e.DeletedAt != null, cancellationToken);
    }

    public Task<ExamCollection?> GetDeletedCollectionByIdAsync(long id, long ownerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.ExamCollections
            .FirstOrDefaultAsync(c => c.Id == id && c.OwnerId == ownerId && c.DeletedAt != null, cancellationToken);
    }

    public Task<bool> FolderExistsActiveAsync(long folderId, long ownerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Folders
            .AsNoTracking()
            .AnyAsync(f => f.Id == folderId && f.OwnerId == ownerId && f.DeletedAt == null, cancellationToken);
    }

    public async Task HardDeleteExamAsync(long examId, CancellationToken cancellationToken = default)
    {
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"EXEC dbo.sp_hard_delete_exam @exam_id = {examId}",
            cancellationToken);

        // Gỡ hoàn toàn Exam khỏi navigation Folder.Exams và ChangeTracker sau khi xóa bằng SQL thuần.
        var tracked = _dbContext.ChangeTracker.Entries<Exam>().FirstOrDefault(e => e.Entity.Id == examId);
        if (tracked is not null)
        {
            tracked.Entity.Folder?.Exams.Remove(tracked.Entity);
            tracked.Entity.Folder = null!;
            tracked.State = EntityState.Detached;
        }
    }

    public void RemoveFolder(Folder folder)
    {
        _dbContext.Folders.Remove(folder);
    }

    public void RemoveCollection(ExamCollection collection)
    {
        _dbContext.ExamCollections.Remove(collection);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
