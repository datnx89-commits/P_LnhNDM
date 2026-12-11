using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class VerificationTokenRepository : IVerificationTokenRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public VerificationTokenRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<VerificationToken?> GetLatestActiveAsync(long userId, string purpose, CancellationToken cancellationToken = default)
    {
        return _dbContext.VerificationTokens
            .AsNoTracking()
            .Where(t => t.UserId == userId && t.TokenPurpose == purpose && t.UsedAt == null)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<VerificationToken?> GetValidTokenAsync(
        long userId,
        string purpose,
        string tokenHash,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.VerificationTokens
            .Where(t =>
                t.UserId == userId &&
                t.TokenPurpose == purpose &&
                t.TokenHash == tokenHash &&
                t.UsedAt == null &&
                t.ExpiresAt > nowUtc)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(VerificationToken token, CancellationToken cancellationToken = default)
    {
        await _dbContext.VerificationTokens.AddAsync(token, cancellationToken);
    }

    public async Task InvalidateUnusedAsync(long userId, string purpose, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        List<VerificationToken> unusedTokens = await _dbContext.VerificationTokens
            .Where(t => t.UserId == userId && t.TokenPurpose == purpose && t.UsedAt == null)
            .ToListAsync(cancellationToken);

        foreach (VerificationToken token in unusedTokens)
        {
            token.UsedAt = nowUtc;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
