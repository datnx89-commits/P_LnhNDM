using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Tests.Fakes;

internal sealed class FakeUserOauthAccountRepository : IUserOauthAccountRepository
{
    private readonly FakeUserRepository _users;
    private long _seq = 1;

    public List<UserOauthAccount> Items { get; } = new();

    public FakeUserOauthAccountRepository(FakeUserRepository users)
    {
        _users = users;
    }

    public Task<UserOauthAccount?> GetByProviderAsync(string provider, string providerUserId, CancellationToken cancellationToken = default)
    {
        var item = Items.FirstOrDefault(x => x.Provider == provider && x.ProviderUserId == providerUserId);
        if (item is not null && item.User is null)
            item.User = _users.Items.First(u => u.Id == item.UserId);
        return Task.FromResult(item);
    }

    public Task<UserOauthAccount?> GetByUserAndProviderAsync(long userId, string provider, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(x => x.UserId == userId && x.Provider == provider));

    public Task AddAsync(UserOauthAccount oauthAccount, CancellationToken cancellationToken = default)
    {
        if (oauthAccount.Id == 0) oauthAccount.Id = ++_seq;
        Items.Add(oauthAccount);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
