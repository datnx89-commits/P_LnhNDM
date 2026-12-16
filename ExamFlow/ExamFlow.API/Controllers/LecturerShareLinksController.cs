using System.Security.Claims;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "LECTURER")]
[Route("api/lecturer/share-links")]
public class LecturerShareLinksController : ControllerBase
{
    private readonly IExamAuthoringService _examAuthoringService;

    public LecturerShareLinksController(IExamAuthoringService examAuthoringService)
    {
        _examAuthoringService = examAuthoringService;
    }

    [HttpGet]
    public async Task<ActionResult<List<ShareLinkItemDto>>> GetShareLinks(
        [FromQuery] string? q,
        [FromQuery] string? type,
        [FromQuery] string? visibility,
        [FromQuery] bool? qrOnPrint,
        CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.GetShareLinksAsync(GetCurrentUserId(), q, type, visibility, qrOnPrint, cancellationToken));

    private long GetCurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
