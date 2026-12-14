using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class PrintLayoutPresetRepository : IPrintLayoutPresetRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public PrintLayoutPresetRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<PrintLayoutPreset>> GetByOwnerAsync(long ownerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.PrintLayoutPresets
            .AsNoTracking()
            .Where(p => p.OwnerId == ownerId)
            .OrderByDescending(p => p.IsDefault)
            .ThenByDescending(p => p.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<PrintLayoutPreset?> GetByIdAsync(long id, bool asNoTracking, CancellationToken cancellationToken = default)
    {
        IQueryable<PrintLayoutPreset> query = _dbContext.PrintLayoutPresets;
        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<PrintLayoutPreset> SaveAsync(PrintLayoutPreset preset, bool clearOtherDefaults, CancellationToken cancellationToken = default)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        if (clearOtherDefaults)
        {
            List<PrintLayoutPreset> currentDefaults = await _dbContext.PrintLayoutPresets
                .Where(p => p.OwnerId == preset.OwnerId && p.IsDefault && p.Id != preset.Id)
                .ToListAsync(cancellationToken);

            foreach (PrintLayoutPreset item in currentDefaults)
            {
                item.IsDefault = false;
                item.UpdatedAt = DateTime.UtcNow;
            }
        }

        if (preset.Id == 0)
        {
            _dbContext.PrintLayoutPresets.Add(preset);
        }
        else
        {
            _dbContext.PrintLayoutPresets.Update(preset);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return preset;
    }

    public async Task DeleteAndUnlinkExamsAsync(PrintLayoutPreset preset, CancellationToken cancellationToken = default)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        List<Exam> linkedExams = await _dbContext.Exams
            .Where(e => e.PrintLayoutPresetId == preset.Id)
            .ToListAsync(cancellationToken);

        foreach (Exam exam in linkedExams)
        {
            exam.PrintLayoutPresetId = null;
            exam.UpdatedAt = DateTime.UtcNow;
        }

        _dbContext.PrintLayoutPresets.Remove(preset);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }
}
