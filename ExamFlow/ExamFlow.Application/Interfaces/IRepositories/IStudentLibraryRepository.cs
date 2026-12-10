using ExamFlow.Application.DTOs.Student;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IStudentLibraryRepository
{
    Task<(List<Exam> Items, int TotalCount)> SearchPublicExamsAsync(
        StudentLibraryExamFilterRequestDto filter,
        CancellationToken cancellationToken = default);

    Task<Exam?> GetPublicExamDetailAsync(long examId, CancellationToken cancellationToken = default);
    Task<int> CountStudentAttemptsAsync(long studentId, long examId, CancellationToken cancellationToken = default);

    Task<(List<ExamCollection> Items, int TotalCount)> SearchPublicCollectionsAsync(
        StudentCollectionFilterRequestDto filter,
        CancellationToken cancellationToken = default);

    Task<ExamCollection?> GetPublicCollectionDetailAsync(long collectionId, CancellationToken cancellationToken = default);
    Task<bool> IsExamPublicAsync(long examId, CancellationToken cancellationToken = default);
}
