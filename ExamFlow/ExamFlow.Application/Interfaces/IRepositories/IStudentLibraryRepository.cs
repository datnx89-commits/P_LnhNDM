using ExamFlow.Application.DTOs.Student;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IStudentLibraryRepository
{
    Task<StudentLibraryMetaDto> GetPublicExamFacetsAsync(
        CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<StudentExamSummaryDto> Items, int Total)> GetPublicExamsAsync(
        long studentId, StudentLibraryQueryDto query, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<StudentCollectionSummaryDto> Items, int Total)> GetPublicCollectionsAsync(
        StudentLibraryQueryDto query, CancellationToken cancellationToken = default);

    Task<StudentCollectionSummaryDto?> GetPublicCollectionSummaryAsync(
        long id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<long>> GetCollectionExamIdsAsync(
        long collectionId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentExamSummaryDto>> GetPublicExamsByIdsAsync(
        long studentId, IReadOnlyCollection<long> examIds, CancellationToken cancellationToken = default);

    Task<StudentExamSummaryDto?> GetPublicExamByIdAsync(
        long studentId, long examId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentQuestionDto>> GetPublicExamQuestionsAsync(
        long examId, CancellationToken cancellationToken = default);

}
