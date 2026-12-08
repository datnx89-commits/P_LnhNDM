using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IVerificationTokenRepository
{
    Task AddAsync(VerificationToken token, CancellationToken cancellationToken = default);
    Task<VerificationToken?> GetLatestActiveByUserAndPurposeAsync(long userId, string purpose, CancellationToken cancellationToken = default);
    Task InvalidatePendingTokensAsync(long userId, string purpose, DateTime usedAt, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
