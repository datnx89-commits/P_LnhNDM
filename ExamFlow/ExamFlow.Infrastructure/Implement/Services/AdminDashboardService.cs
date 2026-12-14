using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;

namespace ExamFlow.Infrastructure.Implement.Services;

public class AdminDashboardService : IAdminDashboardService
{
    private readonly IAdminDashboardRepository _dashboardRepository;

    public AdminDashboardService(IAdminDashboardRepository dashboardRepository)
    {
        _dashboardRepository = dashboardRepository;
    }

    public Task<AdminDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        return _dashboardRepository.GetDashboardAsync(cancellationToken);
    }
}
