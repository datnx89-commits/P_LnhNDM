using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IUserOauthAccountRepository
{
    Task<UserOauthAccount?> GetByProviderAsync(string provider, string providerUserId, CancellationToken cancellationToken = default);
    Task<UserOauthAccount?> GetByUserAndProviderAsync(long userId, string provider, CancellationToken cancellationToken = default);
    Task AddAsync(UserOauthAccount oauthAccount, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
