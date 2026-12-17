using System.Security.Claims;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Notifications;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/me/notifications")]
public class MeNotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public MeNotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet("/api/me/notifications")]
    public async Task<ActionResult<PagedResultDto<NotificationItemDto>>> GetNotifications(
        [FromQuery] bool? isRead,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        long userId = GetCurrentUserId();
        PagedResultDto<NotificationItemDto> result = await _notificationService.GetMyNotificationsAsync(
            userId,
            isRead,
            page,
            pageSize,
            cancellationToken);
        return Ok(result);
    }

    [HttpGet("/api/me/notifications/unread-count")]
    public async Task<ActionResult<UnreadCountResponseDto>> GetUnreadCount(CancellationToken cancellationToken)
    {
        long userId = GetCurrentUserId();
        UnreadCountResponseDto result = await _notificationService.GetUnreadCountAsync(userId, cancellationToken);
        return Ok(result);
    }

    [HttpGet("/api/me/notifications/{id:long}")]
    public async Task<ActionResult<NotificationItemDto>> GetNotificationById(long id, CancellationToken cancellationToken)
    {
        long userId = GetCurrentUserId();
        NotificationItemDto result = await _notificationService.GetByIdAsync(userId, id, cancellationToken);
        return Ok(result);
    }

    [HttpPatch("/api/me/notifications/{id:long}/read")]
    public async Task<IActionResult> MarkAsRead(long id, CancellationToken cancellationToken)
    {
        long userId = GetCurrentUserId();
        await _notificationService.MarkAsReadAsync(userId, id, cancellationToken);
        return NoContent();
    }

    [HttpPatch("/api/me/notifications/read-all")]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken)
    {
        long userId = GetCurrentUserId();
        await _notificationService.MarkAllAsReadAsync(userId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("/api/me/notifications/{id:long}")]
    public async Task<IActionResult> DeleteNotification(long id, CancellationToken cancellationToken)
    {
        long userId = GetCurrentUserId();
        await _notificationService.DeleteAsync(userId, id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("/api/me/notifications/read")]
    public async Task<ActionResult<DeleteNotificationsResultDto>> DeleteReadNotifications(CancellationToken cancellationToken)
    {
        long userId = GetCurrentUserId();
        DeleteNotificationsResultDto result = await _notificationService.DeleteReadAsync(userId, cancellationToken);
        return Ok(result);
    }

    private long GetCurrentUserId()
    {
        return long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
