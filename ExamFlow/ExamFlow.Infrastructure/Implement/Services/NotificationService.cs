using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Notifications;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;

    public NotificationService(INotificationRepository notificationRepository)
    {
        _notificationRepository = notificationRepository;
    }

    public async Task<PagedResultDto<NotificationItemDto>> GetMyNotificationsAsync(
        long userId,
        bool? isRead,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        int safePage = page < 1 ? 1 : page;
        int safePageSize = pageSize < 1 ? 20 : Math.Min(pageSize, 100);

        var (items, totalItems, unreadCount) = await _notificationRepository.GetByUserIdAsync(
            userId,
            isRead,
            safePage,
            safePageSize,
            cancellationToken);

        int totalPages = totalItems == 0 ? 0 : (int)Math.Ceiling(totalItems / (double)safePageSize);

        return new PagedResultDto<NotificationItemDto>
        {
            Items = items.Select(n => new NotificationItemDto
            {
                Id = n.Id,
                Type = n.Type,
                Title = n.Title,
                Message = n.Message,
                ReferenceType = n.ReferenceType,
                ReferenceId = n.ReferenceId,
                IsRead = n.IsRead,
                ReadAt = n.ReadAt,
                CreatedAt = n.CreatedAt
            }).ToList(),
            Pagination = new PaginationDto
            {
                Page = safePage,
                PageSize = safePageSize,
                TotalItems = totalItems,
                TotalPages = totalPages
            },
            Meta = new NotificationMetaDto
            {
                UnreadCount = unreadCount
            }
        };
    }

    public async Task<UnreadCountResponseDto> GetUnreadCountAsync(long userId, CancellationToken cancellationToken = default)
    {
        int count = await _notificationRepository.GetUnreadCountAsync(userId, cancellationToken);
        return new UnreadCountResponseDto { UnreadCount = count };
    }

    public async Task<NotificationItemDto> GetByIdAsync(long userId, long notificationId, CancellationToken cancellationToken = default)
    {
        Notification? notification = await _notificationRepository.GetByIdForUserAsync(notificationId, userId, cancellationToken);
        if (notification is null)
        {
            throw new AppException(404, "Không tìm thấy thông báo.");
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await _notificationRepository.SaveChangesAsync(cancellationToken);
        }

        return new NotificationItemDto
        {
            Id = notification.Id,
            Type = notification.Type,
            Title = notification.Title,
            Message = notification.Message,
            ReferenceType = notification.ReferenceType,
            ReferenceId = notification.ReferenceId,
            IsRead = notification.IsRead,
            ReadAt = notification.ReadAt,
            CreatedAt = notification.CreatedAt
        };
    }

    public async Task MarkAsReadAsync(long userId, long notificationId, CancellationToken cancellationToken = default)
    {
        Notification? notification = await _notificationRepository.GetByIdForUserAsync(notificationId, userId, cancellationToken);
        if (notification is null)
        {
            throw new AppException(404, "Không tìm thấy thông báo.");
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await _notificationRepository.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task MarkAllAsReadAsync(long userId, CancellationToken cancellationToken = default)
    {
        await _notificationRepository.MarkAllReadAsync(userId, DateTime.UtcNow, cancellationToken);
        await _notificationRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(long userId, long notificationId, CancellationToken cancellationToken = default)
    {
        Notification? notification = await _notificationRepository.GetByIdForUserAsync(notificationId, userId, cancellationToken);
        if (notification is null)
        {
            throw new AppException(404, "Không tìm thấy thông báo.");
        }

        _notificationRepository.Remove(notification);
        await _notificationRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task<DeleteNotificationsResultDto> DeleteReadAsync(long userId, CancellationToken cancellationToken = default)
    {
        int deletedCount = await _notificationRepository.DeleteReadByUserAsync(userId, cancellationToken);
        if (deletedCount > 0)
        {
            await _notificationRepository.SaveChangesAsync(cancellationToken);
        }

        return new DeleteNotificationsResultDto { DeletedCount = deletedCount };
    }

    public async Task CreateAsync(
        long userId,
        string type,
        string title,
        string message,
        string? referenceType = null,
        long? referenceId = null,
        CancellationToken cancellationToken = default)
    {
        var notification = new Notification
        {
            UserId = userId,
            Type = type,
            Title = title,
            Message = message,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        await _notificationRepository.AddAsync(notification, cancellationToken);
        await _notificationRepository.SaveChangesAsync(cancellationToken);
    }
}
