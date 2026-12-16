using System.Text;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class PrintTemplateService : IPrintTemplateService
{
    private static readonly HashSet<string> ValidPaperSizes = new(StringComparer.OrdinalIgnoreCase) { "A4", "A5", "B5", "LETTER" };

    private readonly IHeaderTemplateRepository _headerTemplateRepository;
    private readonly IPrintLayoutPresetRepository _printPresetRepository;
    private readonly IExamAuthoringRepository _examAuthoringRepository;
    private readonly IExamPdfGeneratorService _pdfGeneratorService;

    public PrintTemplateService(
        IHeaderTemplateRepository headerTemplateRepository,
        IPrintLayoutPresetRepository printPresetRepository,
        IExamAuthoringRepository examAuthoringRepository,
        IExamPdfGeneratorService pdfGeneratorService)
    {
        _headerTemplateRepository = headerTemplateRepository;
        _printPresetRepository = printPresetRepository;
        _examAuthoringRepository = examAuthoringRepository;
        _pdfGeneratorService = pdfGeneratorService;
    }

    public async Task<List<HeaderTemplateDto>> GetHeaderTemplatesAsync(long lecturerId, string? q = null, CancellationToken cancellationToken = default)
    {
        List<HeaderTemplate> list = await _headerTemplateRepository.GetByOwnerAsync(lecturerId, q, cancellationToken);
        return list.Select(MapHeader).ToList();
    }

    public async Task<HeaderTemplateDto> CreateHeaderTemplateAsync(long lecturerId, SaveHeaderTemplateRequestDto request, CancellationToken cancellationToken = default)
    {
        ValidateHeaderRequest(request);
        DateTime now = DateTime.UtcNow;

        var entity = new HeaderTemplate
        {
            OwnerId = lecturerId,
            Name = request.Name.Trim(),
            SchoolName = TrimOrNull(request.SchoolName),
            DepartmentName = TrimOrNull(request.DepartmentName),
            SubjectLabel = TrimOrNull(request.SubjectLabel),
            ShowStudentFields = request.ShowStudentFields,
            CustomNote = TrimOrNull(request.CustomNote),
            IsDefault = request.IsDefault,
            CreatedAt = now,
            UpdatedAt = now
        };

        return MapHeader(await _headerTemplateRepository.SaveAsync(entity, request.IsDefault, cancellationToken));
    }

    public async Task<HeaderTemplateDto> UpdateHeaderTemplateAsync(long lecturerId, long id, SaveHeaderTemplateRequestDto request, CancellationToken cancellationToken = default)
    {
        ValidateHeaderRequest(request);
        HeaderTemplate existing = await LoadOwnedHeaderAsync(lecturerId, id, asNoTracking: false, cancellationToken);

        existing.Name = request.Name.Trim();
        existing.SchoolName = TrimOrNull(request.SchoolName);
        existing.DepartmentName = TrimOrNull(request.DepartmentName);
        existing.SubjectLabel = TrimOrNull(request.SubjectLabel);
        existing.ShowStudentFields = request.ShowStudentFields;
        existing.CustomNote = TrimOrNull(request.CustomNote);
        existing.IsDefault = request.IsDefault;
        existing.UpdatedAt = DateTime.UtcNow;

        return MapHeader(await _headerTemplateRepository.SaveAsync(existing, request.IsDefault, cancellationToken));
    }

    public async Task<HeaderTemplateDto> SetDefaultHeaderTemplateAsync(long lecturerId, long id, CancellationToken cancellationToken = default)
    {
        HeaderTemplate existing = await LoadOwnedHeaderAsync(lecturerId, id, asNoTracking: false, cancellationToken);
        existing.IsDefault = true;
        existing.UpdatedAt = DateTime.UtcNow;
        return MapHeader(await _headerTemplateRepository.SaveAsync(existing, clearOtherDefaults: true, cancellationToken));
    }

    public async Task<HeaderTemplateDto> CloneHeaderTemplateAsync(long lecturerId, long id, CancellationToken cancellationToken = default)
    {
        HeaderTemplate source = await LoadOwnedHeaderAsync(lecturerId, id, asNoTracking: true, cancellationToken);
        DateTime now = DateTime.UtcNow;
        string cloneName = $"{source.Name} (Bản sao)";
        if (cloneName.Length > 150) cloneName = cloneName[..150];

        var clone = new HeaderTemplate
        {
            OwnerId = lecturerId,
            Name = cloneName,
            SchoolName = source.SchoolName,
            DepartmentName = source.DepartmentName,
            SubjectLabel = source.SubjectLabel,
            ShowStudentFields = source.ShowStudentFields,
            CustomNote = source.CustomNote,
            IsDefault = false,
            CreatedAt = now,
            UpdatedAt = now
        };

        return MapHeader(await _headerTemplateRepository.SaveAsync(clone, clearOtherDefaults: false, cancellationToken));
    }

    public async Task<List<TemplateUsageItemDto>> GetHeaderTemplateUsageAsync(long lecturerId, long id, CancellationToken cancellationToken = default)
    {
        await LoadOwnedHeaderAsync(lecturerId, id, asNoTracking: true, cancellationToken);
        List<Exam> exams = await _headerTemplateRepository.GetExamsUsingTemplateAsync(lecturerId, id, cancellationToken);
        return exams.Select(MapUsage).ToList();
    }

    public async Task DeleteHeaderTemplateAsync(long lecturerId, long id, CancellationToken cancellationToken = default)
    {
        HeaderTemplate existing = await LoadOwnedHeaderAsync(lecturerId, id, asNoTracking: false, cancellationToken);
        await _headerTemplateRepository.DeleteAndUnlinkExamsAsync(existing, cancellationToken);
    }

    public async Task<List<PrintLayoutPresetDto>> GetPrintLayoutPresetsAsync(
        long lecturerId,
        string? q = null,
        string? paperSize = null,
        byte? columnCount = null,
        CancellationToken cancellationToken = default)
    {
        List<PrintLayoutPreset> list = await _printPresetRepository.GetByOwnerAsync(lecturerId, q, paperSize, columnCount, cancellationToken);
        return list.Select(MapPreset).ToList();
    }

    public async Task<PrintLayoutPresetDto> CreatePrintLayoutPresetAsync(long lecturerId, SavePrintLayoutPresetRequestDto request, CancellationToken cancellationToken = default)
    {
        string paperSize = ValidatePresetRequest(request);
        DateTime now = DateTime.UtcNow;

        var entity = new PrintLayoutPreset
        {
            OwnerId = lecturerId,
            Name = request.Name.Trim(),
            PaperSize = paperSize,
            ColumnCount = request.ColumnCount,
            FontSize = request.FontSize,
            MarginTopMm = request.MarginTopMm,
            MarginBottomMm = request.MarginBottomMm,
            MarginLeftMm = request.MarginLeftMm,
            MarginRightMm = request.MarginRightMm,
            AnswerSpaceLines = request.AnswerSpaceLines,
            IsDefault = request.IsDefault,
            CreatedAt = now,
            UpdatedAt = now
        };

        return MapPreset(await _printPresetRepository.SaveAsync(entity, request.IsDefault, cancellationToken));
    }

    public async Task<PrintLayoutPresetDto> UpdatePrintLayoutPresetAsync(long lecturerId, long id, SavePrintLayoutPresetRequestDto request, CancellationToken cancellationToken = default)
    {
        string paperSize = ValidatePresetRequest(request);
        PrintLayoutPreset existing = await LoadOwnedPresetAsync(lecturerId, id, asNoTracking: false, cancellationToken);

        existing.Name = request.Name.Trim();
        existing.PaperSize = paperSize;
        existing.ColumnCount = request.ColumnCount;
        existing.FontSize = request.FontSize;
        existing.MarginTopMm = request.MarginTopMm;
        existing.MarginBottomMm = request.MarginBottomMm;
        existing.MarginLeftMm = request.MarginLeftMm;
        existing.MarginRightMm = request.MarginRightMm;
        existing.AnswerSpaceLines = request.AnswerSpaceLines;
        existing.IsDefault = request.IsDefault;
        existing.UpdatedAt = DateTime.UtcNow;

        return MapPreset(await _printPresetRepository.SaveAsync(existing, request.IsDefault, cancellationToken));
    }

    public async Task<PrintLayoutPresetDto> SetDefaultPrintLayoutPresetAsync(long lecturerId, long id, CancellationToken cancellationToken = default)
    {
        PrintLayoutPreset existing = await LoadOwnedPresetAsync(lecturerId, id, asNoTracking: false, cancellationToken);
        existing.IsDefault = true;
        existing.UpdatedAt = DateTime.UtcNow;
        return MapPreset(await _printPresetRepository.SaveAsync(existing, clearOtherDefaults: true, cancellationToken));
    }

    public async Task<PrintLayoutPresetDto> ClonePrintLayoutPresetAsync(long lecturerId, long id, CancellationToken cancellationToken = default)
    {
        PrintLayoutPreset source = await LoadOwnedPresetAsync(lecturerId, id, asNoTracking: true, cancellationToken);
        DateTime now = DateTime.UtcNow;
        string cloneName = $"{source.Name} (Bản sao)";
        if (cloneName.Length > 150) cloneName = cloneName[..150];

        var clone = new PrintLayoutPreset
        {
            OwnerId = lecturerId,
            Name = cloneName,
            PaperSize = source.PaperSize,
            ColumnCount = source.ColumnCount,
            FontSize = source.FontSize,
            MarginTopMm = source.MarginTopMm,
            MarginBottomMm = source.MarginBottomMm,
            MarginLeftMm = source.MarginLeftMm,
            MarginRightMm = source.MarginRightMm,
            AnswerSpaceLines = source.AnswerSpaceLines,
            IsDefault = false,
            CreatedAt = now,
            UpdatedAt = now
        };

        return MapPreset(await _printPresetRepository.SaveAsync(clone, clearOtherDefaults: false, cancellationToken));
    }

    public async Task<List<TemplateUsageItemDto>> GetPrintLayoutPresetUsageAsync(long lecturerId, long id, CancellationToken cancellationToken = default)
    {
        await LoadOwnedPresetAsync(lecturerId, id, asNoTracking: true, cancellationToken);
        List<Exam> exams = await _printPresetRepository.GetExamsUsingPresetAsync(lecturerId, id, cancellationToken);
        return exams.Select(MapUsage).ToList();
    }

    public async Task<ExportedFileResultDto> PreviewPrintLayoutPresetPdfAsync(
        long lecturerId,
        long id,
        long? headerTemplateId,
        CancellationToken cancellationToken = default)
    {
        PrintLayoutPreset preset = await LoadOwnedPresetAsync(lecturerId, id, asNoTracking: true, cancellationToken);
        HeaderTemplate? header = headerTemplateId.HasValue
            ? await LoadOwnedHeaderAsync(lecturerId, headerTemplateId.Value, asNoTracking: true, cancellationToken)
            : (await _headerTemplateRepository.GetByOwnerAsync(lecturerId, null, cancellationToken)).FirstOrDefault(h => h.IsDefault);

        return _pdfGeneratorService.GenerateLayoutSamplePreviewPdf(preset, header);
    }

    public async Task DeletePrintLayoutPresetAsync(long lecturerId, long id, CancellationToken cancellationToken = default)
    {
        PrintLayoutPreset existing = await LoadOwnedPresetAsync(lecturerId, id, asNoTracking: false, cancellationToken);
        await _printPresetRepository.DeleteAndUnlinkExamsAsync(existing, cancellationToken);
    }

    public async Task<List<AnswerSheetExamOptionDto>> GetAnswerSheetExamsAsync(long lecturerId, CancellationToken cancellationToken = default)
    {
        List<Exam> exams = await _examAuthoringRepository.GetExamsByOwnerAsync(lecturerId, cancellationToken);
        return exams.Select(e => new AnswerSheetExamOptionDto
        {
            ExamId = e.Id,
            Title = e.Title,
            QuestionCount = e.QuestionCount,
            HasAnswerKey = e.HasAnswerKey,
            DefaultPaperSize = e.DefaultPaperSize
        }).ToList();
    }

    public async Task<ExportedFileResultDto> ExportAnswerSheetPdfAsync(long lecturerId, ExportAnswerSheetPdfRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.QuestionCount < 10 || request.QuestionCount > 200)
            throw new AppException(400, "Số lượng câu hỏi trên phiếu tô phải nằm trong khoảng 10 đến 200.");

        request.PaperSize = NormalizePaperSize(request.PaperSize);
        HeaderTemplate? headerTemplate = request.HeaderTemplateId.HasValue
            ? await LoadOwnedHeaderAsync(lecturerId, request.HeaderTemplateId.Value, asNoTracking: true, cancellationToken)
            : null;

        return _pdfGeneratorService.GenerateAnswerSheetPdf(request, headerTemplate);
    }

    public async Task<ExportedFileResultDto> ExportAnswerSheetKeyPdfAsync(long lecturerId, ExportOmrKeyRequestDto request, CancellationToken cancellationToken = default)
    {
        Exam exam = await _examAuthoringRepository.GetByIdWithQuestionsAsync(request.ExamId, asNoTracking: true, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy bài kiểm tra.");
        if (exam.OwnerId != lecturerId) throw new AppException(403, "Bạn không có quyền truy cập bài kiểm tra này.");

        request.PaperSize = NormalizePaperSize(request.PaperSize);
        HeaderTemplate? header = request.HeaderTemplateId.HasValue
            ? await LoadOwnedHeaderAsync(lecturerId, request.HeaderTemplateId.Value, asNoTracking: true, cancellationToken)
            : null;

        return _pdfGeneratorService.GenerateAnswerSheetKeyPdf(exam, request, header);
    }

    public async Task<ExportedFileResultDto> ExportAnswerSheetBatchPdfAsync(long lecturerId, ExportOmrBatchRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request.QuestionCount < 10 || request.QuestionCount > 200)
            throw new AppException(400, "Số lượng câu hỏi trên phiếu tô phải nằm trong khoảng 10 đến 200.");
        if (request.VariantCount < 2 || request.VariantCount > 20)
            throw new AppException(400, "Số lượng mã đề trên gói phiếu OMR phải từ 2 đến 20.");

        request.PaperSize = NormalizePaperSize(request.PaperSize);
        HeaderTemplate? header = request.HeaderTemplateId.HasValue
            ? await LoadOwnedHeaderAsync(lecturerId, request.HeaderTemplateId.Value, asNoTracking: true, cancellationToken)
            : null;

        return _pdfGeneratorService.GenerateAnswerSheetBatchPdf(request, header);
    }

    public async Task<ExportedFileResultDto> ExportAnswerSheetKeyCsvAsync(long lecturerId, long examId, CancellationToken cancellationToken = default)
    {
        Exam exam = await _examAuthoringRepository.GetByIdWithQuestionsAsync(examId, asNoTracking: true, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy bài kiểm tra.");
        if (exam.OwnerId != lecturerId) throw new AppException(403, "Bạn không có quyền truy cập bài kiểm tra này.");

        var sb = new StringBuilder();
        sb.AppendLine("QuestionOrder,QuestionType,CorrectOptions");
        foreach (ExamQuestion q in exam.ExamQuestions.OrderBy(x => x.QuestionOrder))
        {
            string correct = string.Join("|", q.QuestionOptions.Where(o => o.IsCorrect).OrderBy(o => o.OptionOrder).Select(o => o.OptionLabel));
            sb.AppendLine($"{q.QuestionOrder},{q.QuestionType},\"{correct}\"");
        }

        byte[] bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return new ExportedFileResultDto
        {
            Content = bytes,
            ContentType = "text/csv; charset=utf-8",
            FileName = $"omr_key_exam_{examId}.csv"
        };
    }

    private async Task<HeaderTemplate> LoadOwnedHeaderAsync(long lecturerId, long id, bool asNoTracking, CancellationToken cancellationToken)
    {
        HeaderTemplate existing = await _headerTemplateRepository.GetByIdAsync(id, asNoTracking, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy mẫu đầu đề.");
        if (existing.OwnerId != lecturerId) throw new AppException(403, "Bạn không có quyền truy cập mẫu đầu đề này.");
        return existing;
    }

    private async Task<PrintLayoutPreset> LoadOwnedPresetAsync(long lecturerId, long id, bool asNoTracking, CancellationToken cancellationToken)
    {
        PrintLayoutPreset existing = await _printPresetRepository.GetByIdAsync(id, asNoTracking, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy mẫu bố cục in.");
        if (existing.OwnerId != lecturerId) throw new AppException(403, "Bạn không có quyền truy cập mẫu bố cục in này.");
        return existing;
    }

    private static string NormalizePaperSize(string paperSize)
    {
        string upper = (paperSize ?? "A4").Trim().ToUpperInvariant();
        if (!ValidPaperSizes.Contains(upper)) throw new AppException(400, "Khổ giấy không hợp lệ (A4, A5, B5, LETTER).");
        return upper;
    }

    private static void ValidateHeaderRequest(SaveHeaderTemplateRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 150)
            throw new AppException(400, "Tên mẫu đầu đề không được để trống và tối đa 150 ký tự.");
    }

    private static string ValidatePresetRequest(SavePrintLayoutPresetRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 150)
            throw new AppException(400, "Tên mẫu bố cục in không được để trống và tối đa 150 ký tự.");
        string paperSize = NormalizePaperSize(request.PaperSize);
        if (request.ColumnCount != 1 && request.ColumnCount != 2) throw new AppException(400, "Số cột in chỉ hỗ trợ 1 hoặc 2 cột.");
        if (request.FontSize < 6.0m || request.FontSize > 36.0m) throw new AppException(400, "Cỡ chữ phải nằm trong khoảng 6.0 đến 36.0 pt.");
        if (request.MarginTopMm < 0 || request.MarginBottomMm < 0 || request.MarginLeftMm < 0 || request.MarginRightMm < 0)
            throw new AppException(400, "Lề trang in không được là số âm.");
        if (request.AnswerSpaceLines < 0) throw new AppException(400, "Số dòng trống tự luận không được là số âm.");
        return paperSize;
    }

    private static string? TrimOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static HeaderTemplateDto MapHeader(HeaderTemplate entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        SchoolName = entity.SchoolName,
        DepartmentName = entity.DepartmentName,
        SubjectLabel = entity.SubjectLabel,
        ShowStudentFields = entity.ShowStudentFields,
        CustomNote = entity.CustomNote,
        IsDefault = entity.IsDefault,
        CreatedAt = entity.CreatedAt,
        UpdatedAt = entity.UpdatedAt
    };

    private static PrintLayoutPresetDto MapPreset(PrintLayoutPreset entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        PaperSize = entity.PaperSize,
        ColumnCount = entity.ColumnCount,
        FontSize = entity.FontSize,
        MarginTopMm = entity.MarginTopMm,
        MarginBottomMm = entity.MarginBottomMm,
        MarginLeftMm = entity.MarginLeftMm,
        MarginRightMm = entity.MarginRightMm,
        AnswerSpaceLines = entity.AnswerSpaceLines,
        IsDefault = entity.IsDefault,
        CreatedAt = entity.CreatedAt,
        UpdatedAt = entity.UpdatedAt
    };

    private static TemplateUsageItemDto MapUsage(Exam e) => new()
    {
        ExamId = e.Id,
        Title = e.Title,
        DefaultPaperSize = e.DefaultPaperSize,
        QuestionCount = e.QuestionCount,
        UpdatedAt = e.UpdatedAt
    };
}
