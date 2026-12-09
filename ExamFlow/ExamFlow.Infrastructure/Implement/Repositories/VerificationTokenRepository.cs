using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class VerificationTokenRepository : IVerificationTokenRepository
{
    private readonly ExamFlowDbContext _context;

    public VerificationTokenRepository(ExamFlowDbContext context)
    {
        _context = context;
    }

    public Task AddAsync(VerificationToken token, CancellationToken cancellationToken = default) =>
        _context.VerificationTokens.AddAsync(token, cancellationToken).AsTask();

    public Task<VerificationToken?> GetLatestActiveByUserAndPurposeAsync(long userId, string purpose, CancellationToken cancellationToken = default) =>
        _context.VerificationTokens
            .Where(t => t.UserId == userId && t.TokenPurpose == purpose && t.UsedAt == null)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task InvalidatePendingTokensAsync(long userId, string purpose, DateTime usedAt, CancellationToken cancellationToken = default)
    {
        var pending = await _context.VerificationTokens
            .Where(t => t.UserId == userId && t.TokenPurpose == purpose && t.UsedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var item in pending)
        {
            item.UsedAt = usedAt;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
