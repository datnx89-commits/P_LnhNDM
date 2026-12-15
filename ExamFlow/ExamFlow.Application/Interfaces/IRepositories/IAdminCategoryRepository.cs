using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.DTOs.Catalog;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IAdminCategoryRepository
{
    Task<List<AdminSubjectDto>> GetSubjectsAsync(string? q, bool? isHidden, CancellationToken cancellationToken = default);

    Task<Subject?> GetSubjectByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<bool> SubjectNameExistsAsync(string name, long? excludeId = null, CancellationToken cancellationToken = default);

    Task<bool> SubjectCodeExistsAsync(string code, long? excludeId = null, CancellationToken cancellationToken = default);

    Task AddSubjectAsync(Subject subject, CancellationToken cancellationToken = default);

    void RemoveSubject(Subject subject);

    Task<(int FolderCount, int CollectionCount)> GetSubjectUsageAsync(long subjectId, CancellationToken cancellationToken = default);

    Task<List<AdminGradeLevelDto>> GetGradeLevelsAsync(string? q, bool? isHidden, CancellationToken cancellationToken = default);

    Task<GradeLevel?> GetGradeLevelByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<bool> GradeLevelNameExistsAsync(string name, long? excludeId = null, CancellationToken cancellationToken = default);

    Task<int> GetMaxGradeLevelSortOrderAsync(CancellationToken cancellationToken = default);

    Task AddGradeLevelAsync(GradeLevel gradeLevel, CancellationToken cancellationToken = default);

    void RemoveGradeLevel(GradeLevel gradeLevel);

    Task<(int FolderCount, int CollectionCount)> GetGradeLevelUsageAsync(long gradeLevelId, CancellationToken cancellationToken = default);

    Task<CatalogMetadataDto> GetVisibleCatalogMetadataAsync(CancellationToken cancellationToken = default);
}
