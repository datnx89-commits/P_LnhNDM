using ExamFlow.Web.Models.Requests.Profile;
using ExamFlow.Web.Models.Responses.Auth;
using ExamFlow.Web.Models.Responses.Common;
using ExamFlow.Web.Models.Responses.Notification;

namespace ExamFlow.Web.Services.Interfaces;

public interface IProfileNotificationApiService
{
    Task<UserDto?> GetProfileAsync();
    Task<UserDto?> UpdateProfileAsync(UpdateProfileRequest request);
    Task<MessageResponseDto?> ChangePasswordAsync(ChangePasswordRequest request);
    Task<PagedResultDto<NotificationDto>?> GetNotificationsAsync(int page = 1, int pageSize = 20);
    Task<UnreadCountDto?> GetUnreadCountAsync();
    Task<NotificationDto?> MarkReadAsync(int notificationId);
    Task<UnreadCountDto?> MarkAllReadAsync();
}
