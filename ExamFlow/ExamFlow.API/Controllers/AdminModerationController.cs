using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[Route("api/admin/moderation/exams")]
public class AdminModerationController : AdminControllerBase
{
    private readonly IAdminModerationService _moderationService;

    public AdminModerationController(IAdminModerationService moderationService)
    {
        _moderationService = moderationService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<AdminPublicExamDto>>> GetPublicExams(
        [FromQuery] bool? isModeratedHidden,
        [FromQuery] string? status,
        [FromQuery] long? subjectId,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sort = "-createdAt",
        CancellationToken cancellationToken = default)
    {
        PagedResultDto<AdminPublicExamDto> result = await _moderationService.GetPublicExamsAsync(new AdminModerationQueryDto
        {
            IsModeratedHidden = isModeratedHidden,
            Status = status,
            SubjectId = subjectId,
            Q = q,
            Page = page,
            PageSize = pageSize,
            Sort = sort
        }, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:long}/review")]
    public async Task<ActionResult<AdminModerationExamReviewDto>> GetExamReview(
        long id,
        CancellationToken cancellationToken)
    {
        AdminModerationExamReviewDto result = await _moderationService.GetPublicExamReviewAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpPatch("{id:long}")]
    public async Task<ActionResult<AdminPublicExamDto>> ModerateExam(
        long id,
        [FromBody] AdminModerateExamRequestDto request,
        CancellationToken cancellationToken)
    {
        AdminPublicExamDto updated = await _moderationService.ModerateExamAsync(
            GetCurrentActorId(),
            GetClientIpAddress(),
            id,
            request,
            cancellationToken);
        return Ok(updated);
    }
}
