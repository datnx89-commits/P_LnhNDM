using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IAdminModerationService
{
    Task<PagedResultDto<AdminPublicExamDto>> GetPublicExamsAsync(
        AdminModerationQueryDto query,
        CancellationToken cancellationToken = default);

    Task<AdminModerationExamReviewDto> GetPublicExamReviewAsync(
        long examId,
        CancellationToken cancellationToken = default);

    Task<AdminPublicExamDto> ModerateExamAsync(
        long actorId,
        string? ipAddress,
        long examId,
        AdminModerateExamRequestDto request,
        CancellationToken cancellationToken = default);
}
