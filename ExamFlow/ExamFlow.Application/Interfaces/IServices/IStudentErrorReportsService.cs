using ExamFlow.Application.DTOs.Student;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IStudentErrorReportsService
{
    Task<StudentErrorReportDto> CreateAsync(long studentId, CreateStudentErrorReportDto request, CancellationToken cancellationToken);
}
