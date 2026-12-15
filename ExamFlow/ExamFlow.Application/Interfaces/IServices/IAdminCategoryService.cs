using ExamFlow.Application.DTOs.Admin;

namespace ExamFlow.Application.Interfaces.IServices;

public interface IAdminCategoryService
{
    Task<List<AdminSubjectDto>> GetSubjectsAsync(string? q, bool? isHidden, CancellationToken cancellationToken = default);

    Task<AdminSubjectDto> CreateSubjectAsync(
        long actorId,
        string? ipAddress,
        AdminCreateSubjectRequestDto request,
        CancellationToken cancellationToken = default);

    Task<AdminSubjectDto> UpdateSubjectAsync(
        long actorId,
        string? ipAddress,
        long subjectId,
        AdminUpdateSubjectRequestDto request,
        CancellationToken cancellationToken = default);

    Task<List<AdminGradeLevelDto>> GetGradeLevelsAsync(string? q, bool? isHidden, CancellationToken cancellationToken = default);

    Task<AdminGradeLevelDto> CreateGradeLevelAsync(
        long actorId,
        string? ipAddress,
        AdminCreateGradeLevelRequestDto request,
        CancellationToken cancellationToken = default);

    Task<AdminGradeLevelDto> UpdateGradeLevelAsync(
        long actorId,
        string? ipAddress,
        long gradeLevelId,
        AdminUpdateGradeLevelRequestDto request,
        CancellationToken cancellationToken = default);

    Task<AdminConvertedCategoryDto> ConvertCategoryAsync(
        long actorId,
        string? ipAddress,
        AdminConvertCategoryRequestDto request,
        CancellationToken cancellationToken = default);
}
