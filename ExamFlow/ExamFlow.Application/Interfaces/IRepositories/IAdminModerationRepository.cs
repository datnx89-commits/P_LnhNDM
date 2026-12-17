using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IAdminModerationRepository
{
    Task<(List<AdminPublicExamDto> Items, int TotalItems)> SearchPublicExamsAsync(
        AdminModerationQueryDto query,
        CancellationToken cancellationToken = default);

    Task<Exam?> GetPublicExamForModerationAsync(long examId, CancellationToken cancellationToken = default);

    Task<AdminPublicExamDto?> GetPublicExamDtoByIdAsync(long examId, CancellationToken cancellationToken = default);

    Task<AdminModerationExamReviewDto?> GetPublicExamReviewAsync(long examId, CancellationToken cancellationToken = default);
}
