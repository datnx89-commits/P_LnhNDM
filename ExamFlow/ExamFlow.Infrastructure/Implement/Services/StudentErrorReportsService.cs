using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public sealed class StudentErrorReportsService(
    IStudentErrorReportsRepository repository,
    INotificationService? notifications = null) : IStudentErrorReportsService
{
    public async Task WithdrawAsync(long studentId, long reportId, CancellationToken cancellationToken)
    {
        if (!await repository.WithdrawPendingAsync(studentId, reportId, cancellationToken))
            throw new AppException(404, "Báo cáo không tồn tại hoặc không còn chờ xử lý.");
    }

    public async Task<IReadOnlyList<StudentErrorReportDto>> GetAsync(
        long studentId, CancellationToken cancellationToken)
    {
        var reports = await repository.GetByReporterAsync(studentId, cancellationToken);
        return reports.Select(r => new StudentErrorReportDto(
            r.Id, r.ExamId, r.QuestionId, r.ReportScope, r.Category,
            r.Description, r.Status, r.CreatedAt, r.HandlerNote,
            r.Exam?.Title)).ToList();
    }

    public async Task<StudentErrorReportDto> CreateAsync(
        long studentId, CreateStudentErrorReportDto request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Description)
            || request.Description.Length > 4000
            || string.IsNullOrWhiteSpace(request.Category)
            || request.Category.Length > 30)
            throw new AppException(400, "Nội dung hoặc loại báo cáo không hợp lệ.");

        if (request.ReportScope == "EXAM_CONTENT")
        {
            if (request.ExamId is null || request.QuestionId is null)
                throw new AppException(400, "Báo lỗi nội dung cần examId và questionId.");

            var questionIsPublic = await repository.IsPublicQuestionAvailableAsync(
                request.ExamId.Value, request.QuestionId.Value, cancellationToken);
            if (!questionIsPublic)
                throw new AppException(404, "Câu hỏi hoặc đề không còn khả dụng.");

            var pending = await repository.HasPendingReportAsync(
                studentId, request.ExamId.Value, request.QuestionId.Value, cancellationToken);
            if (pending)
                throw Duplicate();
        }
        else if (request.ReportScope == "VIOLATION_OR_SYSTEM")
        {
            if (request.QuestionId is not null)
                throw new AppException(400, "Báo cáo hệ thống không dùng questionId.");
            if (request.ExamId is long examId
                && !await repository.IsPublicExamAvailableAsync(examId, cancellationToken))
                throw new AppException(404, "Đề không còn khả dụng.");
        }
        else
        {
            throw new AppException(400, "ReportScope không được hỗ trợ.");
        }

        var now = DateTime.UtcNow;
        var report = new ExamErrorReport
        {
            ReporterId = studentId,
            ExamId = request.ExamId,
            QuestionId = request.QuestionId,
            ReportScope = request.ReportScope,
            Category = request.Category.Trim(),
            Description = request.Description.Trim(),
            Status = "PENDING",
            CreatedAt = now,
            UpdatedAt = now
        };

        if (!await repository.TryAddReportAsync(report, cancellationToken))
            throw Duplicate();

        if (report.ReportScope == "EXAM_CONTENT" && report.ExamId.HasValue && notifications is not null)
        {
            var owner = await repository.GetExamOwnerAsync(report.ExamId.Value, cancellationToken);
            if (owner is not null)
            {
                await notifications.CreateAsync(
                    owner.Value.OwnerId,
                    "EXAM_ERROR_REPORTED",
                    "Có báo cáo lỗi đề mới",
                    $"Sinh viên vừa báo lỗi cho đề \"{owner.Value.Title}\": {report.Description}",
                    "EXAM_ERROR_REPORT",
                    report.Id,
                    cancellationToken);
            }
        }
        else if (report.ReportScope == "VIOLATION_OR_SYSTEM" && notifications is not null)
        {
            List<long> adminIds = await repository.GetActiveAdminIdsAsync(cancellationToken);
            foreach (long adminId in adminIds)
            {
                await notifications.CreateAsync(
                    adminId,
                    "SYSTEM",
                    "Có báo cáo vi phạm / lỗi hệ thống mới",
                    $"Sinh viên vừa gửi báo cáo ({report.Category}): {report.Description}",
                    "EXAM_ERROR_REPORT",
                    report.Id,
                    cancellationToken);
            }
        }

        return new StudentErrorReportDto(
            report.Id, report.ExamId, report.QuestionId,
            report.ReportScope, report.Category, report.Description,
            report.Status, report.CreatedAt);
    }

    private static AppException Duplicate() =>
        new(409, "Báo cáo đang chờ xử lý đã tồn tại.", code: "BR16_DUPLICATE_PENDING_REPORT");
}
