using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Notifications;

namespace ExamFlow.Application.Interfaces.IServices;

public interface INotificationService
{
    Task<PagedResultDto<NotificationItemDto>> GetMyNotificationsAsync(
        long userId,
        bool? isRead,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<UnreadCountResponseDto> GetUnreadCountAsync(long userId, CancellationToken cancellationToken = default);

    Task<NotificationItemDto> GetByIdAsync(long userId, long notificationId, CancellationToken cancellationToken = default);

    Task MarkAsReadAsync(long userId, long notificationId, CancellationToken cancellationToken = default);

    Task MarkAllAsReadAsync(long userId, CancellationToken cancellationToken = default);

    Task DeleteAsync(long userId, long notificationId, CancellationToken cancellationToken = default);

    Task<DeleteNotificationsResultDto> DeleteReadAsync(long userId, CancellationToken cancellationToken = default);

    // Dùng chung cho TV3 (UC32) và TV5 (UC51, UC52) khi cần gửi thông báo cho người dùng.
    Task CreateAsync(
        long userId,
        string type,
        string title,
        string message,
        string? referenceType = null,
        long? referenceId = null,
        CancellationToken cancellationToken = default);
}
