using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IStudentLibraryService
{
    Task<PagedResultDto<StudentExamSummaryDto>> GetExamsAsync(long studentId, StudentLibraryQueryDto query, CancellationToken cancellationToken);
    Task<PagedResultDto<StudentCollectionSummaryDto>> GetCollectionsAsync(StudentLibraryQueryDto query, CancellationToken cancellationToken);
    Task<StudentCollectionDetailDto> GetCollectionAsync(long studentId, long id, CancellationToken cancellationToken);
    Task<StudentExamDetailDto> GetExamAsync(long studentId, long id, CancellationToken cancellationToken);
}
