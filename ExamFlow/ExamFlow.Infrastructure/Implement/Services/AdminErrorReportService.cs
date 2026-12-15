using System.Text.Json;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.Implement.Utilities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class AdminErrorReportService : IAdminErrorReportService
{
    private readonly IAdminErrorReportRepository _reportRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IAdminUnitOfWork _unitOfWork;

    public AdminErrorReportService(
        IAdminErrorReportRepository reportRepository,
        INotificationRepository notificationRepository,
        IAuditLogRepository auditLogRepository,
        IAdminUnitOfWork unitOfWork)
    {
        _reportRepository = reportRepository;
        _notificationRepository = notificationRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResultDto<AdminErrorReportDto>> GetReportsAsync(
        AdminErrorReportQueryDto query,
        CancellationToken cancellationToken = default)
    {
        (int page, int pageSize) = PaginationHelper.Normalize(query.Page, query.PageSize);
        var normalizedQuery = new AdminErrorReportQueryDto
        {
            Status = query.Status,
            Category = query.Category,
            Q = query.Q,
            Page = page,
            PageSize = pageSize,
            Sort = query.Sort
        };

        var (items, totalItems) = await _reportRepository.SearchAdminReportsAsync(normalizedQuery, cancellationToken);
        return PaginationHelper.CreateResult(items, page, pageSize, totalItems);
    }

    public async Task<AdminReportExamReviewDto> GetReportExamReviewAsync(
        long reportId,
        CancellationToken cancellationToken = default)
    {
        AdminReportExamReviewDto exam = await _reportRepository.GetReportExamReviewAsync(reportId, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy đề gắn với báo cáo này.");

        exam.Title = LegacyUtf8Repair.Decode(exam.Title) ?? exam.Title;
        exam.RawSourceText = LegacyUtf8Repair.Decode(exam.RawSourceText);
        foreach (AdminReportExamQuestionDto question in exam.Questions)
        {
            question.Content = LegacyUtf8Repair.Decode(question.Content) ?? question.Content;
            question.Explanation = LegacyUtf8Repair.Decode(question.Explanation);
            foreach (AdminReportExamOptionDto option in question.Options)
            {
                option.Content = LegacyUtf8Repair.Decode(option.Content) ?? option.Content;
            }
        }

        return exam;
    }

    public async Task<AdminErrorReportDto> ResolveReportAsync(
        long actorId,
        string? ipAddress,
        long reportId,
        AdminResolveErrorReportRequestDto request,
        CancellationToken cancellationToken = default)
    {
        string nextStatus = (request.Status ?? string.Empty).Trim().ToUpperInvariant();
        if (nextStatus is not ("RESOLVED" or "DISMISSED"))
        {
            throw new AppException(400, "Trạng thái xử lý chỉ chấp nhận RESOLVED hoặc DISMISSED.");
        }

        string handlerNote = (request.HandlerNote ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(handlerNote))
        {
            throw new AppException(400, "Vui lòng nhập ghi chú xử lý.");
        }

        ExamErrorReport report = await _reportRepository.GetAdminReportByIdAsync(reportId, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy báo cáo vi phạm hoặc lỗi hệ thống thuộc phạm vi Admin.");

        if (report.Status != "PENDING")
        {
            throw new AppException(409, "Báo cáo này đã được xử lý trước đó và không thể xử lý lại.");
        }

        var before = new { report.Status, report.HandlerNote };
        DateTime nowUtc = DateTime.UtcNow;

        report.Status = nextStatus;
        report.HandlerId = actorId;
        report.HandlerNote = handlerNote;
        report.ResolvedAt = nowUtc;
        report.UpdatedAt = nowUtc;

        string action = nextStatus == "RESOLVED" ? "RESOLVE_REPORT" : "DISMISS_REPORT";
        string title = nextStatus == "RESOLVED"
            ? $"Báo cáo #{report.Id} của bạn đã được xử lý"
            : $"Báo cáo #{report.Id} của bạn đã được đóng (không vi phạm)";

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _notificationRepository.AddAsync(new Notification
            {
                UserId = report.ReporterId,
                Type = "EXAM_ERROR_RESOLVED",
                Title = title,
                Message = handlerNote,
                ReferenceType = "ERROR_REPORT",
                ReferenceId = report.Id,
                IsRead = false,
                CreatedAt = nowUtc
            }, ct);

            await _auditLogRepository.AddAsync(new AuditLog
            {
                ActorId = actorId,
                Action = action,
                TargetType = "ERROR_REPORT",
                TargetId = report.Id,
                DetailsJson = JsonSerializer.Serialize(new
                {
                    before,
                    after = new { report.Status, report.HandlerNote }
                }),
                IpAddress = ipAddress,
                CreatedAt = nowUtc
            }, ct);
        }, cancellationToken);

        return await _reportRepository.GetAdminReportDtoByIdAsync(reportId, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy báo cáo.");
    }
}
