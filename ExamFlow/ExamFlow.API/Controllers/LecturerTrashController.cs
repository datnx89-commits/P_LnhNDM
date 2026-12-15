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

    [HttpGet]
    public async Task<ActionResult<List<TrashItemDto>>> GetTrash([FromQuery] string? type, CancellationToken cancellationToken)
    {
        return Ok(await _trashService.GetTrashAsync(GetLecturerId(), type, cancellationToken));
    }

    [HttpPost("{type}/{id:long}/restore")]
    public async Task<IActionResult> Restore(string type, long id, CancellationToken cancellationToken)
    {
        await _trashService.RestoreAsync(GetLecturerId(), type, id, cancellationToken);
        return NoContent();
    }

    [HttpPost("restore-all")]
    public async Task<ActionResult<BulkActionResultDto>> RestoreAll(CancellationToken cancellationToken)
    {
        return Ok(await _trashService.RestoreAllAsync(GetLecturerId(), cancellationToken));
    }

    [HttpDelete("{type}/{id:long}")]
    public async Task<IActionResult> PermanentDelete(string type, long id, CancellationToken cancellationToken)
    {
        await _trashService.PermanentDeleteAsync(GetLecturerId(), type, id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("empty")]
    public async Task<ActionResult<BulkActionResultDto>> EmptyTrash(CancellationToken cancellationToken)
    {
        return Ok(await _trashService.EmptyTrashAsync(GetLecturerId(), cancellationToken));
    }

    private long GetLecturerId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
