using System.Security.Claims;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "LECTURER")]
[Route("api/lecturer/collections")]
public class LecturerCollectionsController : ControllerBase
{
    private readonly IExamCollectionService _collectionService;

    public LecturerCollectionsController(IExamCollectionService collectionService)
    {
        _collectionService = collectionService;
    }

    [HttpGet]
    public async Task<ActionResult<List<ExamCollectionSummaryDto>>> GetMyCollections(CancellationToken cancellationToken)
    {
        return Ok(await _collectionService.GetMyCollectionsAsync(GetLecturerId(), cancellationToken));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ExamCollectionDetailDto>> GetDetail(long id, CancellationToken cancellationToken)
    {
        return Ok(await _collectionService.GetDetailAsync(GetLecturerId(), id, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<ExamCollectionDetailDto>> Create([FromBody] SaveCollectionRequestDto request, CancellationToken cancellationToken)
    {
        ExamCollectionDetailDto created = await _collectionService.CreateAsync(GetLecturerId(), request, cancellationToken);
        return StatusCode(201, created);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<ExamCollectionDetailDto>> Update(long id, [FromBody] SaveCollectionRequestDto request, CancellationToken cancellationToken)
    {
        return Ok(await _collectionService.UpdateAsync(GetLecturerId(), id, request, cancellationToken));
    }

    [HttpPost("{id:long}/exams")]
    public async Task<ActionResult<ExamCollectionDetailDto>> AddExam(long id, [FromBody] AddCollectionExamRequestDto request, CancellationToken cancellationToken)
    {
        return Ok(await _collectionService.AddExamAsync(GetLecturerId(), id, request, cancellationToken));
    }

    [HttpDelete("{id:long}/exams/{examId:long}")]
    public async Task<ActionResult<ExamCollectionDetailDto>> RemoveExam(long id, long examId, CancellationToken cancellationToken)
    {
        return Ok(await _collectionService.RemoveExamAsync(GetLecturerId(), id, examId, cancellationToken));
    }

    [HttpPost("{id:long}/clone")]
    public async Task<ActionResult<ExamCollectionDetailDto>> Clone(long id, [FromBody] CloneCollectionRequestDto? request, CancellationToken cancellationToken)
    {
        ExamCollectionDetailDto cloned = await _collectionService.CloneAsync(GetLecturerId(), id, request, cancellationToken);
        return StatusCode(201, cloned);
    }

    [HttpPost("{id:long}/share")]
    public async Task<ActionResult<ShareSlugResponseDto>> Share(long id, CancellationToken cancellationToken)
    {
        return Ok(await _collectionService.GetOrCreateShareSlugAsync(GetLecturerId(), id, cancellationToken));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> SoftDelete(long id, CancellationToken cancellationToken)
    {
        await _collectionService.SoftDeleteAsync(GetLecturerId(), id, cancellationToken);
        return NoContent();
    }

    private long GetLecturerId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
