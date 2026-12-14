using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public sealed class StudentBookmarksService(IStudentBookmarksRepository repository) : IStudentBookmarksService
{
    public async Task<PagedResultDto<StudentExamSummaryDto>> GetAsync(
        long studentId, long? subjectId, int page, int pageSize, CancellationToken cancellationToken)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            throw new AppException(400, "Page phải từ 1 và pageSize phải từ 1 đến 100.");

        var (items, total) = await repository.GetBookmarksAsync(
            studentId, subjectId, page, pageSize, cancellationToken);

        return new PagedResultDto<StudentExamSummaryDto>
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

    public async Task SaveAsync(long studentId, long examId, CancellationToken cancellationToken)
    {
        if (!await repository.IsPublicExamAvailableAsync(examId, cancellationToken))
            throw new AppException(404, "Đề không còn khả dụng.");

        if (await repository.ExistsAsync(studentId, examId, cancellationToken))
            return;

        await repository.TryAddIgnoreDuplicateAsync(new ExamBookmark
        {
            StudentId = studentId,
            ExamId = examId,
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);
    }

    public Task DeleteAsync(long studentId, long examId, CancellationToken cancellationToken) =>
        repository.DeleteAsync(studentId, examId, cancellationToken);
}
