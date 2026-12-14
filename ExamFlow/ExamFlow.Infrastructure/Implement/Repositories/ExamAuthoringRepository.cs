using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class ExamAuthoringRepository : IExamAuthoringRepository
{
    private readonly ExamFlowDbContext _dbContext;

    public ExamAuthoringRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<Folder>> GetFoldersByOwnerAsync(long ownerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Folders
            .AsNoTracking()
            .Where(f => f.OwnerId == ownerId && f.DeletedAt == null)
            .OrderBy(f => f.Level)
            .ThenBy(f => f.SortOrder)
            .ThenBy(f => f.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> FolderBelongsToOwnerAsync(long folderId, long ownerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Folders
            .AsNoTracking()
            .AnyAsync(f => f.Id == folderId && f.OwnerId == ownerId && f.DeletedAt == null, cancellationToken);
    }

    public async Task<Exam?> GetByIdWithQuestionsAsync(long examId, bool asNoTracking, CancellationToken cancellationToken = default)
    {
        IQueryable<Exam> query = _dbContext.Exams
            .Include(e => e.ExamQuestions.OrderBy(q => q.QuestionOrder))
            .ThenInclude(q => q.QuestionOptions.OrderBy(o => o.OptionOrder));

        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(e => e.Id == examId && e.DeletedAt == null, cancellationToken);
    }

    public async Task<Exam> CreateExamWithQuestionsAsync(Exam exam, CancellationToken cancellationToken = default)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        _dbContext.Exams.Add(exam);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return exam;
    }

    public async Task<Exam> UpdateExamWithQuestionsAsync(Exam exam, List<ExamQuestion> newQuestions, CancellationToken cancellationToken = default)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        List<ExamQuestion> existingQuestions = await _dbContext.ExamQuestions
            .Include(q => q.QuestionOptions)
            .Where(q => q.ExamId == exam.Id)
            .ToListAsync(cancellationToken);

        if (existingQuestions.Count > 0)
        {
            _dbContext.ExamQuestions.RemoveRange(existingQuestions);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        foreach (ExamQuestion question in newQuestions)
        {
            question.ExamId = exam.Id;
        }

        _dbContext.ExamQuestions.AddRange(newQuestions);
        _dbContext.Exams.Update(exam);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        exam.ExamQuestions = newQuestions;
        return exam;
    }

    public async Task<bool> ShareSlugExistsAsync(string slug, CancellationToken cancellationToken = default)
    {
        bool inExams = await _dbContext.Exams
            .AsNoTracking()
            .AnyAsync(e => e.ShareSlug == slug, cancellationToken);

        if (inExams)
        {
            return true;
        }

        return await _dbContext.ExamCollections
            .AsNoTracking()
            .AnyAsync(c => c.ShareSlug == slug, cancellationToken);
    }

    public async Task UpdateShareSettingsAsync(Exam exam, CancellationToken cancellationToken = default)
    {
        _dbContext.Exams.Update(exam);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<VPublicLibraryExam?> GetPublicLibraryExamBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        return await _dbContext.VPublicLibraryExams
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.ShareSlug == slug, cancellationToken);
    }

    public async Task<ExamCollection?> GetPublicCollectionBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ExamCollections
            .AsNoTracking()
            .Include(c => c.Owner)
            .Include(c => c.Subject)
            .Include(c => c.GradeLevel)
            .Include(c => c.ExamCollectionItems.OrderBy(i => i.ItemOrder))
            .ThenInclude(i => i.Exam)
            .FirstOrDefaultAsync(
                c => c.ShareSlug == slug
                     && c.Visibility == "PUBLIC"
                     && c.DeletedAt == null
                     && c.Owner.Status == "ACTIVE",
                cancellationToken);
    }
}
