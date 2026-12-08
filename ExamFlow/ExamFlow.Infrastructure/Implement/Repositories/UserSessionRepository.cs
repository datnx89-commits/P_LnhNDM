using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class UserSessionRepository : IUserSessionRepository
{
    private readonly ExamFlowDbContext _context;

    public UserSessionRepository(ExamFlowDbContext context)
    {
        _context = context;
    }

    public Task AddAsync(UserSession session, CancellationToken cancellationToken = default) =>
        _context.UserSessions.AddAsync(session, cancellationToken).AsTask();

    public Task<UserSession?> GetByRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken = default) =>
        _context.UserSessions
            .Include(s => s.User)
            .FirstOrDefaultAsync(s => s.RefreshTokenHash == refreshTokenHash, cancellationToken);

    public async Task RevokeAllByUserIdAsync(long userId, DateTime revokedAt, CancellationToken cancellationToken = default)
    {
        var activeSessions = await _context.UserSessions
            .Where(s => s.UserId == userId && s.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var session in activeSessions)
        {
            session.RevokedAt = revokedAt;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _context.SaveChangesAsync(cancellationToken);
}
