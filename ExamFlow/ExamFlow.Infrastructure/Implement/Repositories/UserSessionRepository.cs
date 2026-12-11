using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class UserSessionRepository : IUserSessionRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public UserSessionRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<UserSession?> GetByRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken = default)
    {
        return _dbContext.UserSessions
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.RefreshTokenHash == refreshTokenHash, cancellationToken);
    }

    public async Task AddAsync(UserSession session, CancellationToken cancellationToken = default)
    {
        await _dbContext.UserSessions.AddAsync(session, cancellationToken);
    }

    public async Task RevokeAllByUserIdAsync(long userId, DateTime revokedAtUtc, CancellationToken cancellationToken = default)
    {
        List<UserSession> activeSessions = await _dbContext.UserSessions
            .Where(s => s.UserId == userId && s.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (UserSession session in activeSessions)
        {
            session.RevokedAt = revokedAtUtc;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
