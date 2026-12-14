using ExamFlow.Application.DTOs.Admin;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IAdminDashboardService
{
    Task<AdminDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
}
