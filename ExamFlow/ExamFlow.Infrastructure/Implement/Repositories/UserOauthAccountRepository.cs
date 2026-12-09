using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class UserOauthAccountRepository : IUserOauthAccountRepository
{
    private readonly ExamFlowDbContext _context;

    public UserOauthAccountRepository(ExamFlowDbContext context)
    {
        _context = context;
    }

    public Task<UserOauthAccount?> GetByProviderAsync(string provider, string providerUserId, CancellationToken cancellationToken = default) =>
        _context.UserOauthAccounts
            .Include(x => x.User)
            .FirstOrDefaultAsync(x => x.Provider == provider && x.ProviderUserId == providerUserId, cancellationToken);

    public Task<UserOauthAccount?> GetByUserAndProviderAsync(long userId, string provider, CancellationToken cancellationToken = default) =>
        _context.UserOauthAccounts
            .FirstOrDefaultAsync(x => x.UserId == userId && x.Provider == provider, cancellationToken);

    public Task AddAsync(UserOauthAccount oauthAccount, CancellationToken cancellationToken = default) =>
        _context.UserOauthAccounts.AddAsync(oauthAccount, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
