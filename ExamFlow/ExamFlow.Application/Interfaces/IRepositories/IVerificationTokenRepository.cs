using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IVerificationTokenRepository
{
    Task<VerificationToken?> GetLatestActiveAsync(long userId, string purpose, CancellationToken cancellationToken = default);

    Task<VerificationToken?> GetValidTokenAsync(long userId, string purpose, string tokenHash, DateTime nowUtc, CancellationToken cancellationToken = default);

    Task AddAsync(VerificationToken token, CancellationToken cancellationToken = default);

    Task InvalidateUnusedAsync(long userId, string purpose, DateTime nowUtc, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
