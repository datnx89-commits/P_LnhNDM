using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Tests.Fakes;

internal sealed class FakeUserSessionRepository : IUserSessionRepository
{
    private readonly FakeUserRepository _users;
    public List<UserSession> Items { get; } = new();
    private long _seq = 100;

    public FakeUserSessionRepository(FakeUserRepository users)
    {
        _users = users;
    }

    public Task AddAsync(UserSession session, CancellationToken cancellationToken = default)
    {
        if (session.Id == 0) session.Id = ++_seq;
        if (session.User is null)
            session.User = _users.Items.FirstOrDefault(u => u.Id == session.UserId)!;
        Items.Add(session);
        return Task.CompletedTask;
    }

    public Task<UserSession?> GetByRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(s => s.RefreshTokenHash == refreshTokenHash));

    public Task RevokeAllByUserIdAsync(long userId, DateTime revokedAt, CancellationToken cancellationToken = default)
    {
        foreach (var s in Items.Where(x => x.UserId == userId && x.RevokedAt == null))
            s.RevokedAt = revokedAt;
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
