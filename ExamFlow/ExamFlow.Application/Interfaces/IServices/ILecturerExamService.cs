using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Lecturer;

namespace ExamFlow.Application.Interfaces.IServices;

public interface ILecturerExamService
{
    Task<PagedResultDto<LecturerExamSummaryDto>> GetMyExamsAsync(
        long lecturerId,
        long? folderId,
        string? visibility,
        string? q,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<LecturerExamDetailDto> GetDetailAsync(long lecturerId, long examId, CancellationToken cancellationToken = default);

    Task MoveAsync(long lecturerId, long examId, MoveExamRequestDto request, CancellationToken cancellationToken = default);

    Task UpdateVisibilityAsync(long lecturerId, long examId, UpdateVisibilityRequestDto request, CancellationToken cancellationToken = default);

    Task<LecturerExamSummaryDto> CloneAsync(long lecturerId, long examId, CloneExamRequestDto? request, CancellationToken cancellationToken = default);

    Task SoftDeleteAsync(long lecturerId, long examId, CancellationToken cancellationToken = default);

    Task<BulkActionResultDto> BulkMoveAsync(long lecturerId, BulkMoveExamsRequestDto request, CancellationToken cancellationToken = default);

    Task<BulkActionResultDto> BulkUpdateVisibilityAsync(long lecturerId, BulkVisibilityExamsRequestDto request, CancellationToken cancellationToken = default);

    Task<BulkActionResultDto> BulkSoftDeleteAsync(long lecturerId, BulkDeleteExamsRequestDto request, CancellationToken cancellationToken = default);

    Task<List<PublicExamStatDto>> GetPublicStatsAsync(long lecturerId, CancellationToken cancellationToken = default);

    Task<List<QuestionAnalyticsDto>> GetExamAnalyticsAsync(long lecturerId, long examId, CancellationToken cancellationToken = default);

    Task RequestModerationReviewAsync(long lecturerId, long examId, CancellationToken cancellationToken = default);
}
