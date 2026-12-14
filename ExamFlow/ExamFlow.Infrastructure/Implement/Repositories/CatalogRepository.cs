using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class CatalogRepository : ICatalogRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public CatalogRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<Subject>> GetVisibleSubjectsAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.Subjects
            .AsNoTracking()
            .Where(s => !s.IsHidden)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<List<GradeLevel>> GetVisibleGradeLevelsAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.GradeLevels
            .AsNoTracking()
            .Where(g => !g.IsHidden)
            .OrderBy(g => g.SortOrder)
            .ThenBy(g => g.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<Subject?> GetVisibleSubjectByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return _dbContext.Subjects
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id && !s.IsHidden, cancellationToken);
    }

    public Task<GradeLevel?> GetVisibleGradeLevelByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return _dbContext.GradeLevels
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id && !g.IsHidden, cancellationToken);
    }
}
