using ExamFlow.Application.DTOs.Lecturer;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IExamCollectionService
{
    Task<List<ExamCollectionSummaryDto>> GetMyCollectionsAsync(long lecturerId, CancellationToken cancellationToken = default);

    Task<ExamCollectionDetailDto> GetDetailAsync(long lecturerId, long collectionId, CancellationToken cancellationToken = default);

    Task<ExamCollectionDetailDto> CreateAsync(long lecturerId, SaveCollectionRequestDto request, CancellationToken cancellationToken = default);

    Task<ExamCollectionDetailDto> UpdateAsync(long lecturerId, long collectionId, SaveCollectionRequestDto request, CancellationToken cancellationToken = default);

    Task<ExamCollectionDetailDto> AddExamAsync(long lecturerId, long collectionId, AddCollectionExamRequestDto request, CancellationToken cancellationToken = default);

    Task<ExamCollectionDetailDto> RemoveExamAsync(long lecturerId, long collectionId, long examId, CancellationToken cancellationToken = default);

    Task<ExamCollectionDetailDto> CloneAsync(long lecturerId, long collectionId, CloneCollectionRequestDto? request = null, CancellationToken cancellationToken = default);

    Task<ShareSlugResponseDto> GetOrCreateShareSlugAsync(long lecturerId, long collectionId, CancellationToken cancellationToken = default);

    Task SoftDeleteAsync(long lecturerId, long collectionId, CancellationToken cancellationToken = default);
}
