using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Student;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;

namespace ExamFlow.Infrastructure.Implement.Services;

public sealed class StudentLibraryService(IStudentLibraryRepository repository) : IStudentLibraryService
{
    public async Task<PagedResultDto<StudentExamSummaryDto>> GetExamsAsync(
        long studentId, StudentLibraryQueryDto query, CancellationToken cancellationToken)
    {
        ValidatePage(query);
        ValidateExamSort(query.Sort);
        var (items, total) = await repository.GetPublicExamsAsync(studentId, query, cancellationToken);
        var page = Page(items.ToList(), query, total);
        page.Meta = await repository.GetPublicExamFacetsAsync(cancellationToken);
        return page;
    }

    public async Task<PagedResultDto<StudentCollectionSummaryDto>> GetCollectionsAsync(
        StudentLibraryQueryDto query, CancellationToken cancellationToken)
    {
        ValidatePage(query);
        ValidateCollectionSort(query.Sort);
        var (items, total) = await repository.GetPublicCollectionsAsync(query, cancellationToken);
        return Page(items.ToList(), query, total);
    }

    public async Task<StudentCollectionDetailDto> GetCollectionAsync(
        long studentId, long id, CancellationToken cancellationToken)
    {
        var collection = await repository.GetPublicCollectionSummaryAsync(id, cancellationToken)
            ?? throw new AppException(404, "Bộ đề không còn khả dụng.");

        var ids = await repository.GetCollectionExamIdsAsync(id, cancellationToken);
        var exams = await repository.GetPublicExamsByIdsAsync(studentId, ids, cancellationToken);
        var byId = exams.ToDictionary(e => e.Id);
        return new StudentCollectionDetailDto(
            collection,
            ids.Where(byId.ContainsKey).Select(examId => byId[examId]).ToList());
    }

    public async Task<StudentExamDetailDto> GetExamAsync(
        long studentId, long id, CancellationToken cancellationToken)
    {
        var exam = await repository.GetPublicExamByIdAsync(studentId, id, cancellationToken)
            ?? throw new AppException(404, "Đề không còn khả dụng.");
        var questions = await repository.GetPublicExamQuestionsAsync(id, cancellationToken);
        return new StudentExamDetailDto(exam, questions);
    }

    private static void ValidatePage(StudentLibraryQueryDto query)
    {
        if (query.Page < 1 || query.PageSize is < 1 or > 100)
            throw new AppException(400, "Page phải từ 1 và pageSize phải từ 1 đến 100.");
    }

    private static void ValidateExamSort(string? sort)
    {
        if (sort is not (null or "newest" or "title" or "popular"))
            throw new AppException(400, "Sort không được hỗ trợ.");
    }

    private static void ValidateCollectionSort(string? sort)
    {
        if (sort is not (null or "newest" or "title"))
            throw new AppException(400, "Sort không được hỗ trợ.");
    }

    private static PagedResultDto<T> Page<T>(List<T> items, StudentLibraryQueryDto query, int total) => new()
    {
        Items = items,
        Pagination = new PaginationDto
        {
            Page = query.Page,
            PageSize = query.PageSize,
            TotalItems = total,
            TotalPages = (int)Math.Ceiling((double)total / query.PageSize)
        }
    };
}
