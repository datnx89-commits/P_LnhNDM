using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class HeaderTemplateRepository : IHeaderTemplateRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public HeaderTemplateRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<HeaderTemplate>> GetByOwnerAsync(long ownerId, string? q = null, CancellationToken cancellationToken = default)
    {
        IQueryable<HeaderTemplate> query = _dbContext.HeaderTemplates
            .AsNoTracking()
            .Where(h => h.OwnerId == ownerId);

        if (!string.IsNullOrWhiteSpace(q))
        {
            string term = q.Trim();
            query = query.Where(h =>
                h.Name.Contains(term)
                || (h.SchoolName != null && h.SchoolName.Contains(term))
                || (h.DepartmentName != null && h.DepartmentName.Contains(term)));
        }

        return await query
            .OrderByDescending(h => h.IsDefault)
            .ThenByDescending(h => h.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<HeaderTemplate?> GetByIdAsync(long id, bool asNoTracking, CancellationToken cancellationToken = default)
    {
        IQueryable<HeaderTemplate> query = _dbContext.HeaderTemplates;
        if (asNoTracking) query = query.AsNoTracking();
        return await query.FirstOrDefaultAsync(h => h.Id == id, cancellationToken);
    }

    public async Task<List<Exam>> GetExamsUsingTemplateAsync(long ownerId, long templateId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Exams
            .AsNoTracking()
            .Where(e => e.OwnerId == ownerId && e.HeaderTemplateId == templateId && e.DeletedAt == null)
            .OrderByDescending(e => e.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<HeaderTemplate> SaveAsync(HeaderTemplate template, bool clearOtherDefaults, CancellationToken cancellationToken = default)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        if (clearOtherDefaults)
        {
            List<HeaderTemplate> currentDefaults = await _dbContext.HeaderTemplates
                .Where(h => h.OwnerId == template.OwnerId && h.IsDefault && h.Id != template.Id)
                .ToListAsync(cancellationToken);

            foreach (HeaderTemplate item in currentDefaults)
            {
                item.IsDefault = false;
                item.UpdatedAt = DateTime.UtcNow;
            }
        }

        if (template.Id == 0) _dbContext.HeaderTemplates.Add(template);
        else _dbContext.HeaderTemplates.Update(template);

        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return template;
    }

    public async Task DeleteAndUnlinkExamsAsync(HeaderTemplate template, CancellationToken cancellationToken = default)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        List<Exam> linkedExams = await _dbContext.Exams
            .Where(e => e.HeaderTemplateId == template.Id)
            .ToListAsync(cancellationToken);

        foreach (Exam exam in linkedExams)
        {
            exam.HeaderTemplateId = null;
            exam.UpdatedAt = DateTime.UtcNow;
        }

        _dbContext.HeaderTemplates.Remove(template);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }
}
