using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore.Storage;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class AdminUnitOfWork : IAdminUnitOfWork
{
    private readonly ExamFlowDbContext _dbContext;

    public AdminUnitOfWork(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default)
    {
        await using IDbContextTransaction transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await operation(cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
