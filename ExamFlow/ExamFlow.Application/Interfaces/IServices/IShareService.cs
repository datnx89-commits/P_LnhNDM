using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.DTOs.Share;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IShareService
{
    Task<ShareResolveResponseDto> ResolveSlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> ExportPublicExamPdfAsync(string slug, CancellationToken cancellationToken = default);
    Task<ExportedFileResultDto> ExportShareQrPngAsync(string slug, string publicShareBaseUrl, CancellationToken cancellationToken = default);
}
