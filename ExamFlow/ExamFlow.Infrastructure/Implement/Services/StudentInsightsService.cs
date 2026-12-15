using System.Text.Json;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;

namespace ExamFlow.Infrastructure.Implement.Services;

public sealed class StudentInsightsService(
    IStudentInsightsRepository repository,
    IStudentBookmarksService bookmarks) : IStudentInsightsService
{
    public Task<PagedResultDto<StudentAttemptSummaryDto>> GetAttemptsAsync(
        long studentId, long? subjectId, string? mode, int page, int pageSize,
        CancellationToken cancellationToken)
        => SearchAttemptsAsync(studentId, subjectId, mode, null, null, null, page, pageSize, cancellationToken);

    public async Task<PagedResultDto<StudentAttemptSummaryDto>> SearchAttemptsAsync(
        long studentId, long? subjectId, string? mode, string? query, DateTime? from, DateTime? to,
        int page, int pageSize, CancellationToken cancellationToken)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            throw new AppException(400, "Page phải từ 1 và pageSize phải từ 1 đến 100.");
        if (mode is not null and not ("ONLINE" or "OFFLINE_CHECK"))
            throw new AppException(400, "Mode không được hỗ trợ.");
        if (query?.Length > 200 || (from.HasValue && to.HasValue && from > to)
            || to?.Date == DateTime.MaxValue.Date)
            throw new AppException(400, "Bộ lọc lịch sử không hợp lệ.");

        var (items, total) = await repository.SearchAttemptsAsync(
            studentId, subjectId, mode, query?.Trim(), from, to, page, pageSize, cancellationToken);

        return new PagedResultDto<StudentAttemptSummaryDto>
        {
            Items = items.ToList(),
            Pagination = new PaginationDto
            {
                Page = page,
                PageSize = pageSize,
                TotalItems = total,
                TotalPages = (int)Math.Ceiling((double)total / pageSize)
            }
        };
    }

    public async Task<StudentAttemptDetailDto> GetAttemptAsync(
        long studentId, long attemptId, CancellationToken cancellationToken)
    {
        var attempt = await repository.GetAttemptDetailAsync(attemptId, cancellationToken)
            ?? throw new AppException(404, "Lượt làm không tồn tại.");
        if (attempt.StudentId != studentId)
            throw new AppException(403, "Bạn không sở hữu lượt làm này.");
        if (attempt.Status != "SUBMITTED")
            throw new AppException(409, "Lượt làm chưa được nộp.");

        var isPublic = attempt.Exam.Visibility == "PUBLIC"
            && !attempt.Exam.IsModeratedHidden
            && attempt.Exam.DeletedAt == null;
        var canReveal = isPublic && attempt.Exam.AnswerVisibility == "WITH_ANSWERS";
        var title = isPublic ? attempt.Exam.Title : "Đề không còn khả dụng";

        var summary = new StudentAttemptSummaryDto(
            attempt.Id, attempt.ExamId, title, attempt.AttemptMode,
            attempt.Status, attempt.TotalQuestions,
            canReveal ? attempt.CorrectCount : null,
            canReveal ? attempt.ScorePercentage : null,
            attempt.StartedAt, attempt.SubmittedAt);

        var order = ReadOrder(attempt.QuestionOrderSnapshot);
        var orderIndex = order
            .Select((questionId, index) => (questionId, index))
            .ToDictionary(x => x.questionId, x => x.index);

        var answers = attempt.AttemptAnswers
            .OrderBy(a => orderIndex.TryGetValue(a.QuestionId, out var idx) ? idx : int.MaxValue)
            .ThenBy(a => a.Id)
            .Select(a => new StudentAttemptAnswerDto(
                a.QuestionId,
                a.AttemptAnswerOptions.Select(o => o.SelectedOptionId).ToList(),
                canReveal ? a.IsCorrect : null))
            .ToList();

        return new StudentAttemptDetailDto(summary, order, answers);
    }

    public Task<IReadOnlyList<StudentAttemptSummaryDto>> GetInProgressAsync(
        long studentId, CancellationToken cancellationToken) =>
        repository.GetInProgressAsync(studentId, cancellationToken);

    public async Task<StudentDashboardDto> GetDashboardAsync(
        long studentId, CancellationToken cancellationToken)
    {
        var (completedCount, average) = await repository.GetDashboardSummaryAsync(studentId, cancellationToken);
        var recent = await GetAttemptsAsync(studentId, null, null, 1, 5, cancellationToken);
        var saved = await bookmarks.GetAsync(studentId, null, 1, 5, cancellationToken);
        return new StudentDashboardDto(completedCount, average, recent.Items, saved.Items);
    }

    public Task<IReadOnlyList<StudentSubjectStatsDto>> GetStatsAsync(
        long studentId, CancellationToken cancellationToken) =>
        repository.GetSubjectStatsAsync(studentId, cancellationToken);

    public Task<IReadOnlyList<StudentSubjectStatsDto>> GetStatsAsync(
        long studentId, DateTime? from, DateTime? to, CancellationToken cancellationToken)
    {
        if ((from.HasValue && to.HasValue && from > to) || to?.Date == DateTime.MaxValue.Date)
            throw new AppException(400, "Khoảng thời gian không hợp lệ.");
        return repository.GetSubjectStatsAsync(studentId, from, to, cancellationToken);
    }

    private static long[] ReadOrder(string? snapshot)
    {
        if (string.IsNullOrWhiteSpace(snapshot))
            return [];
        try
        {
            using var document = JsonDocument.Parse(snapshot);
            var root = document.RootElement;
            var order = root.ValueKind == JsonValueKind.Array
                ? root : root.GetProperty("Order");
            return order.Deserialize<long[]>() ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
