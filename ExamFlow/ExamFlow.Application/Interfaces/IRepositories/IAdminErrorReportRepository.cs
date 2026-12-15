using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IAdminErrorReportRepository
{
    Task<(List<AdminErrorReportDto> Items, int TotalItems)> SearchAdminReportsAsync(
        AdminErrorReportQueryDto query,
        CancellationToken cancellationToken = default);

    Task<ExamErrorReport?> GetAdminReportByIdAsync(long reportId, CancellationToken cancellationToken = default);

    Task<AdminErrorReportDto?> GetAdminReportDtoByIdAsync(long reportId, CancellationToken cancellationToken = default);

    Task<AdminReportExamReviewDto?> GetReportExamReviewAsync(long reportId, CancellationToken cancellationToken = default);
}
