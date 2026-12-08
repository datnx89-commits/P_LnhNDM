using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Tests.Fakes;

internal sealed class FakeVerificationTokenRepository : IVerificationTokenRepository
{
    public List<VerificationToken> Items { get; } = new();
    private long _seq = 200;

    public Task AddAsync(VerificationToken token, CancellationToken cancellationToken = default)
    {
        if (token.Id == 0) token.Id = ++_seq;
        Items.Add(token);
        return Task.CompletedTask;
    }

    public Task<VerificationToken?> GetLatestActiveByUserAndPurposeAsync(long userId, string purpose, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items
            .Where(t => t.UserId == userId && t.TokenPurpose == purpose && t.UsedAt == null)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefault());

    public Task InvalidatePendingTokensAsync(long userId, string purpose, DateTime usedAt, CancellationToken cancellationToken = default)
    {
        foreach (var t in Items.Where(x => x.UserId == userId && x.TokenPurpose == purpose && x.UsedAt == null))
            t.UsedAt = usedAt;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
