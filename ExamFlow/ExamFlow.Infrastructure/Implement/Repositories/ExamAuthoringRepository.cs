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
            .ThenInclude(q => q.QuestionOptions.OrderBy(o => o.OptionOrder))
            .AsSplitQuery();

        if (asNoTracking)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(e => e.Id == examId && e.DeletedAt == null, cancellationToken);
    }

    public async Task<List<Exam>> GetExamsByOwnerAsync(long ownerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Exams
            .AsNoTracking()
            .Where(e => e.OwnerId == ownerId && e.DeletedAt == null)
            .OrderByDescending(e => e.UpdatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ExamCollection>> GetCollectionsByOwnerAsync(long ownerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ExamCollections
            .AsNoTracking()
            .Include(c => c.ExamCollectionItems)
            .ThenInclude(i => i.Exam)
            .Where(c => c.OwnerId == ownerId && c.DeletedAt == null)
            .OrderByDescending(c => c.UpdatedAt)
            .ToListAsync(cancellationToken);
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
            .OrderBy(q => q.QuestionOrder)
            .ToListAsync(cancellationToken);

        var existingByOrder = existingQuestions.ToDictionary(q => q.QuestionOrder);
        var keptOrders = new HashSet<int>();
        var finalQuestions = new List<ExamQuestion>();
        var removedOptionIds = new List<long>();
        var removedQuestionIds = new List<long>();

        foreach (ExamQuestion incoming in newQuestions.OrderBy(q => q.QuestionOrder))
        {
            keptOrders.Add(incoming.QuestionOrder);
            if (existingByOrder.TryGetValue(incoming.QuestionOrder, out ExamQuestion? existing))
            {
                // Cập nhật tại chỗ chỉ khi nội dung thật sự đổi để giảm số lệnh UPDATE và giữ nguyên ID bảo toàn FK lịch sử làm bài.
                if (existing.QuestionType != incoming.QuestionType ||
                    existing.Content != incoming.Content ||
                    existing.Explanation != incoming.Explanation)
                {
                    existing.QuestionType = incoming.QuestionType;
                    existing.Content = incoming.Content;
                    existing.Explanation = incoming.Explanation;
                    existing.UpdatedAt = incoming.UpdatedAt;
                }

                var existingOpts = existing.QuestionOptions.ToDictionary(o => o.OptionOrder);
                var keptOptOrders = new HashSet<byte>();

                foreach (QuestionOption incomingOpt in incoming.QuestionOptions.OrderBy(o => o.OptionOrder))
                {
                    keptOptOrders.Add(incomingOpt.OptionOrder);
                    if (existingOpts.TryGetValue(incomingOpt.OptionOrder, out QuestionOption? existingOpt))
                    {
                        if (existingOpt.OptionLabel != incomingOpt.OptionLabel ||
                            existingOpt.Content != incomingOpt.Content ||
                            existingOpt.IsCorrect != incomingOpt.IsCorrect)
                        {
                            existingOpt.OptionLabel = incomingOpt.OptionLabel;
                            existingOpt.Content = incomingOpt.Content;
                            existingOpt.IsCorrect = incomingOpt.IsCorrect;
                        }
                    }
                    else
                    {
                        incomingOpt.QuestionId = existing.Id;
                        existing.QuestionOptions.Add(incomingOpt);
                    }
                }

                List<QuestionOption> removedOpts = existing.QuestionOptions.Where(o => !keptOptOrders.Contains(o.OptionOrder)).ToList();
                if (removedOpts.Count > 0)
                {
                    removedOptionIds.AddRange(removedOpts.Select(o => o.Id));
                    foreach (QuestionOption ro in removedOpts) existing.QuestionOptions.Remove(ro);
                    _dbContext.QuestionOptions.RemoveRange(removedOpts);
                }

                finalQuestions.Add(existing);
            }
            else
            {
                incoming.ExamId = exam.Id;
                _dbContext.ExamQuestions.Add(incoming);
                finalQuestions.Add(incoming);
            }
        }

        List<ExamQuestion> removedQuestions = existingQuestions.Where(q => !keptOrders.Contains(q.QuestionOrder)).ToList();
        if (removedQuestions.Count > 0)
        {
            removedQuestionIds.AddRange(removedQuestions.Select(q => q.Id));
            removedOptionIds.AddRange(removedQuestions.SelectMany(q => q.QuestionOptions).Select(o => o.Id));
        }

        await UnlinkQuestionReferencesAsync(removedQuestionIds, removedOptionIds, cancellationToken);
        if (removedQuestions.Count > 0)
        {
            _dbContext.ExamQuestions.RemoveRange(removedQuestions);
        }

        _dbContext.Exams.Update(exam);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        exam.ExamQuestions = finalQuestions;
        return exam;
    }

    public async Task UpdateExamMetadataAsync(Exam exam, CancellationToken cancellationToken = default)
    {
        _dbContext.Exams.Update(exam);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ExamQuestion> AddQuestionAsync(Exam exam, ExamQuestion question, CancellationToken cancellationToken = default)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        question.ExamId = exam.Id;
        _dbContext.ExamQuestions.Add(question);
        _dbContext.Exams.Update(exam);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return question;
    }

    public async Task<ExamQuestion> UpdateSingleQuestionAsync(
        Exam exam,
        ExamQuestion existing,
        List<QuestionOption> newOptions,
        CancellationToken cancellationToken = default)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var existingOpts = existing.QuestionOptions.ToDictionary(o => o.OptionOrder);
        var keptOptOrders = new HashSet<byte>();
        var removedOptionIds = new List<long>();

        foreach (QuestionOption incomingOpt in newOptions.OrderBy(o => o.OptionOrder))
        {
            keptOptOrders.Add(incomingOpt.OptionOrder);
            if (existingOpts.TryGetValue(incomingOpt.OptionOrder, out QuestionOption? existingOpt))
            {
                existingOpt.OptionLabel = incomingOpt.OptionLabel;
                existingOpt.Content = incomingOpt.Content;
                existingOpt.IsCorrect = incomingOpt.IsCorrect;
            }
            else
            {
                incomingOpt.QuestionId = existing.Id;
                existing.QuestionOptions.Add(incomingOpt);
            }
        }

        List<QuestionOption> removedOpts = existing.QuestionOptions.Where(o => !keptOptOrders.Contains(o.OptionOrder)).ToList();
        if (removedOpts.Count > 0)
        {
            removedOptionIds.AddRange(removedOpts.Select(o => o.Id));
            foreach (QuestionOption ro in removedOpts) existing.QuestionOptions.Remove(ro);
            await UnlinkQuestionReferencesAsync(new List<long>(), removedOptionIds, cancellationToken);
            _dbContext.QuestionOptions.RemoveRange(removedOpts);
        }

        _dbContext.Exams.Update(exam);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return existing;
    }

    public async Task DeleteQuestionsAndReindexAsync(Exam exam, List<long> questionIdsToDelete, CancellationToken cancellationToken = default)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        List<ExamQuestion> toRemove = exam.ExamQuestions.Where(q => questionIdsToDelete.Contains(q.Id)).ToList();
        List<long> removedQIds = toRemove.Select(q => q.Id).ToList();
        List<long> removedOIds = toRemove.SelectMany(q => q.QuestionOptions).Select(o => o.Id).ToList();

        await UnlinkQuestionReferencesAsync(removedQIds, removedOIds, cancellationToken);
        _dbContext.ExamQuestions.RemoveRange(toRemove);
        await _dbContext.SaveChangesAsync(cancellationToken);

        List<ExamQuestion> remaining = exam.ExamQuestions
            .Where(q => !questionIdsToDelete.Contains(q.Id))
            .OrderBy(q => q.QuestionOrder)
            .ToList();

        // Đánh tạm order âm để tránh đụng UNIQUE (exam_id, question_order) khi dồn số thứ tự.
        for (int i = 0; i < remaining.Count; i++) remaining[i].QuestionOrder = -(i + 1);
        await _dbContext.SaveChangesAsync(cancellationToken);

        for (int i = 0; i < remaining.Count; i++) remaining[i].QuestionOrder = i + 1;
        _dbContext.Exams.Update(exam);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    public async Task ReorderQuestionsAsync(Exam exam, List<long> orderedQuestionIds, CancellationToken cancellationToken = default)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var byId = exam.ExamQuestions.ToDictionary(q => q.Id);
        int tempOrder = 10000;
        foreach (ExamQuestion q in exam.ExamQuestions)
        {
            q.QuestionOrder = tempOrder++;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        for (int i = 0; i < orderedQuestionIds.Count; i++)
        {
            byId[orderedQuestionIds[i]].QuestionOrder = i + 1;
            byId[orderedQuestionIds[i]].UpdatedAt = DateTime.UtcNow;
        }

        _dbContext.Exams.Update(exam);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    public async Task<bool> ShareSlugExistsAsync(string slug, CancellationToken cancellationToken = default)
    {
        bool inExams = await _dbContext.Exams.AsNoTracking().AnyAsync(e => e.ShareSlug == slug, cancellationToken);
        if (inExams) return true;
        return await _dbContext.ExamCollections.AsNoTracking().AnyAsync(c => c.ShareSlug == slug, cancellationToken);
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

    public async Task<Exam?> GetPublicExamWithQuestionsBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Exams
            .AsNoTracking()
            .Include(e => e.Owner)
            .Include(e => e.ExamQuestions.OrderBy(q => q.QuestionOrder))
            .ThenInclude(q => q.QuestionOptions.OrderBy(o => o.OptionOrder))
            .AsSplitQuery()
            .FirstOrDefaultAsync(
                e => e.ShareSlug == slug
                     && e.Visibility == "PUBLIC"
                     && !e.IsModeratedHidden
                     && e.DeletedAt == null
                     && e.Owner.Status == "ACTIVE",
                cancellationToken);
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

    private async Task UnlinkQuestionReferencesAsync(List<long> removedQuestionIds, List<long> removedOptionIds, CancellationToken cancellationToken)
    {
        if (removedOptionIds.Count > 0)
        {
            List<AttemptAnswerOption> orphanOptions = await _dbContext.AttemptAnswerOptions
                .Where(a => removedOptionIds.Contains(a.SelectedOptionId))
                .ToListAsync(cancellationToken);
            if (orphanOptions.Count > 0) _dbContext.AttemptAnswerOptions.RemoveRange(orphanOptions);
        }

        if (removedQuestionIds.Count > 0)
        {
            List<ExamErrorReport> reports = await _dbContext.ExamErrorReports
                .Where(r => r.QuestionId.HasValue && removedQuestionIds.Contains(r.QuestionId.Value))
                .ToListAsync(cancellationToken);
            foreach (ExamErrorReport report in reports) report.QuestionId = null;

            List<AttemptAnswer> orphanAnswers = await _dbContext.AttemptAnswers
                .Where(a => removedQuestionIds.Contains(a.QuestionId))
                .ToListAsync(cancellationToken);
            if (orphanAnswers.Count > 0) _dbContext.AttemptAnswers.RemoveRange(orphanAnswers);
        }
    }
}
