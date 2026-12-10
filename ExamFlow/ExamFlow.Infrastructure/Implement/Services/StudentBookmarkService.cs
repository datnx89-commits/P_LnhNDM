using ExamFlow.Application.DTOs.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class StudentBookmarkService : IStudentBookmarkService
{
    private readonly IStudentBookmarkRepository _bookmarkRepository;
    private readonly IStudentLibraryRepository _libraryRepository;

    public StudentBookmarkService(
        IStudentBookmarkRepository bookmarkRepository,
        IStudentLibraryRepository libraryRepository)
    {
        _bookmarkRepository = bookmarkRepository;
        _libraryRepository = libraryRepository;
    }

    public async Task<PagedResponseDto<StudentLibraryExamSummaryResponseDto>> GetBookmarksAsync(
        long studentId,
        long? subjectId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _bookmarkRepository.GetBookmarkedExamsAsync(
            studentId,
            subjectId,
            page,
            pageSize,
            cancellationToken);

        return new PagedResponseDto<StudentLibraryExamSummaryResponseDto>
        {
            Items = items.Select(e => StudentExamMapper.ToSummaryDto(e, isBookmarked: true)).ToList(),
            Pagination = StudentExamMapper.BuildPagination(page, pageSize, totalCount)
        };
    }

    public async Task<bool> PutBookmarkAsync(long studentId, long examId, CancellationToken cancellationToken = default)
    {
        if (!await _libraryRepository.IsExamPublicAsync(examId, cancellationToken))
        {
            return false;
        }

        if (await _bookmarkRepository.ExistsAsync(studentId, examId, cancellationToken))
        {
            return true;
        }

        await _bookmarkRepository.AddAsync(new ExamBookmark
        {
            StudentId = studentId,
            ExamId = examId,
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        return true;
    }

    public Task<bool> DeleteBookmarkAsync(long studentId, long examId, CancellationToken cancellationToken = default)
    {
        return _bookmarkRepository.RemoveAsync(studentId, examId, cancellationToken);
    }
}
