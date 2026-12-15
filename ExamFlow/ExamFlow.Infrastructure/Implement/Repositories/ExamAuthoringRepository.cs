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
            .OrderBy(q => q.QuestionOrder)
            .ToListAsync(cancellationToken);

        var existingByOrder = existingQuestions.ToDictionary(q => q.QuestionOrder);
        var keptQuestionOrders = new HashSet<int>();
        var finalQuestions = new List<ExamQuestion>();
        var removedOptionIds = new List<long>();
        var removedQuestionIds = new List<long>();

        foreach (ExamQuestion incoming in newQuestions.OrderBy(q => q.QuestionOrder))
        {
            keptQuestionOrders.Add(incoming.QuestionOrder);

            if (existingByOrder.TryGetValue(incoming.QuestionOrder, out ExamQuestion? existing))
            {
                // Cập nhật tại chỗ để giữ nguyên ID câu hỏi/đáp án, tránh lỗi FK với lịch sử làm bài của Sinh viên.
                existing.QuestionType = incoming.QuestionType;
                existing.Content = incoming.Content;
                existing.Explanation = incoming.Explanation;
                existing.UpdatedAt = incoming.UpdatedAt;

                var existingOptsByOrder = existing.QuestionOptions.ToDictionary(o => o.OptionOrder);
                var keptOptOrders = new HashSet<byte>();

                foreach (QuestionOption incomingOpt in incoming.QuestionOptions.OrderBy(o => o.OptionOrder))
                {
                    keptOptOrders.Add(incomingOpt.OptionOrder);
                    if (existingOptsByOrder.TryGetValue(incomingOpt.OptionOrder, out QuestionOption? existingOpt))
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

                List<QuestionOption> removedOpts = existing.QuestionOptions
                    .Where(o => !keptOptOrders.Contains(o.OptionOrder))
                    .ToList();
                if (removedOpts.Count > 0)
                {
                    removedOptionIds.AddRange(removedOpts.Select(o => o.Id));
                    foreach (QuestionOption ro in removedOpts)
                    {
                        existing.QuestionOptions.Remove(ro);
                    }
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

        List<ExamQuestion> removedQuestions = existingQuestions
            .Where(q => !keptQuestionOrders.Contains(q.QuestionOrder))
            .ToList();
        if (removedQuestions.Count > 0)
        {
            removedQuestionIds.AddRange(removedQuestions.Select(q => q.Id));
            removedOptionIds.AddRange(removedQuestions.SelectMany(q => q.QuestionOptions).Select(o => o.Id));
        }

        // Gỡ tham chiếu FK từ bài làm/báo cáo lỗi chỉ cho các câu hỏi hoặc phương án bị xóa hẳn.
        if (removedOptionIds.Count > 0)
        {
            List<AttemptAnswerOption> orphanOptionLinks = await _dbContext.AttemptAnswerOptions
                .Where(aao => removedOptionIds.Contains(aao.SelectedOptionId))
                .ToListAsync(cancellationToken);
            if (orphanOptionLinks.Count > 0)
            {
                _dbContext.AttemptAnswerOptions.RemoveRange(orphanOptionLinks);
            }
        }

        if (removedQuestionIds.Count > 0)
        {
            List<ExamErrorReport> linkedReports = await _dbContext.ExamErrorReports
                .Where(r => r.QuestionId.HasValue && removedQuestionIds.Contains(r.QuestionId.Value))
                .ToListAsync(cancellationToken);
            foreach (ExamErrorReport report in linkedReports)
            {
                report.QuestionId = null;
            }

            List<AttemptAnswer> orphanAnswers = await _dbContext.AttemptAnswers
                .Where(a => removedQuestionIds.Contains(a.QuestionId))
                .ToListAsync(cancellationToken);
            if (orphanAnswers.Count > 0)
            {
                _dbContext.AttemptAnswers.RemoveRange(orphanAnswers);
            }

            _dbContext.ExamQuestions.RemoveRange(removedQuestions);
        }

        _dbContext.Exams.Update(exam);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        exam.ExamQuestions = finalQuestions;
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
