using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.DTOs.Catalog;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class AdminCategoryRepository : IAdminCategoryRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public AdminCategoryRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<AdminSubjectDto>> GetSubjectsAsync(string? q, bool? isHidden, CancellationToken cancellationToken = default)
    {
        IQueryable<Subject> query = _dbContext.Subjects.AsNoTracking();

        if (isHidden.HasValue)
        {
            query = query.Where(s => s.IsHidden == isHidden.Value);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            string keyword = q.Trim().ToLower();
            query = query.Where(s =>
                s.Name.ToLower().Contains(keyword)
                || (s.Code != null && s.Code.ToLower().Contains(keyword)));
        }

        return query
            .OrderBy(s => s.Name)
            .ThenBy(s => s.Id)
            .Select(s => new AdminSubjectDto
            {
                Id = s.Id,
                Code = s.Code,
                Name = s.Name,
                IsHidden = s.IsHidden,
                FolderCount = s.Folders.Count(f => f.DeletedAt == null),
                CollectionCount = s.ExamCollections.Count(c => c.DeletedAt == null),
                CreatedAt = s.CreatedAt,
                UpdatedAt = s.UpdatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public Task<Subject?> GetSubjectByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return _dbContext.Subjects.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public Task<bool> SubjectNameExistsAsync(string name, long? excludeId = null, CancellationToken cancellationToken = default)
    {
        string normalized = name.Trim().ToLower();
        return _dbContext.Subjects.AsNoTracking().AnyAsync(
            s => s.Name.ToLower() == normalized && (!excludeId.HasValue || s.Id != excludeId.Value),
            cancellationToken);
    }

    public Task<bool> SubjectCodeExistsAsync(string code, long? excludeId = null, CancellationToken cancellationToken = default)
    {
        string normalized = code.Trim().ToLower();
        return _dbContext.Subjects.AsNoTracking().AnyAsync(
            s => s.Code != null && s.Code.ToLower() == normalized && (!excludeId.HasValue || s.Id != excludeId.Value),
            cancellationToken);
    }

    public async Task AddSubjectAsync(Subject subject, CancellationToken cancellationToken = default)
    {
        await _dbContext.Subjects.AddAsync(subject, cancellationToken);
    }

    public void RemoveSubject(Subject subject)
    {
        _dbContext.Subjects.Remove(subject);
    }

    public async Task<(int FolderCount, int CollectionCount)> GetSubjectUsageAsync(long subjectId, CancellationToken cancellationToken = default)
    {
        int folderCount = await _dbContext.Folders.AsNoTracking()
            .CountAsync(f => f.SubjectId == subjectId && f.DeletedAt == null, cancellationToken);
        int collectionCount = await _dbContext.ExamCollections.AsNoTracking()
            .CountAsync(c => c.SubjectId == subjectId && c.DeletedAt == null, cancellationToken);
        return (folderCount, collectionCount);
    }

    public Task<List<AdminGradeLevelDto>> GetGradeLevelsAsync(string? q, bool? isHidden, CancellationToken cancellationToken = default)
    {
        IQueryable<GradeLevel> query = _dbContext.GradeLevels.AsNoTracking();

        if (isHidden.HasValue)
        {
            query = query.Where(g => g.IsHidden == isHidden.Value);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            string keyword = q.Trim().ToLower();
            query = query.Where(g => g.Name.ToLower().Contains(keyword));
        }

        return query
            .OrderBy(g => g.SortOrder)
            .ThenBy(g => g.Id)
            .Select(g => new AdminGradeLevelDto
            {
                Id = g.Id,
                Name = g.Name,
                SortOrder = g.SortOrder,
                IsHidden = g.IsHidden,
                FolderCount = g.Folders.Count(f => f.DeletedAt == null),
                CollectionCount = g.ExamCollections.Count(c => c.DeletedAt == null),
                CreatedAt = g.CreatedAt,
                UpdatedAt = g.UpdatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public Task<GradeLevel?> GetGradeLevelByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return _dbContext.GradeLevels.FirstOrDefaultAsync(g => g.Id == id, cancellationToken);
    }

    public Task<bool> GradeLevelNameExistsAsync(string name, long? excludeId = null, CancellationToken cancellationToken = default)
    {
        string normalized = name.Trim().ToLower();
        return _dbContext.GradeLevels.AsNoTracking().AnyAsync(
            g => g.Name.ToLower() == normalized && (!excludeId.HasValue || g.Id != excludeId.Value),
            cancellationToken);
    }

    public async Task<int> GetMaxGradeLevelSortOrderAsync(CancellationToken cancellationToken = default)
    {
        int? max = await _dbContext.GradeLevels.AsNoTracking()
            .Select(g => (int?)g.SortOrder)
            .MaxAsync(cancellationToken);
        return max ?? 0;
    }

    public async Task AddGradeLevelAsync(GradeLevel gradeLevel, CancellationToken cancellationToken = default)
    {
        await _dbContext.GradeLevels.AddAsync(gradeLevel, cancellationToken);
    }

    public void RemoveGradeLevel(GradeLevel gradeLevel)
    {
        _dbContext.GradeLevels.Remove(gradeLevel);
    }

    public async Task<(int FolderCount, int CollectionCount)> GetGradeLevelUsageAsync(long gradeLevelId, CancellationToken cancellationToken = default)
    {
        int folderCount = await _dbContext.Folders.AsNoTracking()
            .CountAsync(f => f.GradeLevelId == gradeLevelId && f.DeletedAt == null, cancellationToken);
        int collectionCount = await _dbContext.ExamCollections.AsNoTracking()
            .CountAsync(c => c.GradeLevelId == gradeLevelId && c.DeletedAt == null, cancellationToken);
        return (folderCount, collectionCount);
    }

    public async Task<CatalogMetadataDto> GetVisibleCatalogMetadataAsync(CancellationToken cancellationToken = default)
    {
        List<CatalogSubjectDto> subjects = await _dbContext.Subjects.AsNoTracking()
            .Where(s => !s.IsHidden)
            .OrderBy(s => s.Name)
            .ThenBy(s => s.Id)
            .Select(s => new CatalogSubjectDto
            {
                Id = s.Id,
                Code = s.Code,
                Name = s.Name
            })
            .ToListAsync(cancellationToken);

        List<CatalogGradeLevelDto> gradeLevels = await _dbContext.GradeLevels.AsNoTracking()
            .Where(g => !g.IsHidden)
            .OrderBy(g => g.SortOrder)
            .ThenBy(g => g.Id)
            .Select(g => new CatalogGradeLevelDto
            {
                Id = g.Id,
                Name = g.Name,
                SortOrder = g.SortOrder
            })
            .ToListAsync(cancellationToken);

        return new CatalogMetadataDto
        {
            Subjects = subjects,
            GradeLevels = gradeLevels
        };
    }
}
