using ExamFlow.Application.DTOs.Share;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IShareService
{
    Task<ShareResolveResponseDto> ResolveSlugAsync(string slug, CancellationToken cancellationToken = default);
}
