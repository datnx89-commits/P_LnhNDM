using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.DTOs.Share;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class ShareService : IShareService
{
    private readonly IExamAuthoringRepository _examAuthoringRepository;
    private readonly IExamPdfGeneratorService _pdfGeneratorService;

    public ShareService(IExamAuthoringRepository examAuthoringRepository, IExamPdfGeneratorService pdfGeneratorService)
    {
        _examAuthoringRepository = examAuthoringRepository;
        _pdfGeneratorService = pdfGeneratorService;
    }

    public async Task<ShareResolveResponseDto> ResolveSlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        string normalized = slug?.Trim() ?? string.Empty;
        if (normalized.Length == 0) throw new AppException(404, "Không tìm thấy nội dung chia sẻ.");

        VPublicLibraryExam? exam = await _examAuthoringRepository.GetPublicLibraryExamBySlugAsync(normalized, cancellationToken);
        if (exam is not null)
        {
            return new ShareResolveResponseDto
            {
                ResourceType = "EXAM",
                ShareSlug = normalized,
                ResourceId = exam.ExamId,
                Title = exam.Title,
                SubjectName = exam.SubjectName,
                GradeLevelName = exam.GradeLevelName,
                LecturerName = exam.LecturerName,
                AnswerVisibility = exam.AnswerVisibility,
                HasAnswerKey = exam.AnswerVisibility == "WITH_ANSWERS" && exam.HasAnswerKey,
                QuestionCount = exam.QuestionCount
            };
        }

        ExamCollection? collection = await _examAuthoringRepository.GetPublicCollectionBySlugAsync(normalized, cancellationToken);
        if (collection is not null)
        {
            List<SharedCollectionExamItemDto> publicExams = collection.ExamCollectionItems
                .Where(i => i.Exam.Visibility == "PUBLIC" && !i.Exam.IsModeratedHidden && i.Exam.DeletedAt == null)
                .OrderBy(i => i.ItemOrder)
                .Select(i => new SharedCollectionExamItemDto
                {
                    ExamId = i.Exam.Id,
                    Title = i.Exam.Title,
                    QuestionCount = i.Exam.QuestionCount,
                    AnswerVisibility = i.Exam.AnswerVisibility,
                    HasAnswerKey = i.Exam.AnswerVisibility == "WITH_ANSWERS" && i.Exam.HasAnswerKey,
                    ItemOrder = i.ItemOrder
                })
                .ToList();

            return new ShareResolveResponseDto
            {
                ResourceType = "COLLECTION",
                ShareSlug = normalized,
                ResourceId = collection.Id,
                Title = collection.Title,
                Description = collection.Description,
                SubjectName = collection.Subject?.Name,
                GradeLevelName = collection.GradeLevel?.Name,
                LecturerName = collection.Owner.FullName,
                QuestionCount = publicExams.Sum(e => e.QuestionCount),
                Exams = publicExams
            };
        }

        throw new AppException(404, "Liên kết chia sẻ không tồn tại hoặc tài liệu đã chuyển sang chế độ riêng tư.");
    }

    public async Task<ExportedFileResultDto> ExportPublicExamPdfAsync(string slug, CancellationToken cancellationToken = default)
    {
        string normalized = slug?.Trim() ?? string.Empty;
        Exam exam = await _examAuthoringRepository.GetPublicExamWithQuestionsBySlugAsync(normalized, cancellationToken)
            ?? throw new AppException(404, "Đề chia sẻ không tồn tại hoặc đã chuyển sang chế độ riêng tư.");

        // BR-13: Tải PDF sạch công khai luôn ẩn hoàn toàn đáp án đúng.
        return _pdfGeneratorService.GenerateCleanPublicExamPdf(exam);
    }

    public async Task<ExportedFileResultDto> ExportShareQrPngAsync(string slug, string publicShareBaseUrl, CancellationToken cancellationToken = default)
    {
        ShareResolveResponseDto resolved = await ResolveSlugAsync(slug, cancellationToken);
        string fullUrl = $"{publicShareBaseUrl.TrimEnd('/')}/share/{resolved.ShareSlug}";
        byte[] qrBytes = _pdfGeneratorService.GenerateQrPngBytes(fullUrl);
        return new ExportedFileResultDto
        {
            Content = qrBytes,
            ContentType = "image/png",
            FileName = $"qr_{resolved.ShareSlug}.png"
        };
    }
}
