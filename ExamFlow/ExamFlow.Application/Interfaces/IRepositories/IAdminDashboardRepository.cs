using ExamFlow.Application.DTOs.Admin;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IAdminDashboardRepository
{
    Task<AdminDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default);
}
