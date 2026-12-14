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
    private static readonly HashSet<string> ValidPaperSizes = new(StringComparer.OrdinalIgnoreCase)
    {
        "A4", "A5", "B5", "LETTER"
    };

    private static readonly HashSet<string> ValidMaterialTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "MULTIPLE_CHOICE_EXAM", "WORKSHEET", "PRACTICE_TEST"
    };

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

    public ParsePreviewResponseDto ParsePreview(ParsePreviewRequestDto request)
    {
        return _parserService.ParseRawText(request.RawSourceText);
    }

    public async Task<List<AuthoringFolderOptionDto>> GetAuthoringFoldersAsync(
        long lecturerId,
        CancellationToken cancellationToken = default)
    {
        List<Folder> folders = await _examRepository.GetFoldersByOwnerAsync(lecturerId, cancellationToken);
        return folders.Select(f => new AuthoringFolderOptionDto
        {
            Id = f.Id,
            Name = f.Name,
            Level = f.Level,
            ParentId = f.ParentId
        }).ToList();
    }

    public async Task<ExamAuthoringResponseDto> GetExamForAuthoringAsync(
        long lecturerId,
        long examId,
        CancellationToken cancellationToken = default)
    {
        Exam exam = await _examRepository.GetByIdWithQuestionsAsync(examId, asNoTracking: true, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy bài kiểm tra.");

        if (exam.OwnerId != lecturerId)
        {
            throw new AppException(403, "Bạn không có quyền truy cập bài kiểm tra này.");
        }

        return MapToResponse(exam);
    }

    public async Task<ExamAuthoringResponseDto> CreateExamAsync(
        long lecturerId,
        CreateExamRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return await CreateExamInternalAsync(lecturerId, request, "TEXT", cancellationToken);
    }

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
        if (fileSizeBytes <= 0 || fileSizeBytes > MaxImportFileSizeBytes)
        {
            throw new AppException(400, "Dung lượng file tải lên phải lớn hơn 0 và không vượt quá 5MB.");
        }

        string ext = Path.GetExtension(fileName).ToLowerInvariant();
        string sourceFileType = ext switch
        {
            ".docx" => "DOCX",
            ".txt" => "TXT",
            _ => throw new AppException(400, "Chỉ hỗ trợ nhập file định dạng .docx hoặc .txt.")
        };

        string rawText = await _parserService.ExtractTextFromFileAsync(fileStream, fileName, cancellationToken);
        string resolvedTitle = string.IsNullOrWhiteSpace(title)
            ? Path.GetFileNameWithoutExtension(fileName).Trim()
            : title.Trim();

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

    public async Task<ExamAuthoringResponseDto> UpdateExamAsync(
        long lecturerId,
        long examId,
        UpdateExamRequestDto request,
        CancellationToken cancellationToken = default)
    {
        Exam exam = await _examRepository.GetByIdWithQuestionsAsync(examId, asNoTracking: false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy bài kiểm tra.");

        if (exam.OwnerId != lecturerId)
        {
            throw new AppException(403, "Bạn không có quyền chỉnh sửa bài kiểm tra này.");
        }

        string title = ValidateTitle(request.Title);
        string materialType = NormalizeMaterialType(request.MaterialType);
        string paperSize = NormalizePaperSize(request.DefaultPaperSize);

        await ValidateFolderAndTemplatesAsync(
            lecturerId,
            request.FolderId,
            request.HeaderTemplateId,
            request.PrintLayoutPresetId,
            cancellationToken);

        List<ParsedQuestionDto> parsedQuestions = ResolveAndValidateQuestions(request.RawSourceText, request.Questions);
        DateTime now = DateTime.UtcNow;

        exam.Title = title;
        exam.FolderId = request.FolderId;
        exam.MaterialType = materialType;
        exam.RawSourceText = request.RawSourceText;
        exam.DefaultPaperSize = paperSize;
        exam.HeaderTemplateId = request.HeaderTemplateId;
        exam.PrintLayoutPresetId = request.PrintLayoutPresetId;
        exam.QuestionCount = parsedQuestions.Count;
        exam.HasAnswerKey = parsedQuestions.Any(q => q.Options.Any(o => o.IsCorrect));
        exam.UpdatedAt = now;

        List<ExamQuestion> newQuestions = BuildQuestionEntities(parsedQuestions, now);
        Exam updated = await _examRepository.UpdateExamWithQuestionsAsync(exam, newQuestions, cancellationToken);
        return MapToResponse(updated);
    }

    public async Task<ExportedFileResultDto> ExportExamPdfAsync(
        long lecturerId,
        long examId,
        ExportExamPdfRequestDto request,
        string publicShareBaseUrl,
        CancellationToken cancellationToken = default)
    {
        Exam exam = await _examRepository.GetByIdWithQuestionsAsync(examId, asNoTracking: true, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy bài kiểm tra.");

        if (exam.OwnerId != lecturerId)
        {
            throw new AppException(403, "Bạn không có quyền xuất PDF bài kiểm tra này.");
        }

        if (request.VariantCount < 1 || request.VariantCount > 20)
        {
            throw new AppException(400, "Số lượng mã đề phải nằm trong khoảng từ 1 đến 20.");
        }

        request.PaperSize = NormalizePaperSize(string.IsNullOrWhiteSpace(request.PaperSize) ? exam.DefaultPaperSize : request.PaperSize);

        long? headerId = request.HeaderTemplateId ?? exam.HeaderTemplateId;
        long? presetId = request.PrintLayoutPresetId ?? exam.PrintLayoutPresetId;

        HeaderTemplate? headerTemplate = await LoadOwnedHeaderTemplateAsync(lecturerId, headerId, cancellationToken);
        PrintLayoutPreset? layoutPreset = await LoadOwnedPrintPresetAsync(lecturerId, presetId, cancellationToken);

        string? shareUrl = null;
        if (request.QrEnabled)
        {
            string slug = exam.ShareSlug ?? await EnsureShareSlugAsync(examId, lecturerId, cancellationToken);
            shareUrl = $"{publicShareBaseUrl.TrimEnd('/')}/share/{slug}";
        }

        return _pdfGeneratorService.GenerateExamExport(exam, headerTemplate, layoutPreset, request, shareUrl);
    }

    public async Task<ShareExamResponseDto> ConfigureShareAsync(
        long lecturerId,
        long examId,
        ShareExamRequestDto request,
        string publicShareBaseUrl,
        CancellationToken cancellationToken = default)
    {
        Exam exam = await _examRepository.GetByIdWithQuestionsAsync(examId, asNoTracking: false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy bài kiểm tra.");

        if (exam.OwnerId != lecturerId)
        {
            throw new AppException(403, "Bạn không có quyền chia sẻ bài kiểm tra này.");
        }

        if (string.IsNullOrWhiteSpace(exam.ShareSlug))
        {
            exam.ShareSlug = await GenerateUniqueSlugAsync(exam.Title, cancellationToken);
        }

        if (request.QrEnabledOnPrint.HasValue)
        {
            exam.QrEnabledOnPrint = request.QrEnabledOnPrint.Value;
        }

        exam.UpdatedAt = DateTime.UtcNow;
        await _examRepository.UpdateShareSettingsAsync(exam, cancellationToken);

        string sharePath = $"/share/{exam.ShareSlug}";
        string fullUrl = $"{publicShareBaseUrl.TrimEnd('/')}{sharePath}";
        byte[] qrBytes = _pdfGeneratorService.GenerateQrPngBytes(fullUrl);

        return new ShareExamResponseDto
        {
            ExamId = exam.Id,
            ShareSlug = exam.ShareSlug,
            SharePath = sharePath,
            QrEnabledOnPrint = exam.QrEnabledOnPrint,
            QrPngBase64 = Convert.ToBase64String(qrBytes)
        };
    }

    private async Task<ExamAuthoringResponseDto> CreateExamInternalAsync(
        long lecturerId,
        CreateExamRequestDto request,
        string sourceFileType,
        CancellationToken cancellationToken)
    {
        string title = ValidateTitle(request.Title);
        string materialType = NormalizeMaterialType(request.MaterialType);
        string paperSize = NormalizePaperSize(request.DefaultPaperSize);

        await ValidateFolderAndTemplatesAsync(
            lecturerId,
            request.FolderId,
            request.HeaderTemplateId,
            request.PrintLayoutPresetId,
            cancellationToken);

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

        Exam created = await _examRepository.CreateExamWithQuestionsAsync(exam, cancellationToken);
        return MapToResponse(created);
    }

    private async Task ValidateFolderAndTemplatesAsync(
        long lecturerId,
        long folderId,
        long? headerTemplateId,
        long? printLayoutPresetId,
        CancellationToken cancellationToken)
    {
        if (folderId <= 0 || !await _examRepository.FolderBelongsToOwnerAsync(folderId, lecturerId, cancellationToken))
        {
            throw new AppException(422, "Thư mục lưu trữ không tồn tại hoặc không thuộc quyền sở hữu của bạn (BR-06).");
        }

        await LoadOwnedHeaderTemplateAsync(lecturerId, headerTemplateId, cancellationToken);
        await LoadOwnedPrintPresetAsync(lecturerId, printLayoutPresetId, cancellationToken);
    }

    private async Task<HeaderTemplate?> LoadOwnedHeaderTemplateAsync(long lecturerId, long? headerTemplateId, CancellationToken cancellationToken)
    {
        if (!headerTemplateId.HasValue)
        {
            return null;
        }

        HeaderTemplate? template = await _headerTemplateRepository.GetByIdAsync(headerTemplateId.Value, asNoTracking: true, cancellationToken);
        if (template is null || template.OwnerId != lecturerId)
        {
            throw new AppException(403, "Mẫu đầu đề không tồn tại hoặc không thuộc quyền sở hữu của bạn.");
        }

        return template;
    }

    private async Task<PrintLayoutPreset?> LoadOwnedPrintPresetAsync(long lecturerId, long? printPresetId, CancellationToken cancellationToken)
    {
        if (!printPresetId.HasValue)
        {
            return null;
        }

        PrintLayoutPreset? preset = await _printPresetRepository.GetByIdAsync(printPresetId.Value, asNoTracking: true, cancellationToken);
        if (preset is null || preset.OwnerId != lecturerId)
        {
            throw new AppException(403, "Mẫu bố cục in không tồn tại hoặc không thuộc quyền sở hữu của bạn.");
        }

        return preset;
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
            if (!parsed.IsValid)
            {
                throw new AppException(422, string.Join(" ", parsed.Warnings));
            }

            questions = parsed.Questions;
        }

        if (questions.Count < 1)
        {
            throw new AppException(422, "Đề kiểm tra phải có tối thiểu 1 câu hỏi (BR-07).");
        }

        for (int i = 0; i < questions.Count; i++)
        {
            ParsedQuestionDto q = questions[i];
            if (string.IsNullOrWhiteSpace(q.Content))
            {
                throw new AppException(422, $"Câu {i + 1}: Nội dung câu hỏi không được để trống (BR-07).");
            }

            if (q.Options.Count == 1)
            {
                throw new AppException(422, $"Câu {i + 1}: Câu trắc nghiệm phải có ít nhất 2 phương án lựa chọn (BR-07).");
            }

            if (q.Options.Any(o => string.IsNullOrWhiteSpace(o.Content)))
            {
                throw new AppException(422, $"Câu {i + 1}: Không được để trống nội dung phương án (BR-07).");
            }
        }

        return questions;
    }

    private static List<ExamQuestion> BuildQuestionEntities(List<ParsedQuestionDto> questions, DateTime now)
    {
        var result = new List<ExamQuestion>(questions.Count);
        for (int i = 0; i < questions.Count; i++)
        {
            ParsedQuestionDto dto = questions[i];
            int correctCount = dto.Options.Count(o => o.IsCorrect);
            string qType = dto.Options.Count == 0
                ? "TEXT_ONLY"
                : correctCount > 1
                    ? "MULTIPLE_CHOICE"
                    : "SINGLE_CHOICE";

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
                string label = string.IsNullOrWhiteSpace(opt.OptionLabel)
                    ? ((char)('A' + j)).ToString()
                    : opt.OptionLabel.Trim().ToUpperInvariant();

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

    private async Task<string> EnsureShareSlugAsync(long examId, long lecturerId, CancellationToken cancellationToken)
    {
        Exam tracked = await _examRepository.GetByIdWithQuestionsAsync(examId, asNoTracking: false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy bài kiểm tra.");

        if (tracked.OwnerId != lecturerId)
        {
            throw new AppException(403, "Bạn không có quyền truy cập bài kiểm tra này.");
        }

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
        if (baseSlug.Length > 48)
        {
            baseSlug = baseSlug[..48].TrimEnd('-');
        }

        for (int attempt = 0; attempt < 10; attempt++)
        {
            string suffix = Convert.ToHexString(RandomNumberGenerator.GetBytes(3)).ToLowerInvariant();
            string candidate = string.IsNullOrEmpty(baseSlug) ? $"exam-{suffix}" : $"{baseSlug}-{suffix}";
            if (!await _examRepository.ShareSlugExistsAsync(candidate, cancellationToken))
            {
                return candidate;
            }
        }

        return $"exam-{Guid.NewGuid():N}"[..24];
    }

    private static string Slugify(string input)
    {
        string normalized = input.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char c in normalized)
        {
            if (c == 'đ' || c == 'Đ')
            {
                sb.Append('d');
                continue;
            }

            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }

        string cleaned = NonSlugCharsRegex().Replace(sb.ToString(), "-").Trim('-');
        return MultiDashRegex().Replace(cleaned, "-");
    }

    private static string ValidateTitle(string title)
    {
        string trimmed = title?.Trim() ?? string.Empty;
        if (trimmed.Length == 0 || trimmed.Length > 255)
        {
            throw new AppException(400, "Tiêu đề bài kiểm tra không được để trống và tối đa 255 ký tự.");
        }

        return trimmed;
    }

    private static string NormalizeMaterialType(string materialType)
    {
        string upper = (materialType ?? string.Empty).Trim().ToUpperInvariant();
        if (upper == "EXAM")
        {
            upper = "MULTIPLE_CHOICE_EXAM";
        }
        else if (upper == "PRACTICE")
        {
            upper = "PRACTICE_TEST";
        }

        if (!ValidMaterialTypes.Contains(upper))
        {
            throw new AppException(400, "Loại học liệu không hợp lệ (MULTIPLE_CHOICE_EXAM, WORKSHEET, PRACTICE_TEST).");
        }

        return upper;
    }

    private static string NormalizePaperSize(string paperSize)
    {
        string upper = (paperSize ?? string.Empty).Trim().ToUpperInvariant();
        if (!ValidPaperSizes.Contains(upper))
        {
            throw new AppException(400, "Khổ giấy không hợp lệ (chỉ hỗ trợ A4, A5, B5, LETTER).");
        }

        return upper;
    }

    private static ExamAuthoringResponseDto MapToResponse(Exam exam)
    {
        return new ExamAuthoringResponseDto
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
            Questions = exam.ExamQuestions
                .OrderBy(q => q.QuestionOrder)
                .Select(q => new ParsedQuestionDto
                {
                    QuestionOrder = q.QuestionOrder,
                    QuestionType = q.QuestionType,
                    Content = q.Content,
                    Explanation = q.Explanation,
                    Options = q.QuestionOptions
                        .OrderBy(o => o.OptionOrder)
                        .Select(o => new ParsedOptionDto
                        {
                            OptionOrder = o.OptionOrder,
                            OptionLabel = o.OptionLabel,
                            Content = o.Content,
                            IsCorrect = o.IsCorrect
                        })
                        .ToList()
                })
                .ToList()
        };
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlugCharsRegex();

    [GeneratedRegex("-{2,}")]
    private static partial Regex MultiDashRegex();
}
