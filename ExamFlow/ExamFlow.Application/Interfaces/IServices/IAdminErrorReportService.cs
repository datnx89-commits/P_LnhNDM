using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IAdminErrorReportService
{
    Task<PagedResultDto<AdminErrorReportDto>> GetReportsAsync(
        AdminErrorReportQueryDto query,
        CancellationToken cancellationToken = default);

    Task<AdminReportExamReviewDto> GetReportExamReviewAsync(long reportId, CancellationToken cancellationToken = default);

    Task<AdminErrorReportDto> ResolveReportAsync(
        long actorId,
        string? ipAddress,
        long reportId,
        AdminResolveErrorReportRequestDto request,
        CancellationToken cancellationToken = default);
}
