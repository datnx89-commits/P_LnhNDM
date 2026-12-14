using ExamFlow.Application.DTOs.Lecturer;

namespace ExamFlow.Application.Interfaces.IServices;

public interface ILecturerDashboardService
{
    Task<LecturerDashboardResponseDto> GetDashboardAsync(long lecturerId, CancellationToken cancellationToken = default);
}
