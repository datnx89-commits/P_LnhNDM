using ExamFlow.Domain.Entities;

namespace ExamFlow.Application.Interfaces.IRepositories;

public interface IExamAuthoringRepository
{
    Task<List<Folder>> GetFoldersByOwnerAsync(long ownerId, CancellationToken cancellationToken = default);

    Task<bool> FolderBelongsToOwnerAsync(long folderId, long ownerId, CancellationToken cancellationToken = default);

    Task<Exam?> GetByIdWithQuestionsAsync(long examId, bool asNoTracking, CancellationToken cancellationToken = default);

    Task<Exam> CreateExamWithQuestionsAsync(Exam exam, CancellationToken cancellationToken = default);

    Task<Exam> UpdateExamWithQuestionsAsync(Exam exam, List<ExamQuestion> newQuestions, CancellationToken cancellationToken = default);

    Task<bool> ShareSlugExistsAsync(string slug, CancellationToken cancellationToken = default);

    Task UpdateShareSettingsAsync(Exam exam, CancellationToken cancellationToken = default);

    Task<VPublicLibraryExam?> GetPublicLibraryExamBySlugAsync(string slug, CancellationToken cancellationToken = default);

    Task<ExamCollection?> GetPublicCollectionBySlugAsync(string slug, CancellationToken cancellationToken = default);
}
