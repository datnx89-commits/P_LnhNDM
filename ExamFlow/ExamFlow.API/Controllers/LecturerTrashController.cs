using System.Security.Claims;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "LECTURER")]
[Route("api/lecturer/trash")]
public class LecturerTrashController : ControllerBase
{
    private readonly ITrashService _trashService;

    public LecturerTrashController(ITrashService trashService)
    {
        _trashService = trashService;
    }

    [HttpGet("/api/lecturer/trash")]
    public async Task<ActionResult<List<TrashItemDto>>> GetTrashItems([FromQuery] string? type, CancellationToken cancellationToken)
    {
        return Ok(await _trashService.GetTrashAsync(GetLecturerId(), type, cancellationToken));
    }

    [HttpPost("/api/lecturer/trash/{type}/{id:long}/restore")]
    public async Task<IActionResult> RestoreTrashItem(string type, long id, CancellationToken cancellationToken)
    {
        await _trashService.RestoreAsync(GetLecturerId(), type, id, cancellationToken);
        return NoContent();
    }

    [HttpPost("/api/lecturer/trash/restore-all")]
    public async Task<ActionResult<BulkActionResultDto>> RestoreAllTrashItems(CancellationToken cancellationToken)
    {
        return Ok(await _trashService.RestoreAllAsync(GetLecturerId(), cancellationToken));
    }

    [HttpDelete("/api/lecturer/trash/{type}/{id:long}")]
    public async Task<IActionResult> PermanentDeleteTrashItem(string type, long id, CancellationToken cancellationToken)
    {
        await _trashService.PermanentDeleteAsync(GetLecturerId(), type, id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("/api/lecturer/trash/empty")]
    public async Task<ActionResult<BulkActionResultDto>> EmptyTrash(CancellationToken cancellationToken)
    {
        return Ok(await _trashService.EmptyTrashAsync(GetLecturerId(), cancellationToken));
    }

    private long GetLecturerId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
