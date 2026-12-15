using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[Route("api/admin")]
public class AdminCategoriesController : AdminControllerBase
{
    private readonly IAdminCategoryService _categoryService;

    public AdminCategoriesController(IAdminCategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet("subjects")]
    public async Task<ActionResult<List<AdminSubjectDto>>> GetSubjects(
        [FromQuery] string? q,
        [FromQuery] bool? isHidden,
        CancellationToken cancellationToken)
    {
        List<AdminSubjectDto> result = await _categoryService.GetSubjectsAsync(q, isHidden, cancellationToken);
        return Ok(result);
    }

    [HttpPost("subjects")]
    public async Task<ActionResult<AdminSubjectDto>> CreateSubject(
        [FromBody] AdminCreateSubjectRequestDto request,
        CancellationToken cancellationToken)
    {
        AdminSubjectDto created = await _categoryService.CreateSubjectAsync(
            GetCurrentActorId(),
            GetClientIpAddress(),
            request,
            cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPatch("subjects/{id:long}")]
    public async Task<ActionResult<AdminSubjectDto>> UpdateSubject(
        long id,
        [FromBody] AdminUpdateSubjectRequestDto request,
        CancellationToken cancellationToken)
    {
        AdminSubjectDto updated = await _categoryService.UpdateSubjectAsync(
            GetCurrentActorId(),
            GetClientIpAddress(),
            id,
            request,
            cancellationToken);
        return Ok(updated);
    }

    [HttpGet("grade-levels")]
    public async Task<ActionResult<List<AdminGradeLevelDto>>> GetGradeLevels(
        [FromQuery] string? q,
        [FromQuery] bool? isHidden,
        CancellationToken cancellationToken)
    {
        List<AdminGradeLevelDto> result = await _categoryService.GetGradeLevelsAsync(q, isHidden, cancellationToken);
        return Ok(result);
    }

    [HttpPost("grade-levels")]
    public async Task<ActionResult<AdminGradeLevelDto>> CreateGradeLevel(
        [FromBody] AdminCreateGradeLevelRequestDto request,
        CancellationToken cancellationToken)
    {
        AdminGradeLevelDto created = await _categoryService.CreateGradeLevelAsync(
            GetCurrentActorId(),
            GetClientIpAddress(),
            request,
            cancellationToken);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPatch("grade-levels/{id:long}")]
    public async Task<ActionResult<AdminGradeLevelDto>> UpdateGradeLevel(
        long id,
        [FromBody] AdminUpdateGradeLevelRequestDto request,
        CancellationToken cancellationToken)
    {
        AdminGradeLevelDto updated = await _categoryService.UpdateGradeLevelAsync(
            GetCurrentActorId(),
            GetClientIpAddress(),
            id,
            request,
            cancellationToken);
        return Ok(updated);
    }

    [HttpPost("categories/convert")]
    public async Task<ActionResult<AdminConvertedCategoryDto>> ConvertCategory(
        [FromBody] AdminConvertCategoryRequestDto request,
        CancellationToken cancellationToken)
    {
        AdminConvertedCategoryDto converted = await _categoryService.ConvertCategoryAsync(
            GetCurrentActorId(),
            GetClientIpAddress(),
            request,
            cancellationToken);
        return Ok(converted);
    }
}
