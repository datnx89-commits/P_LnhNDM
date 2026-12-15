using ExamFlow.Application.DTOs.Student;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IStudentErrorReportsService
{
    Task<IReadOnlyList<StudentErrorReportDto>> GetAsync(
        long studentId, CancellationToken cancellationToken);

    Task<StudentErrorReportDto> CreateAsync(long studentId, CreateStudentErrorReportDto request, CancellationToken cancellationToken);

    Task WithdrawAsync(long studentId, long reportId, CancellationToken cancellationToken);
}
