using System.Text.Json;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Admin;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class AdminModerationService : IAdminModerationService
{
    private readonly IAdminModerationRepository _moderationRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IAdminUnitOfWork _unitOfWork;

    public AdminModerationService(
        IAdminModerationRepository moderationRepository,
        INotificationRepository notificationRepository,
        IAuditLogRepository auditLogRepository,
        IAdminUnitOfWork unitOfWork)
    {
        _moderationRepository = moderationRepository;
        _notificationRepository = notificationRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResultDto<AdminPublicExamDto>> GetPublicExamsAsync(
        AdminModerationQueryDto query,
        CancellationToken cancellationToken = default)
    {
        (int page, int pageSize) = PaginationHelper.Normalize(query.Page, query.PageSize);
        var normalizedQuery = new AdminModerationQueryDto
        {
            IsModeratedHidden = query.IsModeratedHidden,
            SubjectId = query.SubjectId,
            Q = query.Q,
            Page = page,
            PageSize = pageSize,
            Sort = query.Sort
        };

        var (items, totalItems) = await _moderationRepository.SearchPublicExamsAsync(normalizedQuery, cancellationToken);
        return PaginationHelper.CreateResult(items, page, pageSize, totalItems);
    }

    public async Task<AdminPublicExamDto> ModerateExamAsync(
        long actorId,
        string? ipAddress,
        long examId,
        AdminModerateExamRequestDto request,
        CancellationToken cancellationToken = default)
    {
        string reason = (request.ModerationReason ?? string.Empty).Trim();
        if (request.IsModeratedHidden && string.IsNullOrWhiteSpace(reason))
        {
            throw new AppException(400, "Vui lòng nhập lý do kiểm duyệt khi ẩn đề công khai.");
        }

        if (reason.Length > 500)
        {
            throw new AppException(400, "Lý do kiểm duyệt tối đa 500 ký tự.");
        }

        Exam exam = await _moderationRepository.GetPublicExamForModerationAsync(examId, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy đề công khai.");

        if (exam.IsModeratedHidden == request.IsModeratedHidden)
        {
            throw new AppException(422, request.IsModeratedHidden
                ? "Đề này đã bị ẩn kiểm duyệt trước đó."
                : "Đề này hiện đang hiển thị.");
        }

        var before = new { exam.IsModeratedHidden, exam.ModerationReason };
        DateTime nowUtc = DateTime.UtcNow;

        exam.IsModeratedHidden = request.IsModeratedHidden;
        exam.ModerationReason = request.IsModeratedHidden ? reason : null;
        exam.ModeratedBy = actorId;
        exam.ModeratedAt = nowUtc;
        exam.UpdatedAt = nowUtc;

        string action = request.IsModeratedHidden ? "HIDE_PUBLIC_EXAM" : "SHOW_PUBLIC_EXAM";
        string notificationTitle = request.IsModeratedHidden
            ? $"Đề \"{exam.Title}\" đã bị ẩn bởi Quản trị viên"
            : $"Đề \"{exam.Title}\" đã được khôi phục hiển thị";
        string notificationMessage = request.IsModeratedHidden
            ? $"Lý do: {reason}"
            : string.IsNullOrWhiteSpace(reason)
                ? "Quản trị viên đã gỡ bỏ trạng thái ẩn kiểm duyệt cho đề thi công khai của bạn."
                : $"Ghi chú từ Quản trị viên: {reason}";

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _notificationRepository.AddAsync(new Notification
            {
                UserId = exam.OwnerId,
                Type = "EXAM_MODERATION",
                Title = notificationTitle.Length > 255 ? notificationTitle[..255] : notificationTitle,
                Message = notificationMessage,
                ReferenceType = "EXAM",
                ReferenceId = exam.Id,
                IsRead = false,
                CreatedAt = nowUtc
            }, ct);

            await _auditLogRepository.AddAsync(new AuditLog
            {
                ActorId = actorId,
                Action = action,
                TargetType = "EXAM",
                TargetId = exam.Id,
                DetailsJson = JsonSerializer.Serialize(new
                {
                    before,
                    after = new { exam.IsModeratedHidden, exam.ModerationReason }
                }),
                IpAddress = ipAddress,
                CreatedAt = nowUtc
            }, ct);
        }, cancellationToken);

        return await _moderationRepository.GetPublicExamDtoByIdAsync(examId, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy đề công khai.");
    }
}
