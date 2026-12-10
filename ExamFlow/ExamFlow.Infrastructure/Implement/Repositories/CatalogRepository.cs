using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class CatalogRepository : ICatalogRepository
{
    private readonly ExamFlowDbContext _context;

    public CatalogRepository(ExamFlowDbContext context)
    {
        _context = context;
    }

    public async Task<List<Subject>> GetActiveSubjectsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Subjects
            .AsNoTracking()
            .Where(s => !s.IsHidden)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<GradeLevel>> GetActiveGradeLevelsAsync(CancellationToken cancellationToken = default)
    {
        return await _context.GradeLevels
            .AsNoTracking()
            .Where(g => !g.IsHidden)
            .OrderBy(g => g.SortOrder)
            .ThenBy(g => g.Id)
            .ToListAsync(cancellationToken);
    }
}
