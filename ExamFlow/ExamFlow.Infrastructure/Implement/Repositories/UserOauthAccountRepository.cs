using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class UserOauthAccountRepository : IUserOauthAccountRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public UserOauthAccountRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<UserOauthAccount?> GetByProviderAsync(string provider, string providerUserId, CancellationToken cancellationToken = default)
    {
        return _dbContext.UserOauthAccounts
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Provider == provider && a.ProviderUserId == providerUserId, cancellationToken);
    }

    public Task<UserOauthAccount?> GetByUserIdAndProviderAsync(long userId, string provider, CancellationToken cancellationToken = default)
    {
        return _dbContext.UserOauthAccounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.UserId == userId && a.Provider == provider, cancellationToken);
    }

    public async Task AddAsync(UserOauthAccount account, CancellationToken cancellationToken = default)
    {
        await _dbContext.UserOauthAccounts.AddAsync(account, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
