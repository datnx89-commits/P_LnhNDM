using ExamFlow.Application.DTOs.Student;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IStudentExamActionService
{
    Task<StudentAttemptDraftDto> GetDraftAsync(long studentId, long attemptId, CancellationToken cancellationToken);
    Task SaveDraftAsync(long studentId, long attemptId, SubmitStudentAttemptDto request, CancellationToken cancellationToken);
    Task<StudentAttemptStartedDto> StartAsync(long studentId, StartStudentAttemptDto request, CancellationToken cancellationToken);
    Task<StudentSubmissionDto> SubmitAsync(long studentId, long attemptId, string idempotencyKey, SubmitStudentAttemptDto request, CancellationToken cancellationToken);
    Task<StudentAnswerKeyDto> GetAnswerKeyAsync(long examId, CancellationToken cancellationToken);
    Task<StudentSubmissionDto> CheckOfflineAsync(long studentId, long examId, string idempotencyKey, SubmitStudentAttemptDto request, CancellationToken cancellationToken);
    Task<byte[]> ExportPdfAsync(long studentId, long examId, ExportStudentExamPdfDto request, CancellationToken cancellationToken);
}
