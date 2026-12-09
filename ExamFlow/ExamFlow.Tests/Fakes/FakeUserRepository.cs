using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Tests.Fakes;

internal sealed class FakeUserRepository : IUserRepository
{
    public List<User> Items { get; } = new();
    private long _seq = 10;

    public Task<User?> GetByIdAsync(long id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(u => u.Id == id));

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.FirstOrDefault(u => u.Email == email));

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        Task.FromResult(Items.Any(u => u.Email == email));

    public Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        if (user.Id == 0) user.Id = ++_seq;
        Items.Add(user);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
