using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class LecturerErrorReportService : ILecturerErrorReportService
{
    private readonly ILecturerErrorReportRepository _reportRepository;
    private readonly INotificationService _notificationService;

    public LecturerErrorReportService(
        ILecturerErrorReportRepository reportRepository,
        INotificationService notificationService)
    {
        _reportRepository = reportRepository;
        _notificationService = notificationService;
    }

    public async Task<List<LecturerErrorReportDto>> GetReportsAsync(
        long lecturerId,
        string? status,
        long? examId,
        CancellationToken cancellationToken = default)
    {
        List<ExamErrorReport> reports = await _reportRepository.GetByLecturerAsync(lecturerId, status, examId, cancellationToken);
        return reports.Select(MapToDto).ToList();
    }

    public async Task<LecturerErrorReportDto> HandleReportAsync(
        long lecturerId,
        long reportId,
        HandleErrorReportRequestDto request,
        CancellationToken cancellationToken = default)
    {
        string status = (request.Status ?? string.Empty).Trim().ToUpperInvariant();
        if (status != "RESOLVED" && status != "DISMISSED")
        {
            throw new AppException(400, "Trạng thái xử lý chỉ được là RESOLVED hoặc DISMISSED.");
        }

        ExamErrorReport report = await _reportRepository.GetByIdForLecturerAsync(reportId, lecturerId, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy báo cáo lỗi.");

        DateTime nowUtc = DateTime.UtcNow;
        report.Status = status;
        report.HandlerId = lecturerId;
        report.HandlerNote = string.IsNullOrWhiteSpace(request.HandlerNote) ? null : request.HandlerNote.Trim();
        report.ResolvedAt = nowUtc;
        report.UpdatedAt = nowUtc;

        await _reportRepository.SaveChangesAsync(cancellationToken);

        // BR-16: Tự động gửi thông báo phản hồi đến Sinh viên đã báo cáo lỗi.
        string examTitle = report.Exam?.Title ?? "bài kiểm tra";
        string statusText = status == "RESOLVED" ? "đã được giảng viên xử lý" : "đã bị giảng viên từ chối";
        string message = string.IsNullOrWhiteSpace(report.HandlerNote)
            ? $"Báo cáo lỗi của bạn cho đề \"{examTitle}\" {statusText}."
            : $"Báo cáo lỗi cho đề \"{examTitle}\" {statusText}. Phản hồi: {report.HandlerNote}";

        await _notificationService.CreateAsync(
            report.ReporterId,
            "ERROR_REPORT_RESOLVED",
            $"Phản hồi báo cáo lỗi đề \"{examTitle}\"",
            message,
            "EXAM_ERROR_REPORT",
            report.Id,
            cancellationToken);

        return MapToDto(report);
    }

    private static LecturerErrorReportDto MapToDto(ExamErrorReport r)
    {
        return new LecturerErrorReportDto
        {
            Id = r.Id,
            ExamId = r.ExamId,
            ExamTitle = r.Exam?.Title ?? "Bài kiểm tra",
            QuestionId = r.QuestionId,
            QuestionLabel = r.Question is not null ? $"Câu {r.Question.QuestionOrder}" : "Toàn đề",
            ReporterName = r.Reporter?.FullName ?? "Sinh viên",
            Category = r.Category,
            Description = r.Description,
            Status = r.Status,
            HandlerNote = r.HandlerNote,
            CreatedAt = r.CreatedAt
        };
    }
}
