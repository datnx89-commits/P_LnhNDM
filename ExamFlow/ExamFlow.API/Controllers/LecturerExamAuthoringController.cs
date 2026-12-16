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
        => Ok(await _examAuthoringService.GetAuthoringFoldersAsync(GetCurrentUserId(), cancellationToken));

    [HttpGet("{id:long}/authoring")]
    public async Task<ActionResult<ExamAuthoringResponseDto>> GetExamForAuthoring(long id, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.GetExamForAuthoringAsync(GetCurrentUserId(), id, cancellationToken));

    [HttpPost("parse-preview")]
    public ActionResult<ParsePreviewResponseDto> ParsePreview([FromBody] ParsePreviewRequestDto request)
        => Ok(_examAuthoringService.ParsePreview(request));

    [HttpPost("normalize-text")]
    public ActionResult<NormalizeTextResponseDto> NormalizeText([FromBody] ParsePreviewRequestDto request)
        => Ok(_examAuthoringService.NormalizeText(request));

    [HttpGet("syntax-rules")]
    public ActionResult<SyntaxRulesResponseDto> GetSyntaxRules()
        => Ok(_examAuthoringService.GetSyntaxRules());

    [HttpGet("sample-template")]
    public IActionResult DownloadSampleTemplate([FromQuery] string format = "txt", [FromQuery] int questionCount = 3, [FromQuery] bool includeExplanation = true)
    {
        ExportedFileResultDto file = _examAuthoringService.GenerateSampleTemplate(format, questionCount, includeExplanation);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpPost]
    public async Task<ActionResult<ExamAuthoringResponseDto>> CreateExam([FromBody] CreateExamRequestDto request, CancellationToken cancellationToken)
    {
        ExamAuthoringResponseDto created = await _examAuthoringService.CreateExamAsync(GetCurrentUserId(), request, cancellationToken);
        return Created($"/api/lecturer/exams/{created.Id}", created);
    }

    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<ActionResult<ExamAuthoringResponseDto>> ImportExam([FromForm] ImportExamFormRequest form, CancellationToken cancellationToken)
    {
        if (form.File is null || form.File.Length == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Bad Request", Detail = "Vui lòng chọn file .docx hoặc .txt để nhập đề." });

        await using Stream stream = form.File.OpenReadStream();
        ExamAuthoringResponseDto created = await _examAuthoringService.ImportExamAsync(
            GetCurrentUserId(), stream, form.File.FileName, form.File.Length,
            form.FolderId, form.Title, form.MaterialType, form.DefaultPaperSize,
            form.HeaderTemplateId, form.PrintLayoutPresetId, cancellationToken);
        return Created($"/api/lecturer/exams/{created.Id}", created);
    }

    [HttpPost("{id:long}/append-import")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<ActionResult<ExamAuthoringResponseDto>> AppendImport(long id, [FromForm] AppendImportExamFormRequest form, CancellationToken cancellationToken)
    {
        if (form.File is null || form.File.Length == 0)
            return BadRequest(new ProblemDetails { Status = 400, Title = "Bad Request", Detail = "Vui lòng chọn file .docx hoặc .txt để nhập nối thêm." });

        await using Stream stream = form.File.OpenReadStream();
        ExamAuthoringResponseDto updated = await _examAuthoringService.AppendImportQuestionsAsync(
            GetCurrentUserId(), id, stream, form.File.FileName, form.File.Length, cancellationToken);
        return Ok(updated);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<ExamAuthoringResponseDto>> UpdateExam(long id, [FromBody] UpdateExamRequestDto request, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.UpdateExamAsync(GetCurrentUserId(), id, request, cancellationToken));

    [HttpPatch("{id:long}/print-config")]
    public async Task<ActionResult<ExamAuthoringResponseDto>> UpdatePrintConfig(long id, [FromBody] UpdateExamPrintConfigRequestDto request, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.UpdatePrintConfigAsync(GetCurrentUserId(), id, request, cancellationToken));

    [HttpPost("{id:long}/sync-raw-text")]
    public async Task<ActionResult<ExamAuthoringResponseDto>> SyncRawText(long id, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.SyncRawTextFromQuestionsAsync(GetCurrentUserId(), id, cancellationToken));

    [HttpGet("{id:long}/authoring-summary")]
    public async Task<ActionResult<ExamAuthoringSummaryDto>> GetAuthoringSummary(long id, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.GetAuthoringSummaryAsync(GetCurrentUserId(), id, cancellationToken));

    [HttpPost("{id:long}/quality-check")]
    public async Task<ActionResult<ExamQualityCheckResponseDto>> RunQualityCheck(long id, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.RunQualityCheckAsync(GetCurrentUserId(), id, cancellationToken));

    // ==================== QUESTION STUDIO (L-03B) ====================

    [HttpGet("{id:long}/questions")]
    public async Task<ActionResult<List<QuestionItemDto>>> GetExamQuestions(
        long id,
        [FromQuery] string? q,
        [FromQuery] string? type,
        [FromQuery] bool? hasAnswer,
        [FromQuery] bool? hasExplanation,
        CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.GetExamQuestionsAsync(GetCurrentUserId(), id, q, type, hasAnswer, hasExplanation, cancellationToken));

    [HttpPost("{id:long}/questions")]
    public async Task<ActionResult<QuestionItemDto>> AddQuestion(long id, [FromBody] SaveQuestionRequestDto request, CancellationToken cancellationToken)
    {
        QuestionItemDto created = await _examAuthoringService.AddQuestionAsync(GetCurrentUserId(), id, request, cancellationToken);
        return Created($"/api/lecturer/exams/{id}/questions/{created.Id}", created);
    }

    [HttpPut("{id:long}/questions/{questionId:long}")]
    public async Task<ActionResult<QuestionItemDto>> UpdateQuestion(long id, long questionId, [FromBody] SaveQuestionRequestDto request, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.UpdateQuestionAsync(GetCurrentUserId(), id, questionId, request, cancellationToken));

    [HttpDelete("{id:long}/questions/{questionId:long}")]
    public async Task<IActionResult> DeleteQuestion(long id, long questionId, CancellationToken cancellationToken)
    {
        await _examAuthoringService.DeleteQuestionAsync(GetCurrentUserId(), id, questionId, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:long}/questions/{questionId:long}/duplicate")]
    public async Task<ActionResult<QuestionItemDto>> DuplicateQuestion(long id, long questionId, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.DuplicateQuestionAsync(GetCurrentUserId(), id, questionId, cancellationToken));

    [HttpPatch("{id:long}/questions/reorder")]
    public async Task<ActionResult<List<QuestionItemDto>>> ReorderQuestions(long id, [FromBody] ReorderQuestionsRequestDto request, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.ReorderQuestionsAsync(GetCurrentUserId(), id, request, cancellationToken));

    [HttpPatch("{id:long}/questions/{questionId:long}/answer-key")]
    public async Task<ActionResult<QuestionItemDto>> UpdateQuestionAnswerKey(long id, long questionId, [FromBody] UpdateQuestionAnswerKeyRequestDto request, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.UpdateQuestionAnswerKeyAsync(GetCurrentUserId(), id, questionId, request, cancellationToken));

    [HttpPatch("{id:long}/questions/{questionId:long}/type")]
    public async Task<ActionResult<QuestionItemDto>> UpdateQuestionType(long id, long questionId, [FromBody] UpdateQuestionTypeRequestDto request, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.UpdateQuestionTypeAsync(GetCurrentUserId(), id, questionId, request, cancellationToken));

    [HttpPost("{id:long}/questions/relabel-options")]
    public async Task<ActionResult<List<QuestionItemDto>>> RelabelAllOptions(long id, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.RelabelAllOptionsAsync(GetCurrentUserId(), id, cancellationToken));

    [HttpPost("{id:long}/questions/bulk-delete")]
    public async Task<ActionResult<object>> BulkDeleteQuestions(long id, [FromBody] BulkDeleteQuestionsRequestDto request, CancellationToken cancellationToken)
    {
        int deletedCount = await _examAuthoringService.BulkDeleteQuestionsAsync(GetCurrentUserId(), id, request, cancellationToken);
        return Ok(new { deletedCount });
    }

    // ==================== PUBLISH & VARIANT CENTER (L-03C) ====================

    [HttpPost("{id:long}/preview-variants")]
    public async Task<ActionResult<List<VariantPreviewItemDto>>> PreviewVariants(long id, [FromBody] VariantPreviewRequestDto request, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.PreviewVariantsAsync(GetCurrentUserId(), id, request, cancellationToken));

    [HttpPost("{id:long}/variant-balance-report")]
    public async Task<ActionResult<List<VariantBalanceReportDto>>> GetVariantBalanceReport(long id, [FromBody] VariantPreviewRequestDto request, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.GetVariantBalanceReportAsync(GetCurrentUserId(), id, request, cancellationToken));

    [HttpPost("{id:long}/export-pdf")]
    public async Task<IActionResult> ExportPdf(long id, [FromBody] ExportExamPdfRequestDto request, CancellationToken cancellationToken)
    {
        ExportedFileResultDto exported = await _examAuthoringService.ExportExamPdfAsync(GetCurrentUserId(), id, request, ResolvePublicFrontendBaseUrl(), cancellationToken);
        return File(exported.Content, exported.ContentType, exported.FileName);
    }

    [HttpPost("{id:long}/export-answer-key-pdf")]
    public async Task<IActionResult> ExportAnswerKeyPdf(long id, CancellationToken cancellationToken)
    {
        ExportedFileResultDto exported = await _examAuthoringService.ExportAnswerKeyPdfAsync(GetCurrentUserId(), id, cancellationToken);
        return File(exported.Content, exported.ContentType, exported.FileName);
    }

    [HttpPost("{id:long}/export-multi-variant-key-pdf")]
    public async Task<IActionResult> ExportMultiVariantKeyPdf(long id, [FromBody] VariantPreviewRequestDto request, CancellationToken cancellationToken)
    {
        ExportedFileResultDto exported = await _examAuthoringService.ExportMultiVariantKeyPdfAsync(GetCurrentUserId(), id, request, cancellationToken);
        return File(exported.Content, exported.ContentType, exported.FileName);
    }

    [HttpGet("{id:long}/export-txt")]
    public async Task<IActionResult> ExportTxt(long id, [FromQuery] bool includeAnswers = true, CancellationToken cancellationToken = default)
    {
        ExportedFileResultDto exported = await _examAuthoringService.ExportExamTxtAsync(GetCurrentUserId(), id, includeAnswers, cancellationToken);
        return File(exported.Content, exported.ContentType, exported.FileName);
    }

    [HttpGet("{id:long}/export-docx")]
    public async Task<IActionResult> ExportDocx(long id, [FromQuery] bool includeAnswers = true, CancellationToken cancellationToken = default)
    {
        ExportedFileResultDto exported = await _examAuthoringService.ExportExamDocxAsync(GetCurrentUserId(), id, includeAnswers, cancellationToken);
        return File(exported.Content, exported.ContentType, exported.FileName);
    }

    [HttpGet("{id:long}/export-answer-key-csv")]
    public async Task<IActionResult> ExportAnswerKeyCsv(long id, CancellationToken cancellationToken)
    {
        ExportedFileResultDto exported = await _examAuthoringService.ExportAnswerKeyCsvAsync(GetCurrentUserId(), id, cancellationToken);
        return File(exported.Content, exported.ContentType, exported.FileName);
    }

    [HttpPost("{id:long}/export-bundle-zip")]
    public async Task<IActionResult> ExportBundleZip(long id, [FromBody] ExportExamPdfRequestDto request, CancellationToken cancellationToken)
    {
        ExportedFileResultDto exported = await _examAuthoringService.ExportBundleZipAsync(GetCurrentUserId(), id, request, ResolvePublicFrontendBaseUrl(), cancellationToken);
        return File(exported.Content, exported.ContentType, exported.FileName);
    }

    // ==================== SHARE ACTIONS ON EXAM (UC20) ====================

    [HttpPost("{id:long}/share")]
    public async Task<ActionResult<ShareExamResponseDto>> ConfigureShare(long id, [FromBody] ShareExamRequestDto? request, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.ConfigureShareAsync(GetCurrentUserId(), id, request ?? new ShareExamRequestDto(), ResolvePublicFrontendBaseUrl(), cancellationToken));

    [HttpPost("{id:long}/share/regenerate")]
    public async Task<ActionResult<ShareExamResponseDto>> RegenerateShareSlug(long id, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.RegenerateShareSlugAsync(GetCurrentUserId(), id, ResolvePublicFrontendBaseUrl(), cancellationToken));

    [HttpDelete("{id:long}/share")]
    public async Task<IActionResult> RevokeShare(long id, CancellationToken cancellationToken)
    {
        await _examAuthoringService.RevokeShareAsync(GetCurrentUserId(), id, cancellationToken);
        return NoContent();
    }

    [HttpPatch("{id:long}/share/qr-print")]
    public async Task<ActionResult<ShareExamResponseDto>> ToggleQrOnPrint(long id, [FromBody] ToggleQrPrintRequestDto request, CancellationToken cancellationToken)
        => Ok(await _examAuthoringService.ToggleQrOnPrintAsync(GetCurrentUserId(), id, request.QrEnabledOnPrint, ResolvePublicFrontendBaseUrl(), cancellationToken));

    [HttpGet("{id:long}/share/qr-png")]
    public async Task<IActionResult> ExportQrPng(long id, CancellationToken cancellationToken)
    {
        ExportedFileResultDto file = await _examAuthoringService.ExportShareQrPngAsync(GetCurrentUserId(), id, ResolvePublicFrontendBaseUrl(), cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("{id:long}/share/qr-poster-pdf")]
    public async Task<IActionResult> ExportQrPosterPdf(long id, CancellationToken cancellationToken)
    {
        ExportedFileResultDto file = await _examAuthoringService.ExportShareQrPosterPdfAsync(GetCurrentUserId(), id, ResolvePublicFrontendBaseUrl(), cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    private long GetCurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private string ResolvePublicFrontendBaseUrl()
        => Request.Headers.Origin.FirstOrDefault() ?? $"{Request.Scheme}://{Request.Host}";
}
