using System.Security.Claims;
using ExamFlow.API.Models;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Authorize(Roles = "LECTURER")]
[Route("api/lecturer/exams")]
public class LecturerExamAuthoringController : ControllerBase
{
    private readonly IExamAuthoringService _examAuthoringService;

    public LecturerExamAuthoringController(IExamAuthoringService examAuthoringService)
    {
        _examAuthoringService = examAuthoringService;
    }

    [HttpGet("authoring-folders")]
    public async Task<ActionResult<List<AuthoringFolderOptionDto>>> GetAuthoringFolders(CancellationToken cancellationToken)
    {
        long lecturerId = GetCurrentUserId();
        List<AuthoringFolderOptionDto> folders = await _examAuthoringService.GetAuthoringFoldersAsync(lecturerId, cancellationToken);
        return Ok(folders);
    }

    [HttpGet("{id:long}/authoring")]
    public async Task<ActionResult<ExamAuthoringResponseDto>> GetExamForAuthoring(long id, CancellationToken cancellationToken)
    {
        long lecturerId = GetCurrentUserId();
        ExamAuthoringResponseDto exam = await _examAuthoringService.GetExamForAuthoringAsync(lecturerId, id, cancellationToken);
        return Ok(exam);
    }

    [HttpPost("parse-preview")]
    public ActionResult<ParsePreviewResponseDto> ParsePreview([FromBody] ParsePreviewRequestDto request)
    {
        ParsePreviewResponseDto result = _examAuthoringService.ParsePreview(request);
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<ExamAuthoringResponseDto>> CreateExam(
        [FromBody] CreateExamRequestDto request,
        CancellationToken cancellationToken)
    {
        long lecturerId = GetCurrentUserId();
        ExamAuthoringResponseDto created = await _examAuthoringService.CreateExamAsync(lecturerId, request, cancellationToken);
        return Created($"/api/lecturer/exams/{created.Id}", created);
    }

    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<ActionResult<ExamAuthoringResponseDto>> ImportExam(
        [FromForm] ImportExamFormRequest form,
        CancellationToken cancellationToken)
    {
        if (form.File is null || form.File.Length == 0)
        {
            return BadRequest(new ProblemDetails
            {
                Status = 400,
                Title = "Bad Request",
                Detail = "Vui lòng chọn file .docx hoặc .txt để nhập đề."
            });
        }

        long lecturerId = GetCurrentUserId();
        await using Stream stream = form.File.OpenReadStream();
        ExamAuthoringResponseDto created = await _examAuthoringService.ImportExamAsync(
            lecturerId,
            stream,
            form.File.FileName,
            form.File.Length,
            form.FolderId,
            form.Title,
            form.MaterialType,
            form.DefaultPaperSize,
            form.HeaderTemplateId,
            form.PrintLayoutPresetId,
            cancellationToken);

        return Created($"/api/lecturer/exams/{created.Id}", created);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<ExamAuthoringResponseDto>> UpdateExam(
        long id,
        [FromBody] UpdateExamRequestDto request,
        CancellationToken cancellationToken)
    {
        long lecturerId = GetCurrentUserId();
        ExamAuthoringResponseDto updated = await _examAuthoringService.UpdateExamAsync(lecturerId, id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPost("{id:long}/export-pdf")]
    public async Task<IActionResult> ExportPdf(
        long id,
        [FromBody] ExportExamPdfRequestDto request,
        CancellationToken cancellationToken)
    {
        long lecturerId = GetCurrentUserId();
        string baseUrl = ResolvePublicFrontendBaseUrl();
        ExportedFileResultDto exported = await _examAuthoringService.ExportExamPdfAsync(lecturerId, id, request, baseUrl, cancellationToken);
        return File(exported.Content, exported.ContentType, exported.FileName);
    }

    [HttpPost("{id:long}/share")]
    public async Task<ActionResult<ShareExamResponseDto>> ConfigureShare(
        long id,
        [FromBody] ShareExamRequestDto? request,
        CancellationToken cancellationToken)
    {
        long lecturerId = GetCurrentUserId();
        string baseUrl = ResolvePublicFrontendBaseUrl();
        ShareExamResponseDto result = await _examAuthoringService.ConfigureShareAsync(
            lecturerId,
            id,
            request ?? new ShareExamRequestDto(),
            baseUrl,
            cancellationToken);
        return Ok(result);
    }

    private long GetCurrentUserId()
    {
        return long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    private string ResolvePublicFrontendBaseUrl()
    {
        string? origin = Request.Headers.Origin.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(origin))
        {
            return origin;
        }

        return $"{Request.Scheme}://{Request.Host}";
    }
}
