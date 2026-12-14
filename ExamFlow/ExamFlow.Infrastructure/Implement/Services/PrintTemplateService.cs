using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public class PrintTemplateService : IPrintTemplateService
{
    private static readonly HashSet<string> ValidPaperSizes = new(StringComparer.OrdinalIgnoreCase)
    {
        "A4", "A5", "B5", "LETTER"
    };

    private readonly IHeaderTemplateRepository _headerTemplateRepository;
    private readonly IPrintLayoutPresetRepository _printPresetRepository;
    private readonly IExamPdfGeneratorService _pdfGeneratorService;

    public PrintTemplateService(
        IHeaderTemplateRepository headerTemplateRepository,
        IPrintLayoutPresetRepository printPresetRepository,
        IExamPdfGeneratorService pdfGeneratorService)
    {
        _headerTemplateRepository = headerTemplateRepository;
        _printPresetRepository = printPresetRepository;
        _pdfGeneratorService = pdfGeneratorService;
    }

    public async Task<List<HeaderTemplateDto>> GetHeaderTemplatesAsync(long lecturerId, CancellationToken cancellationToken = default)
    {
        List<HeaderTemplate> list = await _headerTemplateRepository.GetByOwnerAsync(lecturerId, cancellationToken);
        return list.Select(MapHeader).ToList();
    }

    public async Task<HeaderTemplateDto> CreateHeaderTemplateAsync(
        long lecturerId,
        SaveHeaderTemplateRequestDto request,
        CancellationToken cancellationToken = default)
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

        HeaderTemplate saved = await _headerTemplateRepository.SaveAsync(entity, request.IsDefault, cancellationToken);
        return MapHeader(saved);
    }

    public async Task<HeaderTemplateDto> UpdateHeaderTemplateAsync(
        long lecturerId,
        long id,
        SaveHeaderTemplateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ValidateHeaderRequest(request);
        HeaderTemplate existing = await _headerTemplateRepository.GetByIdAsync(id, asNoTracking: false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy mẫu đầu đề.");

        if (existing.OwnerId != lecturerId)
        {
            throw new AppException(403, "Bạn không có quyền chỉnh sửa mẫu đầu đề này.");
        }

        existing.Name = request.Name.Trim();
        existing.SchoolName = TrimOrNull(request.SchoolName);
        existing.DepartmentName = TrimOrNull(request.DepartmentName);
        existing.SubjectLabel = TrimOrNull(request.SubjectLabel);
        existing.ShowStudentFields = request.ShowStudentFields;
        existing.CustomNote = TrimOrNull(request.CustomNote);
        existing.IsDefault = request.IsDefault;
        existing.UpdatedAt = DateTime.UtcNow;

        HeaderTemplate saved = await _headerTemplateRepository.SaveAsync(existing, request.IsDefault, cancellationToken);
        return MapHeader(saved);
    }

    public async Task DeleteHeaderTemplateAsync(long lecturerId, long id, CancellationToken cancellationToken = default)
    {
        HeaderTemplate existing = await _headerTemplateRepository.GetByIdAsync(id, asNoTracking: false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy mẫu đầu đề.");

        if (existing.OwnerId != lecturerId)
        {
            throw new AppException(403, "Bạn không có quyền xóa mẫu đầu đề này.");
        }

        await _headerTemplateRepository.DeleteAndUnlinkExamsAsync(existing, cancellationToken);
    }

    public async Task<List<PrintLayoutPresetDto>> GetPrintLayoutPresetsAsync(long lecturerId, CancellationToken cancellationToken = default)
    {
        List<PrintLayoutPreset> list = await _printPresetRepository.GetByOwnerAsync(lecturerId, cancellationToken);
        return list.Select(MapPreset).ToList();
    }

    public async Task<PrintLayoutPresetDto> CreatePrintLayoutPresetAsync(
        long lecturerId,
        SavePrintLayoutPresetRequestDto request,
        CancellationToken cancellationToken = default)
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

        PrintLayoutPreset saved = await _printPresetRepository.SaveAsync(entity, request.IsDefault, cancellationToken);
        return MapPreset(saved);
    }

    public async Task<PrintLayoutPresetDto> UpdatePrintLayoutPresetAsync(
        long lecturerId,
        long id,
        SavePrintLayoutPresetRequestDto request,
        CancellationToken cancellationToken = default)
    {
        string paperSize = ValidatePresetRequest(request);
        PrintLayoutPreset existing = await _printPresetRepository.GetByIdAsync(id, asNoTracking: false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy mẫu bố cục in.");

        if (existing.OwnerId != lecturerId)
        {
            throw new AppException(403, "Bạn không có quyền chỉnh sửa mẫu bố cục in này.");
        }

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

        PrintLayoutPreset saved = await _printPresetRepository.SaveAsync(existing, request.IsDefault, cancellationToken);
        return MapPreset(saved);
    }

    public async Task DeletePrintLayoutPresetAsync(long lecturerId, long id, CancellationToken cancellationToken = default)
    {
        PrintLayoutPreset existing = await _printPresetRepository.GetByIdAsync(id, asNoTracking: false, cancellationToken)
            ?? throw new AppException(404, "Không tìm thấy mẫu bố cục in.");

        if (existing.OwnerId != lecturerId)
        {
            throw new AppException(403, "Bạn không có quyền xóa mẫu bố cục in này.");
        }

        await _printPresetRepository.DeleteAndUnlinkExamsAsync(existing, cancellationToken);
    }

    public async Task<ExportedFileResultDto> ExportAnswerSheetPdfAsync(
        long lecturerId,
        ExportAnswerSheetPdfRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.QuestionCount < 10 || request.QuestionCount > 200)
        {
            throw new AppException(400, "Số lượng câu hỏi trên phiếu tô phải nằm trong khoảng 10 đến 200.");
        }

        string paperSize = (request.PaperSize ?? "A4").Trim().ToUpperInvariant();
        if (!ValidPaperSizes.Contains(paperSize))
        {
            throw new AppException(400, "Khổ giấy không hợp lệ (A4, A5, B5, LETTER).");
        }

        request.PaperSize = paperSize;
        HeaderTemplate? headerTemplate = null;

        if (request.HeaderTemplateId.HasValue)
        {
            headerTemplate = await _headerTemplateRepository.GetByIdAsync(request.HeaderTemplateId.Value, asNoTracking: true, cancellationToken);
            if (headerTemplate is null || headerTemplate.OwnerId != lecturerId)
            {
                throw new AppException(403, "Mẫu đầu đề không tồn tại hoặc không thuộc quyền sở hữu của bạn.");
            }
        }

        return _pdfGeneratorService.GenerateAnswerSheetPdf(request, headerTemplate);
    }

    private static void ValidateHeaderRequest(SaveHeaderTemplateRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 150)
        {
            throw new AppException(400, "Tên mẫu đầu đề không được để trống và tối đa 150 ký tự.");
        }
    }

    private static string ValidatePresetRequest(SavePrintLayoutPresetRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 150)
        {
            throw new AppException(400, "Tên mẫu bố cục in không được để trống và tối đa 150 ký tự.");
        }

        string paperSize = (request.PaperSize ?? string.Empty).Trim().ToUpperInvariant();
        if (!ValidPaperSizes.Contains(paperSize))
        {
            throw new AppException(400, "Khổ giấy không hợp lệ (A4, A5, B5, LETTER).");
        }

        if (request.ColumnCount != 1 && request.ColumnCount != 2)
        {
            throw new AppException(400, "Số cột in chỉ hỗ trợ 1 hoặc 2 cột.");
        }

        if (request.FontSize < 6.0m || request.FontSize > 36.0m)
        {
            throw new AppException(400, "Cỡ chữ phải nằm trong khoảng 6.0 đến 36.0 pt.");
        }

        if (request.MarginTopMm < 0 || request.MarginBottomMm < 0 || request.MarginLeftMm < 0 || request.MarginRightMm < 0)
        {
            throw new AppException(400, "Lề trang in không được là số âm.");
        }

        if (request.AnswerSpaceLines < 0)
        {
            throw new AppException(400, "Số dòng trống tự luận không được là số âm.");
        }

        return paperSize;
    }

    private static string? TrimOrNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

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
}
