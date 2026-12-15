using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface INotificationRepository
{
    Task<(List<Notification> Items, int TotalItems, int UnreadCount)> GetByUserIdAsync(
        long userId,
        bool? isRead,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Notification?> GetByIdForUserAsync(long id, long userId, CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(long userId, CancellationToken cancellationToken = default);

    Task MarkAllReadAsync(long userId, DateTime readAtUtc, CancellationToken cancellationToken = default);

    void Remove(Notification notification);

    Task<int> DeleteReadByUserAsync(long userId, CancellationToken cancellationToken = default);

    Task AddAsync(Notification notification, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
