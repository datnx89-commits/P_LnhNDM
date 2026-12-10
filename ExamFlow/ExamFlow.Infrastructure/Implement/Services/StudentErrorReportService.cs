using ExamFlow.Application.DTOs.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class StudentErrorReportService : IStudentErrorReportService
{
    private const string PendingStatus = "PENDING";
    private const string ExamContentScope = "EXAM_CONTENT";
    private const string ViolationScope = "VIOLATION_OR_SYSTEM";
    private const string NotificationType = "ERROR_REPORT";

    private readonly IStudentErrorReportRepository _reportRepository;
    private readonly IStudentLibraryRepository _libraryRepository;

    public StudentErrorReportService(
        IStudentErrorReportRepository reportRepository,
        IStudentLibraryRepository libraryRepository)
    {
        _reportRepository = reportRepository;
        _libraryRepository = libraryRepository;
    }

    public async Task<PagedResponseDto<StudentErrorReportResponseDto>> GetMyReportsAsync(
        long studentId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _reportRepository.GetByReporterAsync(
            studentId,
            status,
            page,
            pageSize,
            cancellationToken);

        return new PagedResponseDto<StudentErrorReportResponseDto>
        {
            Items = items.Select(r => new StudentErrorReportResponseDto
            {
                Id = r.Id,
                ExamId = r.ExamId,
                ExamTitle = r.Exam?.Title,
                QuestionId = r.QuestionId,
                QuestionOrder = r.Question?.QuestionOrder,
                ReportScope = r.ReportScope,
                Category = r.Category,
                Description = r.Description,
                Status = r.Status,
                HandlerNote = r.HandlerNote,
                ResolvedAt = r.ResolvedAt,
                CreatedAt = r.CreatedAt
            }).ToList(),
            Pagination = StudentExamMapper.BuildPagination(page, pageSize, totalCount)
        };
    }

    public async Task<StudentErrorReportSubmitResultDto> SubmitReportAsync(
        long studentId,
        CreateStudentErrorReportRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Description))
        {
            return Failure(400, "VALIDATION_ERROR", "Thiếu mô tả lỗi", "Vui lòng nhập mô tả chi tiết lỗi cần báo cáo.");
        }

        var scope = NormalizeScope(request.ReportScope);
        Exam? exam = null;

        if (request.ExamId.HasValue)
        {
            exam = await _libraryRepository.GetPublicExamDetailAsync(request.ExamId.Value, cancellationToken);
            if (exam is null)
            {
                return Failure(404, "EXAM_NOT_FOUND", "Không tìm thấy đề công khai", "Đề kiểm tra không tồn tại hoặc đã bị ẩn.");
            }

            if (request.QuestionId.HasValue &&
                !await _reportRepository.QuestionBelongsToExamAsync(request.ExamId.Value, request.QuestionId.Value, cancellationToken))
            {
                return Failure(400, "INVALID_QUESTION", "Câu hỏi không hợp lệ", "Câu hỏi được chọn không thuộc bài kiểm tra này.");
            }
        }
        else if (scope == ExamContentScope)
        {
            return Failure(400, "EXAM_REQUIRED", "Thiếu mã đề kiểm tra", "Báo cáo lỗi nội dung đề bắt buộc phải chọn bài kiểm tra.");
        }

        // BR-16: Prevent duplicate pending report for same (reporter, exam, question).
        if (await _reportRepository.HasPendingReportAsync(studentId, request.ExamId, request.QuestionId, cancellationToken))
        {
            return Failure(
                409,
                "BR16_DUPLICATE_PENDING_REPORT",
                "Báo cáo lỗi đang chờ xử lý đã tồn tại",
                "Bạn đã gửi báo cáo cho nội dung này và giảng viên đang xử lý.");
        }

        var now = DateTime.UtcNow;
        var category = string.IsNullOrWhiteSpace(request.Category)
            ? "OTHER"
            : request.Category.Trim().ToUpperInvariant();

        var report = new ExamErrorReport
        {
            ReporterId = studentId,
            ExamId = request.ExamId,
            QuestionId = request.QuestionId,
            ReportScope = scope,
            Category = category.Length > 30 ? category[..30] : category,
            Description = request.Description.Trim(),
            Status = PendingStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        Notification? notification = null;
        if (exam is not null && scope == ExamContentScope)
        {
            notification = new Notification
            {
                UserId = exam.OwnerId,
                Type = NotificationType,
                Title = "Báo cáo lỗi đề mới",
                Message = $"Sinh viên đã gửi báo cáo lỗi cho đề \"{exam.Title}\".",
                ReferenceType = "EXAM",
                ReferenceId = exam.Id,
                IsRead = false,
                CreatedAt = now
            };
        }

        await _reportRepository.AddReportAsync(report, notification, cancellationToken);

        return new StudentErrorReportSubmitResultDto
        {
            Success = true,
            StatusCode = 201,
            Report = new StudentErrorReportResponseDto
            {
                Id = report.Id,
                ExamId = report.ExamId,
                ExamTitle = exam?.Title,
                QuestionId = report.QuestionId,
                ReportScope = report.ReportScope,
                Category = report.Category,
                Description = report.Description,
                Status = report.Status,
                CreatedAt = report.CreatedAt
            }
        };
    }

    private static string NormalizeScope(string? scope)
    {
        return string.Equals(scope?.Trim(), ViolationScope, StringComparison.OrdinalIgnoreCase)
            ? ViolationScope
            : ExamContentScope;
    }

    private static StudentErrorReportSubmitResultDto Failure(int status, string code, string title, string detail)
    {
        return new StudentErrorReportSubmitResultDto
        {
            Success = false,
            StatusCode = status,
            ErrorCode = code,
            ErrorTitle = title,
            ErrorDetail = detail
        };
    }
}
