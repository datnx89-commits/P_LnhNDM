using ExamFlow.Application.DTOs.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ExamFlow.API.Controllers;

[ApiController]
[Route("api/student/error-reports")]
public class StudentErrorReportsController : StudentControllerBase
{
    private readonly IStudentErrorReportService _reportService;

    public StudentErrorReportsController(IStudentErrorReportService reportService)
    {
        _reportService = reportService;
    }

    /// <summary>S-11 (UC43): List error reports submitted by the current student.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResponseDto<StudentErrorReportResponseDto>>> GetMyReports(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId = null,
        CancellationToken cancellationToken = default)
    {
        var studentId = ResolveStudentId(headerStudentId);
        if (studentId <= 0)
        {
            return ProblemResponse(401, "UNAUTHORIZED", "Chưa xác thực sinh viên", "Thiếu thông tin định danh sinh viên.");
        }

        var result = await _reportService.GetMyReportsAsync(studentId, status, page, pageSize, cancellationToken);
        return Ok(result);
    }

    /// <summary>Endpoint #75 (UC43, BR-16): Submit an exam content or violation/system error report.</summary>
    [HttpPost]
    public async Task<IActionResult> SubmitReport(
        [FromBody] CreateStudentErrorReportRequestDto request,
        [FromHeader(Name = "X-Student-Id")] long? headerStudentId = null,
        CancellationToken cancellationToken = default)
    {
        var studentId = ResolveStudentId(headerStudentId);
        if (studentId <= 0)
        {
            return ProblemResponse(401, "UNAUTHORIZED", "Chưa xác thực sinh viên", "Thiếu thông tin định danh sinh viên.");
        }

        var result = await _reportService.SubmitReportAsync(studentId, request, cancellationToken);
        if (!result.Success)
        {
            return ProblemResponse(
                result.StatusCode,
                result.ErrorCode ?? "REPORT_ERROR",
                result.ErrorTitle ?? "Không thể gửi báo cáo lỗi",
                result.ErrorDetail ?? "Dữ liệu báo cáo không hợp lệ.");
        }

        return StatusCode(StatusCodes.Status201Created, result.Report);
    }
}
