using ExamFlow.Application.DTOs.Lecturer;

namespace ExamFlow.Application.Interfaces.IServices;

public interface ILecturerErrorReportService
{
    Task<List<LecturerErrorReportDto>> GetReportsAsync(
        long lecturerId,
        string? status,
        long? examId,
        CancellationToken cancellationToken = default);

    Task<LecturerErrorReportDto> HandleReportAsync(
        long lecturerId,
        long reportId,
        HandleErrorReportRequestDto request,
        CancellationToken cancellationToken = default);
}
