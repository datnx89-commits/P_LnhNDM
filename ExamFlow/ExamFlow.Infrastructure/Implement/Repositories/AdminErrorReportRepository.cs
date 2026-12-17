using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ExamFlow.Infrastructure.Implement.Repositories;

public class AdminErrorReportRepository : IAdminErrorReportRepository
{
    public const string ScopeViolationOrSystem = "VIOLATION_OR_SYSTEM";

    private readonly ExamFlowDbContext _dbContext;

    public AdminErrorReportRepository(ExamFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(List<AdminErrorReportDto> Items, int TotalItems)> SearchAdminReportsAsync(
        AdminErrorReportQueryDto query,
        CancellationToken cancellationToken = default)
    {
        (int page, int pageSize) = PaginationHelper.Normalize(query.Page, query.PageSize);

        // Chỉ lấy báo cáo thuộc phạm vi Admin (VIOLATION_OR_SYSTEM), tách biệt khỏi EXAM_CONTENT của giáo viên.
        IQueryable<ExamErrorReport> baseQuery = _dbContext.ExamErrorReports.AsNoTracking()
            .Where(r => r.ReportScope == ScopeViolationOrSystem);

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            string status = query.Status.Trim().ToUpperInvariant();
            baseQuery = baseQuery.Where(r => r.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            string category = query.Category.Trim().ToUpperInvariant();
            baseQuery = baseQuery.Where(r => r.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            string keyword = query.Q.Trim().ToLower();
            baseQuery = baseQuery.Where(r =>
                r.Description.ToLower().Contains(keyword)
                || r.Reporter.FullName.ToLower().Contains(keyword)
                || r.Category.ToLower().Contains(keyword)
                || (r.Exam != null && r.Exam.Title.ToLower().Contains(keyword)));
        }

        int totalItems = await baseQuery.CountAsync(cancellationToken);

        IOrderedQueryable<ExamErrorReport> ordered = (query.Sort ?? "-createdAt").Trim() switch
        {
            "createdAt" => baseQuery.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id),
            "status" => baseQuery.OrderBy(r => r.Status).ThenByDescending(r => r.CreatedAt),
            "-status" => baseQuery.OrderByDescending(r => r.Status).ThenByDescending(r => r.CreatedAt),
            _ => baseQuery.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
        };

        List<AdminErrorReportDto> items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new AdminErrorReportDto
            {
                Id = r.Id,
                ReporterId = r.ReporterId,
                ReporterName = r.Reporter.FullName,
                ExamId = r.ExamId,
                QuestionId = r.QuestionId,
                ExamTitle = r.Exam != null ? r.Exam.Title : null,
                ReportScope = r.ReportScope,
                Category = r.Category,
                Description = r.Description,
                Status = r.Status,
                HandlerId = r.HandlerId,
                HandlerName = r.Handler != null ? r.Handler.FullName : null,
                HandlerNote = r.HandlerNote,
                ResolvedAt = r.ResolvedAt,
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        return (items, totalItems);
    }

    public Task<ExamErrorReport?> GetAdminReportByIdAsync(long reportId, CancellationToken cancellationToken = default)
    {
        return _dbContext.ExamErrorReports
            .FirstOrDefaultAsync(
                r => r.Id == reportId && r.ReportScope == ScopeViolationOrSystem,
                cancellationToken);
    }

    public Task<AdminErrorReportDto?> GetAdminReportDtoByIdAsync(long reportId, CancellationToken cancellationToken = default)
    {
        return _dbContext.ExamErrorReports.AsNoTracking()
            .Where(r => r.Id == reportId && r.ReportScope == ScopeViolationOrSystem)
            .Select(r => new AdminErrorReportDto
            {
                Id = r.Id,
                ReporterId = r.ReporterId,
                ReporterName = r.Reporter.FullName,
                ExamId = r.ExamId,
                QuestionId = r.QuestionId,
                ExamTitle = r.Exam != null ? r.Exam.Title : null,
                ReportScope = r.ReportScope,
                Category = r.Category,
                Description = r.Description,
                Status = r.Status,
                HandlerId = r.HandlerId,
                HandlerName = r.Handler != null ? r.Handler.FullName : null,
                HandlerNote = r.HandlerNote,
                ResolvedAt = r.ResolvedAt,
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<AdminReportExamReviewDto?> GetReportExamReviewAsync(
        long reportId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.ExamErrorReports.AsNoTracking()
            .Where(r => r.Id == reportId
                && r.ReportScope == ScopeViolationOrSystem
                && r.ExamId != null
                && r.Exam != null)
            .Select(r => new AdminReportExamReviewDto
            {
                Id = r.Exam!.Id,
                Title = r.Exam.Title,
                MaterialType = r.Exam.MaterialType,
                RawSourceText = r.Exam.RawSourceText,
                Visibility = r.Exam.Visibility,
                IsModeratedHidden = r.Exam.IsModeratedHidden,
                ModerationReason = r.Exam.ModerationReason,
                AnswerVisibility = r.Exam.AnswerVisibility,
                HasAnswerKey = r.Exam.HasAnswerKey,
                Questions = r.Exam.ExamQuestions
                    .OrderBy(q => q.QuestionOrder)
                    .Select(q => new AdminReportExamQuestionDto
                    {
                        Id = q.Id,
                        QuestionOrder = q.QuestionOrder,
                        QuestionType = q.QuestionType,
                        Content = q.Content,
                        Explanation = q.Explanation,
                        Options = q.QuestionOptions
                            .OrderBy(o => o.OptionOrder)
                            .Select(o => new AdminReportExamOptionDto
                            {
                                OptionLabel = o.OptionLabel,
                                Content = o.Content,
                                IsCorrect = o.IsCorrect
                            })
                            .ToList()
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);
    }
}
