using ExamFlow.Web.Models.Requests.Profile;
using ExamFlow.Web.Models.Responses.Auth;
using ExamFlow.Web.Models.Responses.Common;
using ExamFlow.Web.Models.Responses.Notification;
using ExamFlow.Web.Services.Interfaces;

namespace ExamFlow.Web.Services.Implementations;

/// <summary>
/// Service gọi các API Hồ sơ cá nhân, Đổi mật khẩu và Thông báo.
/// </summary>
public class ProfileNotificationApiService : IProfileNotificationApiService
{
    private readonly IApiClientService _apiClient;

    public ProfileNotificationApiService(IApiClientService apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<UserDto?> GetProfileAsync()
    {
        return await _apiClient.GetAsync<UserDto>("/api/profile");
    }

    public async Task<UserDto?> UpdateProfileAsync(UpdateProfileRequest request)
    {
        return await _apiClient.PutAsync<UpdateProfileRequest, UserDto>("/api/profile", request);
    }

    public async Task<MessageResponseDto?> ChangePasswordAsync(ChangePasswordRequest request)
    {
        return await _apiClient.PutAsync<ChangePasswordRequest, MessageResponseDto>("/api/profile/password", request);
    }

    public async Task<PagedResultDto<NotificationDto>?> GetNotificationsAsync(int page = 1, int pageSize = 20)
    {
        var endpoint = $"/api/notifications?page={page}&pageSize={pageSize}";
        return await _apiClient.GetAsync<PagedResultDto<NotificationDto>>(endpoint);
    }

    public async Task<UnreadCountDto?> GetUnreadCountAsync()
    {
        return await _apiClient.GetAsync<UnreadCountDto>("/api/notifications/unread-count");
    }

    public async Task<NotificationDto?> MarkReadAsync(int notificationId)
    {
        return await _apiClient.PatchAsync<object, NotificationDto>($"/api/notifications/{notificationId}/read", new { });
    }

    public async Task<UnreadCountDto?> MarkAllReadAsync()
    {
        return await _apiClient.PatchAsync<object, UnreadCountDto>("/api/notifications/read-all", new { });
    }
}
