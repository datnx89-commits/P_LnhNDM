using ExamFlow.Application.DTOs.Common;
using ExamFlow.Application.DTOs.Student;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IStudentErrorReportService
{
    Task<PagedResponseDto<StudentErrorReportResponseDto>> GetMyReportsAsync(
        long studentId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<StudentErrorReportSubmitResultDto> SubmitReportAsync(
        long studentId,
        CreateStudentErrorReportRequestDto request,
        CancellationToken cancellationToken = default);
}
