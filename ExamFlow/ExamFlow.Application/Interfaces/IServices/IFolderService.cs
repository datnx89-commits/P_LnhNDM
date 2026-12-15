using ExamFlow.Application.DTOs.Lecturer;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IFolderService
{
    Task<List<FolderNodeDto>> GetTreeAsync(long lecturerId, CancellationToken cancellationToken = default);

    Task<FolderDetailDto> GetDetailAsync(long lecturerId, long folderId, CancellationToken cancellationToken = default);

    Task<FolderNodeDto> CreateAsync(long lecturerId, CreateFolderRequestDto request, CancellationToken cancellationToken = default);

    Task<FolderNodeDto> UpdateAsync(long lecturerId, long folderId, UpdateFolderRequestDto request, CancellationToken cancellationToken = default);

    Task UpdateFolderExamsVisibilityAsync(long lecturerId, long folderId, UpdateVisibilityRequestDto request, CancellationToken cancellationToken = default);

    Task SoftDeleteAsync(long lecturerId, long folderId, CancellationToken cancellationToken = default);
}
