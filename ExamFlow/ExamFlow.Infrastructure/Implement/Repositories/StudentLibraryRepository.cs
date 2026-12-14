using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public sealed class StudentLibraryRepository(ExamFlowDbContext db) : IStudentLibraryRepository
{
    private IQueryable<VPublicLibraryExam> PublicExams => db.VPublicLibraryExams.AsNoTracking()
        .Where(view => db.Exams.Any(exam => exam.Id == view.ExamId
            && exam.Visibility == "PUBLIC"
            && !exam.IsModeratedHidden
            && exam.DeletedAt == null));

    public async Task<StudentLibraryMetaDto> GetPublicExamFacetsAsync(
        CancellationToken cancellationToken = default)
    {
        var subjects = await PublicExams
            .Select(e => new { Id = e.SubjectId, Name = e.SubjectName })
            .Distinct()
            .OrderBy(e => e.Name)
            .ToListAsync(cancellationToken);
        var grades = await PublicExams
            .Where(e => e.GradeLevelId != null && e.GradeLevelName != null)
            .Select(e => new { Id = e.GradeLevelId, Name = e.GradeLevelName })
            .Distinct()
            .OrderBy(e => e.Name)
            .ToListAsync(cancellationToken);
        return new StudentLibraryMetaDto(
            subjects.Select(s => new StudentLibraryFacetDto(s.Id, s.Name)).ToList(),
            grades.Select(g => new StudentLibraryFacetDto(g.Id!.Value, g.Name!)).ToList());
    }

    public async Task<(IReadOnlyList<StudentExamSummaryDto> Items, int Total)> GetPublicExamsAsync(
        long studentId, StudentLibraryQueryDto query, CancellationToken cancellationToken = default)
    {
        var exams = FilterExams(query);
        var total = await exams.CountAsync(cancellationToken);
        var rows = await SortExams(exams, query.Sort)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (await MapExamsAsync(studentId, rows, cancellationToken), total);
    }

    public async Task<(IReadOnlyList<StudentCollectionSummaryDto> Items, int Total)> GetPublicCollectionsAsync(
        StudentLibraryQueryDto query, CancellationToken cancellationToken = default)
    {
        var collections = db.ExamCollections.AsNoTracking()
            .Where(c => c.Visibility == "PUBLIC" && c.DeletedAt == null);

        if (query.SubjectId is long subjectId)
            collections = collections.Where(c => c.SubjectId == subjectId);
        if (query.GradeLevelId is long gradeLevelId)
            collections = collections.Where(c => c.GradeLevelId == gradeLevelId);
        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.Trim();
            collections = collections.Where(c => c.Title.Contains(term));
        }

        var total = await collections.CountAsync(cancellationToken);
        var sorted = query.Sort switch
        {
            "title" => collections.OrderBy(c => c.Title).ThenBy(c => c.Id),
            null or "newest" => collections.OrderByDescending(c => c.UpdatedAt).ThenByDescending(c => c.Id),
            _ => throw new AppException(400, "Sort không được hỗ trợ.")
        };

        var rows = await sorted.Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(c => new StudentCollectionSummaryDto(
                c.Id, c.Title, c.Description, c.SubjectId,
                c.Subject == null ? null : c.Subject.Name,
                c.GradeLevelId, c.GradeLevel == null ? null : c.GradeLevel.Name,
                c.ExamCollectionItems.Count(i => i.Exam.Visibility == "PUBLIC"
                    && !i.Exam.IsModeratedHidden && i.Exam.DeletedAt == null),
                c.UpdatedAt))
            .ToListAsync(cancellationToken);

        return (rows, total);
    }

    public Task<StudentCollectionSummaryDto?> GetPublicCollectionSummaryAsync(
        long id, CancellationToken cancellationToken = default) =>
        db.ExamCollections.AsNoTracking()
            .Where(c => c.Id == id && c.Visibility == "PUBLIC" && c.DeletedAt == null)
            .Select(c => new StudentCollectionSummaryDto(
                c.Id, c.Title, c.Description, c.SubjectId,
                c.Subject == null ? null : c.Subject.Name,
                c.GradeLevelId, c.GradeLevel == null ? null : c.GradeLevel.Name,
                c.ExamCollectionItems.Count(i => i.Exam.Visibility == "PUBLIC"
                    && !i.Exam.IsModeratedHidden && i.Exam.DeletedAt == null),
                c.UpdatedAt))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<long>> GetCollectionExamIdsAsync(
        long collectionId, CancellationToken cancellationToken = default) =>
        await db.ExamCollectionItems.AsNoTracking()
            .Where(i => i.CollectionId == collectionId)
            .OrderBy(i => i.ItemOrder).ThenBy(i => i.Id)
            .Select(i => i.ExamId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<StudentExamSummaryDto>> GetPublicExamsByIdsAsync(
        long studentId, IReadOnlyCollection<long> examIds, CancellationToken cancellationToken = default)
    {
        if (examIds.Count == 0)
            return [];

        var exams = await PublicExams
            .Where(e => examIds.Contains(e.ExamId))
            .ToListAsync(cancellationToken);

        return await MapExamsAsync(studentId, exams, cancellationToken);
    }

    public async Task<StudentExamSummaryDto?> GetPublicExamByIdAsync(
        long studentId, long examId, CancellationToken cancellationToken = default)
    {
        var exam = await PublicExams
            .SingleOrDefaultAsync(e => e.ExamId == examId, cancellationToken);
        if (exam is null)
            return null;

        var mapped = await MapExamsAsync(studentId, [exam], cancellationToken);
        return mapped[0];
    }

    public async Task<IReadOnlyList<StudentQuestionDto>> GetPublicExamQuestionsAsync(
        long examId, CancellationToken cancellationToken = default)
    {
        var questions = await db.ExamQuestions.AsNoTracking()
            .Where(q => q.ExamId == examId)
            .OrderBy(q => q.QuestionOrder)
            .ThenBy(q => q.Id)
            .Include(q => q.QuestionOptions)
            .ToListAsync(cancellationToken);

        return questions.Select((q, index) => new StudentQuestionDto(
            q.Id, index + 1, q.QuestionType, q.Content,
            q.QuestionOptions.OrderBy(o => o.OptionOrder)
                .Select(o => new StudentQuestionOptionDto(o.Id, o.OptionLabel, o.Content))
                .ToList())).ToList();
    }

    private IQueryable<VPublicLibraryExam> FilterExams(StudentLibraryQueryDto query)
    {
        var exams = PublicExams;
        if (query.SubjectId is long subjectId)
            exams = exams.Where(e => e.SubjectId == subjectId);
        if (query.GradeLevelId is long gradeLevelId)
            exams = exams.Where(e => e.GradeLevelId == gradeLevelId);
        if (query.HasAnswerKey is bool hasAnswerKey)
            exams = exams.Where(e => e.HasAnswerKey == hasAnswerKey);
        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.Trim();
            exams = exams.Where(e => e.Title.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(query.LecturerName))
        {
            var name = query.LecturerName.Trim();
            exams = exams.Where(e => e.LecturerName.Contains(name));
        }
        return exams;
    }

    private static IOrderedQueryable<VPublicLibraryExam> SortExams(
        IQueryable<VPublicLibraryExam> exams, string? sort) => sort switch
        {
            "title" => exams.OrderBy(e => e.Title).ThenBy(e => e.ExamId),
            "popular" => exams.OrderByDescending(e => e.OnlineAttemptCount).ThenByDescending(e => e.ExamId),
            null or "newest" => exams.OrderByDescending(e => e.UpdatedAt).ThenByDescending(e => e.ExamId),
            _ => throw new AppException(400, "Sort không được hỗ trợ.")
        };

    private async Task<List<StudentExamSummaryDto>> MapExamsAsync(
        long studentId, IReadOnlyList<VPublicLibraryExam> exams, CancellationToken cancellationToken)
    {
        var ids = exams.Select(e => e.ExamId).ToArray();
        var bookmarks = await db.ExamBookmarks.AsNoTracking()
            .Where(b => b.StudentId == studentId && ids.Contains(b.ExamId))
            .Select(b => b.ExamId)
            .ToListAsync(cancellationToken);
        var attempts = await db.ExamAttempts.AsNoTracking()
            .Where(a => a.StudentId == studentId && ids.Contains(a.ExamId))
            .GroupBy(a => a.ExamId)
            .Select(g => new { ExamId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ExamId, x => x.Count, cancellationToken);
        var saved = bookmarks.ToHashSet();

        return exams.Select(e => new StudentExamSummaryDto(
            e.ExamId, e.Title, e.MaterialType, e.DefaultPaperSize,
            e.AnswerVisibility, e.HasAnswerKey, e.QuestionCount,
            e.SubjectId, e.SubjectName, e.GradeLevelId, e.GradeLevelName,
            e.LecturerId, e.LecturerName, saved.Contains(e.ExamId),
            attempts.GetValueOrDefault(e.ExamId), e.UpdatedAt)).ToList();
    }
}
