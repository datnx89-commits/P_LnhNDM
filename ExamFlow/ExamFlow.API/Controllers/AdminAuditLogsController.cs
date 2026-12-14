using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[Route("api/admin/audit-logs")]
public class AdminAuditLogsController : AdminControllerBase
{
    private readonly IAdminAuditLogService _auditLogService;

    public AdminAuditLogsController(IAdminAuditLogService auditLogService)
    {
        _auditLogService = auditLogService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<AdminAuditLogDto>>> GetAuditLogs(
        [FromQuery] long? actorId,
        [FromQuery] string? action,
        [FromQuery] string? targetType,
        [FromQuery] string? q,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sort = "-createdAt",
        CancellationToken cancellationToken = default)
    {
        PagedResultDto<AdminAuditLogDto> result = await _auditLogService.GetAuditLogsAsync(new AdminAuditLogQueryDto
        {
            ActorId = actorId,
            Action = action,
            TargetType = targetType,
            Q = q,
            From = from,
            To = to,
            Page = page,
            PageSize = pageSize,
            Sort = sort
        }, cancellationToken);
        return Ok(result);
    }
}
