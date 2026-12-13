using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IUserOauthAccountRepository
{
    Task<UserOauthAccount?> GetByProviderAsync(string provider, string providerUserId, CancellationToken cancellationToken = default);

    Task<UserOauthAccount?> GetByUserIdAndProviderAsync(long userId, string provider, CancellationToken cancellationToken = default);

    Task AddAsync(UserOauthAccount account, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
