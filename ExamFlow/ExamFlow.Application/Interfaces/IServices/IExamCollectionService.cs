using ExamFlow.Application.DTOs.Lecturer;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IExamCollectionService
{
    Task<List<ExamCollectionSummaryDto>> GetMyCollectionsAsync(long lecturerId, CancellationToken cancellationToken = default);

    Task<ExamCollectionDetailDto> GetDetailAsync(long lecturerId, long collectionId, CancellationToken cancellationToken = default);

    Task<ExamCollectionDetailDto> CreateAsync(long lecturerId, SaveCollectionRequestDto request, CancellationToken cancellationToken = default);

    Task<ExamCollectionDetailDto> UpdateAsync(long lecturerId, long collectionId, SaveCollectionRequestDto request, CancellationToken cancellationToken = default);

    Task<ShareSlugResponseDto> GetOrCreateShareSlugAsync(long lecturerId, long collectionId, CancellationToken cancellationToken = default);

    Task SoftDeleteAsync(long lecturerId, long collectionId, CancellationToken cancellationToken = default);
}
