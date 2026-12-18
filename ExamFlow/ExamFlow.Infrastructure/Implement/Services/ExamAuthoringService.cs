using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public partial class ExamAuthoringService : IExamAuthoringService
{
    private const long MaxImportFileSizeBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> ValidPaperSizes = new(StringComparer.OrdinalIgnoreCase) { "A4", "A5", "B5", "LETTER" };
    private static readonly HashSet<string> ValidMaterialTypes = new(StringComparer.OrdinalIgnoreCase) { "MULTIPLE_CHOICE_EXAM", "WORKSHEET", "PRACTICE_TEST" };
    private static readonly HashSet<string> ValidQuestionTypes = new(StringComparer.OrdinalIgnoreCase) { "SINGLE_CHOICE", "MULTIPLE_CHOICE", "TEXT_ONLY" };

    private readonly IExamAuthoringRepository _examRepository;
    private readonly IHeaderTemplateRepository _headerTemplateRepository;
    private readonly IPrintLayoutPresetRepository _printPresetRepository;
    private readonly IExamTextParserService _parserService;
    private readonly IExamPdfGeneratorService _pdfGeneratorService;

    public ExamAuthoringService(
        IExamAuthoringRepository examRepository,
        IHeaderTemplateRepository headerTemplateRepository,
        IPrintLayoutPresetRepository printPresetRepository,
        IExamTextParserService parserService,
        IExamPdfGeneratorService pdfGeneratorService)
    {
        _examRepository = examRepository;
        _headerTemplateRepository = headerTemplateRepository;
        _printPresetRepository = printPresetRepository;
        _parserService = parserService;
        _pdfGeneratorService = pdfGeneratorService;
    }

    public async Task<List<AuthoringFolderOptionDto>> GetAuthoringFoldersAsync(long lecturerId, CancellationToken cancellationToken = default)
    {
        List<Folder> folders = await _examRepository.GetFoldersByOwnerAsync(lecturerId, cancellationToken);
        return folders.Select(f => new AuthoringFolderOptionDto { Id = f.Id, Name = f.Name, Level = f.Level, ParentId = f.ParentId }).ToList();
    }

    public async Task<ExamAuthoringResponseDto> GetExamForAuthoringAsync(long lecturerId, long examId, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: true, cancellationToken);
        return MapToResponse(exam);
    }

    public ParsePreviewResponseDto ParsePreview(ParsePreviewRequestDto request) => _parserService.ParseRawText(request.RawSourceText);

    public NormalizeTextResponseDto NormalizeText(ParsePreviewRequestDto request) => _parserService.NormalizeRawText(request.RawSourceText);

    public SyntaxRulesResponseDto GetSyntaxRules()
    {
        return new SyntaxRulesResponseDto
        {
            SampleText = _parserService.BuildSampleText(3, includeExplanation: true),
            Rules = new List<SyntaxRuleItemDto>
            {
                new() { Rule = "Tách câu hỏi", Example = "1 dòng trống hoặc Câu N:", Description = "Mỗi câu hỏi cách nhau 1 dòng trống, bắt đầu bằng Câu 1: hoặc Câu 1." },
                new() { Rule = "Đáp án đúng", Example = "*B. Hà Nội", Description = "Đặt dấu * ngay trước nhãn phương án (A–H) để đánh dấu đáp án đúng." },
                new() { Rule = "Nhiều đáp án", Example = "*A. 2 / *B. 3", Description = "Đánh dấu từ 2 phương án * trở lên sẽ tự nhận diện MULTIPLE_CHOICE." },
                new() { Rule = "Câu tự luận", Example = "Không có dòng A./B.", Description = "Câu không có phương án lựa chọn tự động chuyển sang TEXT_ONLY." },
                new() { Rule = "Lời giải chi tiết", Example = "Giải thích: ...", Description = "Thêm dòng Giải thích: cuối câu để hiển thị sau khi nộp bài hoặc in bảng đáp án." }
            }
        };
    }

    public ExportedFileResultDto GenerateSampleTemplate(string format, int questionCount, bool includeExplanation)
    {
        string normalizedFormat = (format ?? "txt").Trim().ToLowerInvariant();
        string sampleText = _parserService.BuildSampleText(questionCount, includeExplanation);

        if (normalizedFormat == "docx")
        {
            return new ExportedFileResultDto
            {
                Content = _parserService.BuildDocxBytesFromText("ExamFlow Sample", sampleText),
                ContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                FileName = $"examflow_sample_{Math.Clamp(questionCount, 1, 20)}cau.docx"
            };
        }

        if (normalizedFormat == "txt")
        {
            return new ExportedFileResultDto
            {
                Content = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sampleText)).ToArray(),
                ContentType = "text/plain; charset=utf-8",
                FileName = $"examflow_sample_{Math.Clamp(questionCount, 1, 20)}cau.txt"
            };
        }

        throw new AppException(400, "Chỉ hỗ trợ định dạng mẫu txt hoặc docx.");
    }

    public Task<ExamAuthoringResponseDto> CreateExamAsync(long lecturerId, CreateExamRequestDto request, CancellationToken cancellationToken = default)
        => CreateExamInternalAsync(lecturerId, request, "TEXT", cancellationToken);

    public async Task<ExamAuthoringResponseDto> ImportExamAsync(
        long lecturerId,
        Stream fileStream,
        string fileName,
        long fileSizeBytes,
        long folderId,
        string? title,
        string? materialType,
        string? defaultPaperSize,
        long? headerTemplateId,
        long? printLayoutPresetId,
        CancellationToken cancellationToken = default)
    {
        string sourceFileType = ValidateImportFile(fileName, fileSizeBytes);
        string rawText = await _parserService.ExtractTextFromFileAsync(fileStream, fileName, cancellationToken);
        string resolvedTitle = string.IsNullOrWhiteSpace(title) ? Path.GetFileNameWithoutExtension(fileName).Trim() : title.Trim();

        var createRequest = new CreateExamRequestDto
        {
            Title = resolvedTitle,
            FolderId = folderId,
            MaterialType = string.IsNullOrWhiteSpace(materialType) ? "MULTIPLE_CHOICE_EXAM" : materialType,
            RawSourceText = rawText,
            DefaultPaperSize = string.IsNullOrWhiteSpace(defaultPaperSize) ? "A4" : defaultPaperSize,
            HeaderTemplateId = headerTemplateId,
            PrintLayoutPresetId = printLayoutPresetId
        };

        return await CreateExamInternalAsync(lecturerId, createRequest, sourceFileType, cancellationToken);
    }

    public async Task<ExamAuthoringResponseDto> AppendImportQuestionsAsync(
        long lecturerId,
        long examId,
        Stream fileStream,
        string fileName,
        long fileSizeBytes,
        CancellationToken cancellationToken = default)
    {
        ValidateImportFile(fileName, fileSizeBytes);
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        string appendedRaw = await _parserService.ExtractTextFromFileAsync(fileStream, fileName, cancellationToken);
        ParsePreviewResponseDto parsedAppended = _parserService.ParseRawText(appendedRaw);

        if (!parsedAppended.IsValid) throw new AppException(422, string.Join(" ", parsedAppended.Warnings));

        string combinedRaw = string.IsNullOrWhiteSpace(exam.RawSourceText)
            ? appendedRaw.Trim()
            : $"{exam.RawSourceText.TrimEnd()}\n\n{appendedRaw.Trim()}";

        List<ParsedQuestionDto> combinedQuestions = exam.ExamQuestions
            .OrderBy(q => q.QuestionOrder)
            .Select(MapEntityToParsed)
            .Concat(parsedAppended.Questions)
            .ToList();

        DateTime now = DateTime.UtcNow;
        exam.RawSourceText = combinedRaw;
        exam.QuestionCount = combinedQuestions.Count;
        exam.HasAnswerKey = combinedQuestions.Any(q => q.Options.Any(o => o.IsCorrect));
        exam.UpdatedAt = now;

        Exam updated = await _examRepository.UpdateExamWithQuestionsAsync(exam, BuildQuestionEntities(combinedQuestions, now), cancellationToken);
        return MapToResponse(updated);
    }

    public async Task<ExamAuthoringResponseDto> UpdateExamAsync(long lecturerId, long examId, UpdateExamRequestDto request, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        string title = ValidateTitle(request.Title);
        string materialType = NormalizeMaterialType(request.MaterialType);
        string paperSize = NormalizePaperSize(request.DefaultPaperSize);

        await ValidateFolderAndTemplatesAsync(lecturerId, request.FolderId, request.HeaderTemplateId, request.PrintLayoutPresetId, cancellationToken);
        List<ParsedQuestionDto> parsedQuestions = ResolveAndValidateQuestions(request.RawSourceText, request.Questions);
        DateTime now = DateTime.UtcNow;

        exam.Title = title;
        exam.FolderId = request.FolderId;
        exam.MaterialType = materialType;
        exam.RawSourceText = request.RawSourceText;
        exam.DefaultPaperSize = paperSize;
        exam.HeaderTemplateId = request.HeaderTemplateId;
        exam.PrintLayoutPresetId = request.PrintLayoutPresetId;
        bool hadAnswerKey = exam.HasAnswerKey;
        bool hasAnswerKeyNow = parsedQuestions.Any(q => q.Options.Any(o => o.IsCorrect));
        exam.QuestionCount = parsedQuestions.Count;
        exam.HasAnswerKey = hasAnswerKeyNow;
        if (!hadAnswerKey && hasAnswerKeyNow)
        {
            exam.AnswerVisibility = "WITH_ANSWERS";
        }
        else if (!hasAnswerKeyNow)
        {
            exam.AnswerVisibility = "NONE";
        }
        exam.UpdatedAt = now;

        Exam updated = await _examRepository.UpdateExamWithQuestionsAsync(exam, BuildQuestionEntities(parsedQuestions, now), cancellationToken);
        return MapToResponse(updated);
    }

    public async Task<ExamAuthoringResponseDto> UpdatePrintConfigAsync(long lecturerId, long examId, UpdateExamPrintConfigRequestDto request, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        exam.DefaultPaperSize = NormalizePaperSize(request.DefaultPaperSize);
        await LoadOwnedHeaderTemplateAsync(lecturerId, request.HeaderTemplateId, cancellationToken);
        await LoadOwnedPrintPresetAsync(lecturerId, request.PrintLayoutPresetId, cancellationToken);

        exam.HeaderTemplateId = request.HeaderTemplateId;
        exam.PrintLayoutPresetId = request.PrintLayoutPresetId;
        exam.UpdatedAt = DateTime.UtcNow;

        await _examRepository.UpdateExamMetadataAsync(exam, cancellationToken);
        return MapToResponse(exam);
    }

    public async Task<ExamAuthoringResponseDto> SyncRawTextFromQuestionsAsync(long lecturerId, long examId, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        exam.RawSourceText = _parserService.SerializeQuestionsToRawText(exam.ExamQuestions);
        exam.UpdatedAt = DateTime.UtcNow;
        await _examRepository.UpdateExamMetadataAsync(exam, cancellationToken);
        return MapToResponse(exam);
    }

    public async Task<ExamAuthoringSummaryDto> GetAuthoringSummaryAsync(long lecturerId, long examId, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: true, cancellationToken);
        var distribution = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (ExamQuestion q in exam.ExamQuestions)
        {
            foreach (QuestionOption opt in q.QuestionOptions.Where(o => o.IsCorrect))
            {
                distribution[opt.OptionLabel] = distribution.GetValueOrDefault(opt.OptionLabel) + 1;
            }
        }

        return new ExamAuthoringSummaryDto
        {
            ExamId = exam.Id,
            Title = exam.Title,
            TotalQuestions = exam.ExamQuestions.Count,
            SingleChoiceCount = exam.ExamQuestions.Count(q => q.QuestionType == "SINGLE_CHOICE"),
            MultipleChoiceCount = exam.ExamQuestions.Count(q => q.QuestionType == "MULTIPLE_CHOICE"),
            TextOnlyCount = exam.ExamQuestions.Count(q => q.QuestionType == "TEXT_ONLY"),
            AnsweredCount = exam.ExamQuestions.Count(q => q.QuestionOptions.Any(o => o.IsCorrect)),
            ExplainedCount = exam.ExamQuestions.Count(q => !string.IsNullOrWhiteSpace(q.Explanation)),
            AnswerDistribution = distribution
        };
    }

    public async Task<ExamQualityCheckResponseDto> RunQualityCheckAsync(long lecturerId, long examId, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: true, cancellationToken);
        List<ExamQuestion> questions = exam.ExamQuestions.OrderBy(q => q.QuestionOrder).ToList();

        var issues = new List<string>();
        var suggestions = new List<string>();
        var seenStems = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (ExamQuestion q in questions)
        {
            string normStem = q.Content.Trim();
            if (seenStems.TryGetValue(normStem, out int firstOrder))
            {
                issues.Add($"Câu {q.QuestionOrder} có nội dung trùng lặp với Câu {firstOrder}.");
            }
            else
            {
                seenStems[normStem] = q.QuestionOrder;
            }

            if (q.QuestionType != "TEXT_ONLY")
            {
                if (q.QuestionOptions.Count < 2) issues.Add($"Câu {q.QuestionOrder} chỉ có {q.QuestionOptions.Count} phương án (BR-07).");
                if (!q.QuestionOptions.Any(o => o.IsCorrect)) suggestions.Add($"Câu {q.QuestionOrder} chưa gắn đáp án đúng.");

                List<string> dupOpts = q.QuestionOptions
                    .GroupBy(o => o.Content.Trim(), StringComparer.OrdinalIgnoreCase)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key)
                    .ToList();
                if (dupOpts.Count > 0) issues.Add($"Câu {q.QuestionOrder} có phương án bị trùng nội dung.");
            }

            if (string.IsNullOrWhiteSpace(q.Explanation))
            {
                suggestions.Add($"Câu {q.QuestionOrder} chưa có lời giải chi tiết.");
            }
        }

        int withAnswer = questions.Count(q => q.QuestionOptions.Any(o => o.IsCorrect));
        int withExplanation = questions.Count(q => !string.IsNullOrWhiteSpace(q.Explanation));

        return new ExamQualityCheckResponseDto
        {
            ExamId = exam.Id,
            TotalQuestions = questions.Count,
            QuestionsWithAnswer = withAnswer,
            QuestionsWithExplanation = withExplanation,
            IsReadyToPublish = questions.Count >= 1 && issues.Count == 0,
            Issues = issues,
            Suggestions = suggestions.Take(15).ToList()
        };
    }

    // ==================== QUESTION STUDIO (L-03B) ====================

    public async Task<List<QuestionItemDto>> GetExamQuestionsAsync(
        long lecturerId,
        long examId,
        string? q,
        string? type,
        bool? hasAnswer,
        bool? hasExplanation,
        CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: true, cancellationToken);
        IEnumerable<ExamQuestion> query = exam.ExamQuestions.OrderBy(x => x.QuestionOrder);

        if (!string.IsNullOrWhiteSpace(q))
        {
            string term = q.Trim();
            query = query.Where(x =>
                x.Content.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.QuestionOptions.Any(o => o.Content.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            string normalizedType = type.Trim().ToUpperInvariant();
            query = query.Where(x => x.QuestionType.Equals(normalizedType, StringComparison.OrdinalIgnoreCase));
        }

        if (hasAnswer.HasValue)
        {
            query = query.Where(x => x.QuestionOptions.Any(o => o.IsCorrect) == hasAnswer.Value);
        }

        if (hasExplanation.HasValue)
        {
            query = query.Where(x => !string.IsNullOrWhiteSpace(x.Explanation) == hasExplanation.Value);
        }

        return query.Select(MapQuestionItem).ToList();
    }

    public async Task<QuestionItemDto> AddQuestionAsync(long lecturerId, long examId, SaveQuestionRequestDto request, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        DateTime now = DateTime.UtcNow;
        int nextOrder = exam.ExamQuestions.Count == 0 ? 1 : exam.ExamQuestions.Max(q => q.QuestionOrder) + 1;
        ExamQuestion entity = BuildSingleQuestionEntity(request, nextOrder, now);

        exam.ExamQuestions.Add(entity);
        RefreshExamDerivedFields(exam, now);

        ExamQuestion saved = await _examRepository.AddQuestionAsync(exam, entity, cancellationToken);
        return MapQuestionItem(saved);
    }

    public async Task<QuestionItemDto> UpdateQuestionAsync(long lecturerId, long examId, long questionId, SaveQuestionRequestDto request, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        ExamQuestion existing = exam.ExamQuestions.FirstOrDefault(q => q.Id == questionId)
            ?? throw new AppException(404, "Không tìm thấy câu hỏi trong đề.");

        DateTime now = DateTime.UtcNow;
        ExamQuestion validated = BuildSingleQuestionEntity(request, existing.QuestionOrder, now);

        existing.QuestionType = validated.QuestionType;
        existing.Content = validated.Content;
        existing.Explanation = validated.Explanation;
        existing.UpdatedAt = now;

        List<QuestionOption> newOptions = validated.QuestionOptions.ToList();
        ExamQuestion saved = await _examRepository.UpdateSingleQuestionAsync(exam, existing, newOptions, cancellationToken);

        RefreshExamDerivedFields(exam, now);
        await _examRepository.UpdateExamMetadataAsync(exam, cancellationToken);
        return MapQuestionItem(saved);
    }

    public async Task DeleteQuestionAsync(long lecturerId, long examId, long questionId, CancellationToken cancellationToken = default)
    {
        await BulkDeleteQuestionsAsync(lecturerId, examId, new BulkDeleteQuestionsRequestDto { QuestionIds = new List<long> { questionId } }, cancellationToken);
    }

    public async Task<QuestionItemDto> DuplicateQuestionAsync(long lecturerId, long examId, long questionId, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        ExamQuestion source = exam.ExamQuestions.FirstOrDefault(q => q.Id == questionId)
            ?? throw new AppException(404, "Không tìm thấy câu hỏi cần nhân bản.");

        DateTime now = DateTime.UtcNow;
        var clone = new ExamQuestion
        {
            QuestionOrder = exam.ExamQuestions.Max(q => q.QuestionOrder) + 1,
            QuestionType = source.QuestionType,
            Content = $"{source.Content} (Bản sao)",
            Explanation = source.Explanation,
            CreatedAt = now,
            UpdatedAt = now,
            QuestionOptions = source.QuestionOptions.OrderBy(o => o.OptionOrder).Select(o => new QuestionOption
            {
                OptionOrder = o.OptionOrder,
                OptionLabel = o.OptionLabel,
                Content = o.Content,
                IsCorrect = o.IsCorrect
            }).ToList()
        };

        exam.ExamQuestions.Add(clone);
        RefreshExamDerivedFields(exam, now);
        ExamQuestion saved = await _examRepository.AddQuestionAsync(exam, clone, cancellationToken);
        return MapQuestionItem(saved);
    }

    public async Task<List<QuestionItemDto>> ReorderQuestionsAsync(long lecturerId, long examId, ReorderQuestionsRequestDto request, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        if (request.OrderedQuestionIds.Count != exam.ExamQuestions.Count
            || request.OrderedQuestionIds.Distinct().Count() != exam.ExamQuestions.Count
            || !exam.ExamQuestions.All(q => request.OrderedQuestionIds.Contains(q.Id)))
        {
            throw new AppException(400, "Danh sách thứ tự câu hỏi không khớp với số câu hiện có của đề.");
        }

        DateTime now = DateTime.UtcNow;
        await _examRepository.ReorderQuestionsAsync(exam, request.OrderedQuestionIds, cancellationToken);
        RefreshExamDerivedFields(exam, now);
        await _examRepository.UpdateExamMetadataAsync(exam, cancellationToken);
        return exam.ExamQuestions.OrderBy(q => q.QuestionOrder).Select(MapQuestionItem).ToList();
    }

    public async Task<QuestionItemDto> UpdateQuestionAnswerKeyAsync(long lecturerId, long examId, long questionId, UpdateQuestionAnswerKeyRequestDto request, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        ExamQuestion existing = exam.ExamQuestions.FirstOrDefault(q => q.Id == questionId)
            ?? throw new AppException(404, "Không tìm thấy câu hỏi.");

        var selectedIds = request.CorrectOptionIds.ToHashSet();
        foreach (QuestionOption opt in existing.QuestionOptions)
        {
            opt.IsCorrect = selectedIds.Contains(opt.Id);
        }

        int correctCount = existing.QuestionOptions.Count(o => o.IsCorrect);
        if (existing.QuestionOptions.Count > 0)
        {
            existing.QuestionType = correctCount > 1 ? "MULTIPLE_CHOICE" : "SINGLE_CHOICE";
        }

        existing.Explanation = string.IsNullOrWhiteSpace(request.Explanation) ? null : request.Explanation.Trim();
        DateTime now = DateTime.UtcNow;
        existing.UpdatedAt = now;
        RefreshExamDerivedFields(exam, now);
        await _examRepository.UpdateExamMetadataAsync(exam, cancellationToken);
        return MapQuestionItem(existing);
    }

    public async Task<QuestionItemDto> UpdateQuestionTypeAsync(long lecturerId, long examId, long questionId, UpdateQuestionTypeRequestDto request, CancellationToken cancellationToken = default)
    {
        string targetType = (request.QuestionType ?? string.Empty).Trim().ToUpperInvariant();
        if (!ValidQuestionTypes.Contains(targetType)) throw new AppException(400, "Loại câu hỏi không hợp lệ.");

        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        ExamQuestion existing = exam.ExamQuestions.FirstOrDefault(q => q.Id == questionId)
            ?? throw new AppException(404, "Không tìm thấy câu hỏi.");

        DateTime now = DateTime.UtcNow;
        if (targetType == "TEXT_ONLY")
        {
            existing.QuestionType = "TEXT_ONLY";
            existing.UpdatedAt = now;
            await _examRepository.UpdateSingleQuestionAsync(exam, existing, new List<QuestionOption>(), cancellationToken);
        }
        else
        {
            if (existing.QuestionOptions.Count < 2)
                throw new AppException(422, "Câu trắc nghiệm cần tối thiểu 2 phương án trước khi chuyển loại (BR-07).");

            if (targetType == "SINGLE_CHOICE")
            {
                bool foundFirst = false;
                foreach (QuestionOption opt in existing.QuestionOptions.OrderBy(o => o.OptionOrder))
                {
                    if (opt.IsCorrect && !foundFirst) foundFirst = true;
                    else if (opt.IsCorrect) opt.IsCorrect = false;
                }
            }

            existing.QuestionType = targetType;
            existing.UpdatedAt = now;
        }

        RefreshExamDerivedFields(exam, now);
        await _examRepository.UpdateExamMetadataAsync(exam, cancellationToken);
        return MapQuestionItem(existing);
    }

    public async Task<List<QuestionItemDto>> RelabelAllOptionsAsync(long lecturerId, long examId, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        DateTime now = DateTime.UtcNow;

        foreach (ExamQuestion q in exam.ExamQuestions.OrderBy(x => x.QuestionOrder))
        {
            List<QuestionOption> ordered = q.QuestionOptions.OrderBy(o => o.OptionOrder).ToList();
            for (int i = 0; i < ordered.Count; i++)
            {
                ordered[i].OptionOrder = (byte)(i + 1);
                ordered[i].OptionLabel = ((char)('A' + i)).ToString();
            }

            q.UpdatedAt = now;
        }

        RefreshExamDerivedFields(exam, now);
        await _examRepository.UpdateExamMetadataAsync(exam, cancellationToken);
        return exam.ExamQuestions.OrderBy(q => q.QuestionOrder).Select(MapQuestionItem).ToList();
    }

    public async Task<int> BulkDeleteQuestionsAsync(long lecturerId, long examId, BulkDeleteQuestionsRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.QuestionIds.Count == 0) throw new AppException(400, "Vui lòng chọn ít nhất 1 câu hỏi để xóa.");
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);

        List<long> matchedIds = exam.ExamQuestions.Where(q => request.QuestionIds.Contains(q.Id)).Select(q => q.Id).ToList();
        if (matchedIds.Count == 0) throw new AppException(404, "Không tìm thấy câu hỏi cần xóa.");

        if (exam.ExamQuestions.Count - matchedIds.Count < 1)
            throw new AppException(422, "Đề kiểm tra phải giữ lại tối thiểu 1 câu hỏi (BR-07).");

        DateTime now = DateTime.UtcNow;
        List<ExamQuestion> remaining = exam.ExamQuestions.Where(q => !matchedIds.Contains(q.Id)).OrderBy(q => q.QuestionOrder).ToList();
        exam.QuestionCount = remaining.Count;
        exam.HasAnswerKey = remaining.Any(q => q.QuestionOptions.Any(o => o.IsCorrect));
        exam.RawSourceText = _parserService.SerializeQuestionsToRawText(remaining);
        exam.UpdatedAt = now;

        await _examRepository.DeleteQuestionsAndReindexAsync(exam, matchedIds, cancellationToken);
        return matchedIds.Count;
    }

    // ==================== PUBLISH & VARIANT CENTER (L-03C) ====================

    public async Task<List<VariantPreviewItemDto>> PreviewVariantsAsync(long lecturerId, long examId, VariantPreviewRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.VariantCount < 1 || request.VariantCount > 20) throw new AppException(400, "Số lượng mã đề phải từ 1 đến 20.");
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: true, cancellationToken);
        return _pdfGeneratorService.BuildVariantPreviews(exam, request);
    }

    public async Task<List<VariantBalanceReportDto>> GetVariantBalanceReportAsync(long lecturerId, long examId, VariantPreviewRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.VariantCount < 1 || request.VariantCount > 20) throw new AppException(400, "Số lượng mã đề phải từ 1 đến 20.");
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: true, cancellationToken);
        return _pdfGeneratorService.BuildVariantBalanceReports(exam, request);
    }

    public async Task<ExportedFileResultDto> ExportExamPdfAsync(long lecturerId, long examId, ExportExamPdfRequestDto request, string publicShareBaseUrl, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: true, cancellationToken);
        if (request.VariantCount < 1 || request.VariantCount > 20) throw new AppException(400, "Số lượng mã đề phải nằm trong khoảng từ 1 đến 20.");

        request.PaperSize = NormalizePaperSize(string.IsNullOrWhiteSpace(request.PaperSize) ? exam.DefaultPaperSize : request.PaperSize);
        HeaderTemplate? headerTemplate = await LoadOwnedHeaderTemplateAsync(lecturerId, request.HeaderTemplateId ?? exam.HeaderTemplateId, cancellationToken);
        PrintLayoutPreset? layoutPreset = await LoadOwnedPrintPresetAsync(lecturerId, request.PrintLayoutPresetId ?? exam.PrintLayoutPresetId, cancellationToken);

        string? shareUrl = null;
        if (request.QrEnabled)
        {
            string slug = exam.ShareSlug ?? await EnsureShareSlugAsync(examId, lecturerId, cancellationToken);
            shareUrl = $"{publicShareBaseUrl.TrimEnd('/')}/share/{slug}";
        }

        return _pdfGeneratorService.GenerateExamExport(exam, headerTemplate, layoutPreset, request, shareUrl);
    }

    public async Task<ExportedFileResultDto> ExportAnswerKeyPdfAsync(long lecturerId, long examId, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: true, cancellationToken);
        HeaderTemplate? header = await LoadOwnedHeaderTemplateAsync(lecturerId, exam.HeaderTemplateId, cancellationToken);
        return _pdfGeneratorService.GenerateAnswerKeyPdf(exam, header);
    }

    public async Task<ExportedFileResultDto> ExportMultiVariantKeyPdfAsync(long lecturerId, long examId, VariantPreviewRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.VariantCount < 1 || request.VariantCount > 20) throw new AppException(400, "Số lượng mã đề phải từ 1 đến 20.");
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: true, cancellationToken);
        return _pdfGeneratorService.GenerateMultiVariantKeyPdf(exam, request);
    }

    public async Task<ExportedFileResultDto> ExportExamTxtAsync(long lecturerId, long examId, bool includeAnswers, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: true, cancellationToken);
        string text = SerializeWithAnswerOption(exam.ExamQuestions, includeAnswers);
        return new ExportedFileResultDto
        {
            Content = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(text)).ToArray(),
            ContentType = "text/plain; charset=utf-8",
            FileName = $"exam_{examId}.txt"
        };
    }

    public async Task<ExportedFileResultDto> ExportExamDocxAsync(long lecturerId, long examId, bool includeAnswers, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: true, cancellationToken);
        string text = SerializeWithAnswerOption(exam.ExamQuestions, includeAnswers);
        return new ExportedFileResultDto
        {
            Content = _parserService.BuildDocxBytesFromText(exam.Title, text),
            ContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            FileName = $"exam_{examId}.docx"
        };
    }

    public async Task<ExportedFileResultDto> ExportAnswerKeyCsvAsync(long lecturerId, long examId, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: true, cancellationToken);
        var sb = new StringBuilder();
        sb.AppendLine("QuestionOrder,QuestionType,CorrectLabels,Explanation");
        foreach (ExamQuestion q in exam.ExamQuestions.OrderBy(x => x.QuestionOrder))
        {
            string labels = string.Join(";", q.QuestionOptions.Where(o => o.IsCorrect).OrderBy(o => o.OptionOrder).Select(o => o.OptionLabel));
            string exp = (q.Explanation ?? string.Empty).Replace("\"", "\"\"");
            sb.AppendLine($"{q.QuestionOrder},{q.QuestionType},\"{labels}\",\"{exp}\"");
        }

        return new ExportedFileResultDto
        {
            Content = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray(),
            ContentType = "text/csv; charset=utf-8",
            FileName = $"answer_key_exam_{examId}.csv"
        };
    }

    public async Task<ExportedFileResultDto> ExportBundleZipAsync(long lecturerId, long examId, ExportExamPdfRequestDto request, string publicShareBaseUrl, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: true, cancellationToken);
        request.PaperSize = NormalizePaperSize(string.IsNullOrWhiteSpace(request.PaperSize) ? exam.DefaultPaperSize : request.PaperSize);
        if (request.VariantCount < 1 || request.VariantCount > 20) request.VariantCount = 1;

        HeaderTemplate? header = await LoadOwnedHeaderTemplateAsync(lecturerId, request.HeaderTemplateId ?? exam.HeaderTemplateId, cancellationToken);
        PrintLayoutPreset? preset = await LoadOwnedPrintPresetAsync(lecturerId, request.PrintLayoutPresetId ?? exam.PrintLayoutPresetId, cancellationToken);

        string slug = exam.ShareSlug ?? await EnsureShareSlugAsync(examId, lecturerId, cancellationToken);
        string shareUrl = $"{publicShareBaseUrl.TrimEnd('/')}/share/{slug}";
        return _pdfGeneratorService.GenerateBundleZip(exam, header, preset, request, shareUrl);
    }

    // ==================== SHARE LINKS & QR MANAGER (L-08) ====================

    public async Task<List<ShareLinkItemDto>> GetShareLinksAsync(
        long lecturerId,
        string? q,
        string? type,
        string? visibility,
        bool? qrOnPrint,
        CancellationToken cancellationToken = default)
    {
        List<Exam> exams = await _examRepository.GetExamsByOwnerAsync(lecturerId, cancellationToken);
        List<ExamCollection> collections = await _examRepository.GetCollectionsByOwnerAsync(lecturerId, cancellationToken);

        var items = new List<ShareLinkItemDto>();

        items.AddRange(exams.Select(e => new ShareLinkItemDto
        {
            ResourceType = "EXAM",
            ResourceId = e.Id,
            Title = e.Title,
            Visibility = e.Visibility,
            AnswerVisibility = e.AnswerVisibility,
            ShareSlug = e.ShareSlug,
            SharePath = string.IsNullOrWhiteSpace(e.ShareSlug) ? null : $"/share/{e.ShareSlug}",
            QrEnabledOnPrint = e.QrEnabledOnPrint,
            QuestionCount = e.QuestionCount,
            UpdatedAt = e.UpdatedAt
        }));

        items.AddRange(collections.Select(c => new ShareLinkItemDto
        {
            ResourceType = "COLLECTION",
            ResourceId = c.Id,
            Title = c.Title,
            Visibility = c.Visibility,
            AnswerVisibility = "NONE",
            ShareSlug = c.ShareSlug,
            SharePath = string.IsNullOrWhiteSpace(c.ShareSlug) ? null : $"/share/{c.ShareSlug}",
            QrEnabledOnPrint = false,
            QuestionCount = c.ExamCollectionItems.Count,
            UpdatedAt = c.UpdatedAt
        }));

        IEnumerable<ShareLinkItemDto> filtered = items;
        if (!string.IsNullOrWhiteSpace(q))
        {
            string term = q.Trim();
            filtered = filtered.Where(x =>
                x.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                || (x.ShareSlug?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        if (!string.IsNullOrWhiteSpace(type))
        {
            filtered = filtered.Where(x => x.ResourceType.Equals(type.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(visibility))
        {
            filtered = filtered.Where(x => x.Visibility.Equals(visibility.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (qrOnPrint.HasValue)
        {
            filtered = filtered.Where(x => x.QrEnabledOnPrint == qrOnPrint.Value);
        }

        return filtered.OrderByDescending(x => x.ShareSlug != null).ThenByDescending(x => x.UpdatedAt).ToList();
    }

    public async Task<ShareExamResponseDto> ConfigureShareAsync(long lecturerId, long examId, ShareExamRequestDto request, string publicShareBaseUrl, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        if (string.IsNullOrWhiteSpace(exam.ShareSlug)) exam.ShareSlug = await GenerateUniqueSlugAsync(exam.Title, cancellationToken);
        if (request.QrEnabledOnPrint.HasValue) exam.QrEnabledOnPrint = request.QrEnabledOnPrint.Value;
        exam.UpdatedAt = DateTime.UtcNow;

        await _examRepository.UpdateShareSettingsAsync(exam, cancellationToken);
        return BuildShareResponse(exam, publicShareBaseUrl);
    }

    public async Task<ShareExamResponseDto> RegenerateShareSlugAsync(long lecturerId, long examId, string publicShareBaseUrl, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        exam.ShareSlug = await GenerateUniqueSlugAsync(exam.Title, cancellationToken);
        exam.UpdatedAt = DateTime.UtcNow;
        await _examRepository.UpdateShareSettingsAsync(exam, cancellationToken);
        return BuildShareResponse(exam, publicShareBaseUrl);
    }

    public async Task RevokeShareAsync(long lecturerId, long examId, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        exam.ShareSlug = null;
        exam.QrEnabledOnPrint = false;
        exam.UpdatedAt = DateTime.UtcNow;
        await _examRepository.UpdateShareSettingsAsync(exam, cancellationToken);
    }

    public async Task<ShareExamResponseDto> ToggleQrOnPrintAsync(long lecturerId, long examId, bool qrEnabledOnPrint, string publicShareBaseUrl, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        if (qrEnabledOnPrint && string.IsNullOrWhiteSpace(exam.ShareSlug))
        {
            exam.ShareSlug = await GenerateUniqueSlugAsync(exam.Title, cancellationToken);
        }

        exam.QrEnabledOnPrint = qrEnabledOnPrint;
        exam.UpdatedAt = DateTime.UtcNow;
        await _examRepository.UpdateShareSettingsAsync(exam, cancellationToken);
        return BuildShareResponse(exam, publicShareBaseUrl);
    }

    public async Task<ExportedFileResultDto> ExportShareQrPngAsync(long lecturerId, long examId, string publicShareBaseUrl, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        string slug = exam.ShareSlug ?? await EnsureShareSlugAsync(examId, lecturerId, cancellationToken);
        string fullUrl = $"{publicShareBaseUrl.TrimEnd('/')}/share/{slug}";
        return new ExportedFileResultDto
        {
            Content = _pdfGeneratorService.GenerateQrPngBytes(fullUrl),
            ContentType = "image/png",
            FileName = $"qr_{slug}.png"
        };
    }

    public async Task<ExportedFileResultDto> ExportShareQrPosterPdfAsync(long lecturerId, long examId, string publicShareBaseUrl, CancellationToken cancellationToken = default)
    {
        Exam exam = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        string slug = exam.ShareSlug ?? await EnsureShareSlugAsync(examId, lecturerId, cancellationToken);
        string fullUrl = $"{publicShareBaseUrl.TrimEnd('/')}/share/{slug}";
        byte[] qrBytes = _pdfGeneratorService.GenerateQrPngBytes(fullUrl);
        return _pdfGeneratorService.GenerateQrPosterPdf(exam.Title, fullUrl, qrBytes);
    }

    // ==================== PRIVATE HELPERS ====================

    private async Task<ExamAuthoringResponseDto> CreateExamInternalAsync(long lecturerId, CreateExamRequestDto request, string sourceFileType, CancellationToken cancellationToken)
    {
        string title = ValidateTitle(request.Title);
        string materialType = NormalizeMaterialType(request.MaterialType);
        string paperSize = NormalizePaperSize(request.DefaultPaperSize);

        await ValidateFolderAndTemplatesAsync(lecturerId, request.FolderId, request.HeaderTemplateId, request.PrintLayoutPresetId, cancellationToken);
        List<ParsedQuestionDto> parsedQuestions = ResolveAndValidateQuestions(request.RawSourceText, request.Questions);
        DateTime now = DateTime.UtcNow;

        var exam = new Exam
        {
            OwnerId = lecturerId,
            FolderId = request.FolderId,
            HeaderTemplateId = request.HeaderTemplateId,
            PrintLayoutPresetId = request.PrintLayoutPresetId,
            Title = title,
            MaterialType = materialType,
            RawSourceText = request.RawSourceText,
            SourceFileType = sourceFileType,
            DefaultPaperSize = paperSize,
            Visibility = "PRIVATE",
            AnswerVisibility = "NONE",
            HasAnswerKey = parsedQuestions.Any(q => q.Options.Any(o => o.IsCorrect)),
            QuestionCount = parsedQuestions.Count,
            QrEnabledOnPrint = false,
            IsModeratedHidden = false,
            PdfDownloadCount = 0,
            OnlineAttemptCount = 0,
            CreatedAt = now,
            UpdatedAt = now,
            ExamQuestions = BuildQuestionEntities(parsedQuestions, now)
        };

        return MapToResponse(await _examRepository.CreateExamWithQuestionsAsync(exam, cancellationToken));
    }

    private async Task<Exam> LoadOwnedExamAsync(long lecturerId, long examId, bool asNoTracking, CancellationToken cancellationToken)
    {
        Exam exam = await _examRepository.GetByIdWithQuestionsAsync(examId, asNoTracking, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy bài kiểm tra.");
        if (exam.OwnerId != lecturerId) throw new AppException(403, "Bạn không có quyền truy cập bài kiểm tra này.");
        return exam;
    }

    private async Task ValidateFolderAndTemplatesAsync(long lecturerId, long folderId, long? headerTemplateId, long? printLayoutPresetId, CancellationToken cancellationToken)
    {
        if (folderId <= 0 || !await _examRepository.FolderBelongsToOwnerAsync(folderId, lecturerId, cancellationToken))
            throw new AppException(422, "Thư mục lưu trữ không tồn tại hoặc không thuộc quyền sở hữu của bạn (BR-06).");
        await LoadOwnedHeaderTemplateAsync(lecturerId, headerTemplateId, cancellationToken);
        await LoadOwnedPrintPresetAsync(lecturerId, printLayoutPresetId, cancellationToken);
    }

    private async Task<HeaderTemplate?> LoadOwnedHeaderTemplateAsync(long lecturerId, long? headerTemplateId, CancellationToken cancellationToken)
    {
        if (!headerTemplateId.HasValue) return null;
        HeaderTemplate? template = await _headerTemplateRepository.GetByIdAsync(headerTemplateId.Value, asNoTracking: true, cancellationToken);
        if (template is null || template.OwnerId != lecturerId) throw new AppException(403, "Mẫu đầu đề không tồn tại hoặc không thuộc quyền sở hữu của bạn.");
        return template;
    }

    private async Task<PrintLayoutPreset?> LoadOwnedPrintPresetAsync(long lecturerId, long? printPresetId, CancellationToken cancellationToken)
    {
        if (!printPresetId.HasValue) return null;
        PrintLayoutPreset? preset = await _printPresetRepository.GetByIdAsync(printPresetId.Value, asNoTracking: true, cancellationToken);
        if (preset is null || preset.OwnerId != lecturerId) throw new AppException(403, "Mẫu bố cục in không tồn tại hoặc không thuộc quyền sở hữu của bạn.");
        return preset;
    }

    private void RefreshExamDerivedFields(Exam exam, DateTime now)
    {
        exam.QuestionCount = exam.ExamQuestions.Count;
        exam.HasAnswerKey = exam.ExamQuestions.Any(q => q.QuestionOptions.Any(o => o.IsCorrect));
        exam.RawSourceText = _parserService.SerializeQuestionsToRawText(exam.ExamQuestions);
        exam.UpdatedAt = now;
    }

    private static string ValidateImportFile(string fileName, long fileSizeBytes)
    {
        if (fileSizeBytes <= 0 || fileSizeBytes > MaxImportFileSizeBytes)
            throw new AppException(400, "Dung lượng file tải lên phải lớn hơn 0 và không vượt quá 5MB.");
        return Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".docx" => "DOCX",
            ".txt" => "TXT",
            _ => throw new AppException(400, "Chỉ hỗ trợ nhập file định dạng .docx hoặc .txt.")
        };
    }

    private List<ParsedQuestionDto> ResolveAndValidateQuestions(string? rawSourceText, List<ParsedQuestionDto>? explicitQuestions)
    {
        List<ParsedQuestionDto> questions;
        if (explicitQuestions is not null && explicitQuestions.Count > 0)
        {
            questions = explicitQuestions;
        }
        else
        {
            ParsePreviewResponseDto parsed = _parserService.ParseRawText(rawSourceText ?? string.Empty);
            if (!parsed.IsValid) throw new AppException(422, string.Join(" ", parsed.Warnings));
            questions = parsed.Questions;
        }

        if (questions.Count < 1) throw new AppException(422, "Đề kiểm tra phải có tối thiểu 1 câu hỏi (BR-07).");
        for (int i = 0; i < questions.Count; i++)
        {
            ParsedQuestionDto q = questions[i];
            if (string.IsNullOrWhiteSpace(q.Content)) throw new AppException(422, $"Câu {i + 1}: Nội dung câu hỏi không được để trống (BR-07).");
            if (q.Options.Count == 1) throw new AppException(422, $"Câu {i + 1}: Câu trắc nghiệm phải có ít nhất 2 phương án lựa chọn (BR-07).");
            if (q.Options.Any(o => string.IsNullOrWhiteSpace(o.Content))) throw new AppException(422, $"Câu {i + 1}: Không được để trống nội dung phương án (BR-07).");
        }

        return questions;
    }

    private static ExamQuestion BuildSingleQuestionEntity(SaveQuestionRequestDto request, int questionOrder, DateTime now)
    {
        string content = request.Content?.Trim() ?? string.Empty;
        if (content.Length == 0) throw new AppException(422, "Nội dung câu hỏi không được để trống (BR-07).");

        string requestedType = (request.QuestionType ?? "SINGLE_CHOICE").Trim().ToUpperInvariant();
        if (!ValidQuestionTypes.Contains(requestedType)) throw new AppException(400, "Loại câu hỏi không hợp lệ.");

        List<ParsedOptionDto> opts = requestedType == "TEXT_ONLY"
            ? new List<ParsedOptionDto>()
            : request.Options.Where(o => !string.IsNullOrWhiteSpace(o.Content)).ToList();

        if (requestedType != "TEXT_ONLY" && opts.Count < 2)
            throw new AppException(422, "Câu trắc nghiệm phải có ít nhất 2 phương án lựa chọn (BR-07).");

        int correctCount = opts.Count(o => o.IsCorrect);
        string resolvedType = opts.Count == 0
            ? "TEXT_ONLY"
            : correctCount > 1 ? "MULTIPLE_CHOICE" : "SINGLE_CHOICE";

        var entity = new ExamQuestion
        {
            QuestionOrder = questionOrder,
            QuestionType = resolvedType,
            Content = content,
            Explanation = string.IsNullOrWhiteSpace(request.Explanation) ? null : request.Explanation.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        for (int j = 0; j < opts.Count; j++)
        {
            entity.QuestionOptions.Add(new QuestionOption
            {
                OptionOrder = (byte)(j + 1),
                OptionLabel = ((char)('A' + j)).ToString(),
                Content = opts[j].Content.Trim(),
                IsCorrect = opts[j].IsCorrect
            });
        }

        return entity;
    }

    private static List<ExamQuestion> BuildQuestionEntities(List<ParsedQuestionDto> questions, DateTime now)
    {
        var result = new List<ExamQuestion>(questions.Count);
        for (int i = 0; i < questions.Count; i++)
        {
            ParsedQuestionDto dto = questions[i];
            int correctCount = dto.Options.Count(o => o.IsCorrect);
            string qType = dto.Options.Count == 0 ? "TEXT_ONLY" : correctCount > 1 ? "MULTIPLE_CHOICE" : "SINGLE_CHOICE";

            var entity = new ExamQuestion
            {
                QuestionOrder = i + 1,
                QuestionType = qType,
                Content = dto.Content.Trim(),
                Explanation = string.IsNullOrWhiteSpace(dto.Explanation) ? null : dto.Explanation.Trim(),
                CreatedAt = now,
                UpdatedAt = now
            };

            for (int j = 0; j < dto.Options.Count; j++)
            {
                ParsedOptionDto opt = dto.Options[j];
                string label = string.IsNullOrWhiteSpace(opt.OptionLabel) ? ((char)('A' + j)).ToString() : opt.OptionLabel.Trim().ToUpperInvariant();
                entity.QuestionOptions.Add(new QuestionOption
                {
                    OptionOrder = (byte)(j + 1),
                    OptionLabel = label,
                    Content = opt.Content.Trim(),
                    IsCorrect = opt.IsCorrect
                });
            }

            result.Add(entity);
        }

        return result;
    }

    private static string SerializeWithAnswerOption(IEnumerable<ExamQuestion> questions, bool includeAnswers)
    {
        var sb = new StringBuilder();
        List<ExamQuestion> ordered = questions.OrderBy(q => q.QuestionOrder).ToList();
        for (int i = 0; i < ordered.Count; i++)
        {
            ExamQuestion q = ordered[i];
            if (i > 0) sb.AppendLine();
            sb.AppendLine($"Câu {i + 1}: {q.Content}");
            foreach (QuestionOption opt in q.QuestionOptions.OrderBy(o => o.OptionOrder))
            {
                string star = includeAnswers && opt.IsCorrect ? "*" : string.Empty;
                sb.AppendLine($"{star}{opt.OptionLabel}. {opt.Content}");
            }

            if (includeAnswers && !string.IsNullOrWhiteSpace(q.Explanation))
            {
                sb.AppendLine($"Giải thích: {q.Explanation}");
            }
        }

        return sb.ToString().TrimEnd();
    }

    private ShareExamResponseDto BuildShareResponse(Exam exam, string publicShareBaseUrl)
    {
        string sharePath = string.IsNullOrWhiteSpace(exam.ShareSlug) ? string.Empty : $"/share/{exam.ShareSlug}";
        string fullUrl = string.IsNullOrWhiteSpace(sharePath) ? string.Empty : $"{publicShareBaseUrl.TrimEnd('/')}{sharePath}";
        return new ShareExamResponseDto
        {
            ExamId = exam.Id,
            ShareSlug = exam.ShareSlug ?? string.Empty,
            SharePath = sharePath,
            QrEnabledOnPrint = exam.QrEnabledOnPrint,
            QrPngBase64 = string.IsNullOrWhiteSpace(fullUrl) ? string.Empty : Convert.ToBase64String(_pdfGeneratorService.GenerateQrPngBytes(fullUrl))
        };
    }

    private async Task<string> EnsureShareSlugAsync(long examId, long lecturerId, CancellationToken cancellationToken)
    {
        Exam tracked = await LoadOwnedExamAsync(lecturerId, examId, asNoTracking: false, cancellationToken);
        if (string.IsNullOrWhiteSpace(tracked.ShareSlug))
        {
            tracked.ShareSlug = await GenerateUniqueSlugAsync(tracked.Title, cancellationToken);
            tracked.QrEnabledOnPrint = true;
            tracked.UpdatedAt = DateTime.UtcNow;
            await _examRepository.UpdateShareSettingsAsync(tracked, cancellationToken);
        }

        return tracked.ShareSlug;
    }

    private async Task<string> GenerateUniqueSlugAsync(string title, CancellationToken cancellationToken)
    {
        string baseSlug = Slugify(title);
        if (baseSlug.Length > 48) baseSlug = baseSlug[..48].TrimEnd('-');

        for (int attempt = 0; attempt < 10; attempt++)
        {
            string suffix = Convert.ToHexString(RandomNumberGenerator.GetBytes(3)).ToLowerInvariant();
            string candidate = string.IsNullOrEmpty(baseSlug) ? $"exam-{suffix}" : $"{baseSlug}-{suffix}";
            if (!await _examRepository.ShareSlugExistsAsync(candidate, cancellationToken)) return candidate;
        }

        return $"exam-{Guid.NewGuid():N}"[..24];
    }

    private static string Slugify(string input)
    {
        string normalized = input.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char c in normalized)
        {
            if (c == 'đ' || c == 'Đ') { sb.Append('d'); continue; }
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                sb.Append(char.ToLowerInvariant(c));
        }

        string cleaned = NonSlugCharsRegex().Replace(sb.ToString(), "-").Trim('-');
        return MultiDashRegex().Replace(cleaned, "-");
    }

    private static string ValidateTitle(string title)
    {
        string trimmed = title?.Trim() ?? string.Empty;
        if (trimmed.Length == 0 || trimmed.Length > 255) throw new AppException(400, "Tiêu đề bài kiểm tra không được để trống và tối đa 255 ký tự.");
        return trimmed;
    }

    private static string NormalizeMaterialType(string materialType)
    {
        string upper = (materialType ?? string.Empty).Trim().ToUpperInvariant();
        if (upper == "EXAM") upper = "MULTIPLE_CHOICE_EXAM";
        else if (upper == "PRACTICE") upper = "PRACTICE_TEST";
        if (!ValidMaterialTypes.Contains(upper)) throw new AppException(400, "Loại học liệu không hợp lệ (MULTIPLE_CHOICE_EXAM, WORKSHEET, PRACTICE_TEST).");
        return upper;
    }

    private static string NormalizePaperSize(string paperSize)
    {
        string upper = (paperSize ?? string.Empty).Trim().ToUpperInvariant();
        if (!ValidPaperSizes.Contains(upper)) throw new AppException(400, "Khổ giấy không hợp lệ (chỉ hỗ trợ A4, A5, B5, LETTER).");
        return upper;
    }

    private static ParsedQuestionDto MapEntityToParsed(ExamQuestion q) => new()
    {
        QuestionOrder = q.QuestionOrder,
        QuestionType = q.QuestionType,
        Content = q.Content,
        Explanation = q.Explanation,
        Options = q.QuestionOptions.OrderBy(o => o.OptionOrder).Select(o => new ParsedOptionDto
        {
            OptionOrder = o.OptionOrder,
            OptionLabel = o.OptionLabel,
            Content = o.Content,
            IsCorrect = o.IsCorrect
        }).ToList()
    };

    private static QuestionItemDto MapQuestionItem(ExamQuestion q) => new()
    {
        Id = q.Id,
        QuestionOrder = q.QuestionOrder,
        QuestionType = q.QuestionType,
        Content = q.Content,
        Explanation = q.Explanation,
        HasCorrectAnswer = q.QuestionOptions.Any(o => o.IsCorrect),
        Options = q.QuestionOptions.OrderBy(o => o.OptionOrder).Select(o => new QuestionOptionItemDto
        {
            Id = o.Id,
            OptionOrder = o.OptionOrder,
            OptionLabel = o.OptionLabel,
            Content = o.Content,
            IsCorrect = o.IsCorrect
        }).ToList()
    };

    private static ExamAuthoringResponseDto MapToResponse(Exam exam) => new()
    {
        Id = exam.Id,
        FolderId = exam.FolderId,
        Title = exam.Title,
        MaterialType = exam.MaterialType,
        RawSourceText = exam.RawSourceText,
        SourceFileType = exam.SourceFileType,
        DefaultPaperSize = exam.DefaultPaperSize,
        HeaderTemplateId = exam.HeaderTemplateId,
        PrintLayoutPresetId = exam.PrintLayoutPresetId,
        Visibility = exam.Visibility,
        AnswerVisibility = exam.AnswerVisibility,
        HasAnswerKey = exam.HasAnswerKey,
        QuestionCount = exam.QuestionCount,
        ShareSlug = exam.ShareSlug,
        QrEnabledOnPrint = exam.QrEnabledOnPrint,
        CreatedAt = exam.CreatedAt,
        UpdatedAt = exam.UpdatedAt,
        Questions = exam.ExamQuestions.OrderBy(q => q.QuestionOrder).Select(MapEntityToParsed).ToList()
    };

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlugCharsRegex();

    [GeneratedRegex("-{2,}")]
    private static partial Regex MultiDashRegex();
}
