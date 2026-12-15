using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public NotificationRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(List<Notification> Items, int TotalItems, int UnreadCount)> GetByUserIdAsync(
        long userId,
        bool? isRead,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Notification> baseQuery = _dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId);

        int unreadCount = await baseQuery.CountAsync(n => !n.IsRead, cancellationToken);

        IQueryable<Notification> filteredQuery = isRead.HasValue
            ? baseQuery.Where(n => n.IsRead == isRead.Value)
            : baseQuery;

        int totalItems = await filteredQuery.CountAsync(cancellationToken);

        List<Notification> items = await filteredQuery
            .OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalItems, unreadCount);
    }

    public Task<Notification?> GetByIdForUserAsync(long id, long userId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, cancellationToken);
    }

    public Task<int> GetUnreadCountAsync(long userId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Notifications
            .AsNoTracking()
            .CountAsync(n => n.UserId == userId && !n.IsRead, cancellationToken);
    }

    public async Task MarkAllReadAsync(long userId, DateTime readAtUtc, CancellationToken cancellationToken = default)
    {
        List<Notification> unreadItems = await _dbContext.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(cancellationToken);

        foreach (Notification item in unreadItems)
        {
            item.IsRead = true;
            item.ReadAt = readAtUtc;
        }
    }

    public void Remove(Notification notification)
    {
        _dbContext.Notifications.Remove(notification);
    }

    public async Task<int> DeleteReadByUserAsync(long userId, CancellationToken cancellationToken = default)
    {
        List<Notification> readItems = await _dbContext.Notifications
            .Where(n => n.UserId == userId && n.IsRead)
            .ToListAsync(cancellationToken);

        if (readItems.Count > 0)
        {
            _dbContext.Notifications.RemoveRange(readItems);
        }

        return readItems.Count;
    }

    public async Task AddAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        await _dbContext.Notifications.AddAsync(notification, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
