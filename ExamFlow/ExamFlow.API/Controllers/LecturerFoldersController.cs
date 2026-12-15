using System.Security.Claims;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "LECTURER")]
[Route("api/lecturer/folders")]
public class LecturerFoldersController : ControllerBase
{
    private readonly IFolderService _folderService;

    public LecturerFoldersController(IFolderService folderService)
    {
        _folderService = folderService;
    }

    [HttpGet("tree")]
    public async Task<ActionResult<List<FolderNodeDto>>> GetTree(CancellationToken cancellationToken)
    {
        return Ok(await _folderService.GetTreeAsync(GetLecturerId(), cancellationToken));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<FolderDetailDto>> GetDetail(long id, CancellationToken cancellationToken)
    {
        return Ok(await _folderService.GetDetailAsync(GetLecturerId(), id, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<FolderNodeDto>> Create([FromBody] CreateFolderRequestDto request, CancellationToken cancellationToken)
    {
        FolderNodeDto created = await _folderService.CreateAsync(GetLecturerId(), request, cancellationToken);
        return StatusCode(201, created);
    }

    [HttpPatch("{id:long}")]
    public async Task<ActionResult<FolderNodeDto>> Update(long id, [FromBody] UpdateFolderRequestDto request, CancellationToken cancellationToken)
    {
        return Ok(await _folderService.UpdateAsync(GetLecturerId(), id, request, cancellationToken));
    }

    [HttpPatch("{id:long}/visibility")]
    public async Task<IActionResult> UpdateVisibility(long id, [FromBody] UpdateVisibilityRequestDto request, CancellationToken cancellationToken)
    {
        await _folderService.UpdateFolderExamsVisibilityAsync(GetLecturerId(), id, request, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> SoftDelete(long id, CancellationToken cancellationToken)
    {
        await _folderService.SoftDeleteAsync(GetLecturerId(), id, cancellationToken);
        return NoContent();
    }

    private long GetLecturerId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
