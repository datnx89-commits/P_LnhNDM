using ExamFlow.Application.DTOs.Common;
using ExamFlow.Application.DTOs.Student;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IStudentLibraryService
{
    Task<PagedResponseDto<StudentLibraryExamSummaryResponseDto>> SearchPublicExamsAsync(
        long studentId,
        StudentLibraryExamFilterRequestDto filter,
        CancellationToken cancellationToken = default);

    Task<StudentLibraryExamDetailResponseDto?> GetPublicExamDetailAsync(
        long studentId,
        long examId,
        CancellationToken cancellationToken = default);

    Task<PagedResponseDto<StudentCollectionSummaryResponseDto>> SearchPublicCollectionsAsync(
        StudentCollectionFilterRequestDto filter,
        CancellationToken cancellationToken = default);

    Task<StudentCollectionDetailResponseDto?> GetPublicCollectionDetailAsync(
        long studentId,
        long collectionId,
        CancellationToken cancellationToken = default);
}
