using System.IO.Compression;
using System.Text;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.DTOs.Share;
using ExamFlow.Application.Interfaces.IRepositories;
using ExamFlow.Domain.Entities;
using ExamFlow.Infrastructure.Implement.Services;

namespace ExamFlow.Tests;

public class Tv2AuthoringTests
{
    [Fact]
    public void ParseRawText_ValidMixedQuestions_DetectsTypesAndExplanations()
    {
        var parser = new ExamTextParserService();
        string raw = """
            Câu 1: Thủ đô của Việt Nam là gì?
            A. TP. Hồ Chí Minh
            *B. Hà Nội
            C. Đà Nẵng
            Giải thích: Hà Nội là thủ đô.

            Câu 2: Chọn các số nguyên tố:
            *A. 2
            *B. 3
            C. 4

            Câu 3: Trình bày định lý Py-ta-go.
            """;

        ParsePreviewResponseDto result = parser.ParseRawText(raw);

        Assert.True(result.IsValid);
        Assert.Equal(3, result.QuestionCount);
        Assert.True(result.HasAnswerKey);
        Assert.Equal("SINGLE_CHOICE", result.Questions[0].QuestionType);
        Assert.Equal("Hà Nội là thủ đô.", result.Questions[0].Explanation);
        Assert.Equal("MULTIPLE_CHOICE", result.Questions[1].QuestionType);
        Assert.Equal("TEXT_ONLY", result.Questions[2].QuestionType);
    }

    [Fact]
    public void ParseRawText_SingleOptionQuestion_ReturnsBr07Warning()
    {
        var parser = new ExamTextParserService();
        ParsePreviewResponseDto result = parser.ParseRawText("Câu 1: Câu lỗi?\n*A. Chỉ có 1 đáp án");

        Assert.False(result.IsValid);
        Assert.Contains(result.Warnings, w => w.Contains("BR-07"));
    }

    [Fact]
    public void NormalizeRawText_ReNumbersAndStandardizesLabels()
    {
        var parser = new ExamTextParserService();
        NormalizeTextResponseDto res = parser.NormalizeRawText("Câu 9: Hỏi 1?\nB. Một\n*D. Hai");

        Assert.Equal(1, res.QuestionCount);
        Assert.Contains("Câu 1: Hỏi 1?", res.NormalizedText);
        Assert.Contains("A. Một", res.NormalizedText);
        Assert.Contains("*B. Hai", res.NormalizedText);
    }

    [Fact]
    public async Task BuildAndExtractDocx_RoundTripPreservesVietnamese()
    {
        var parser = new ExamTextParserService();
        string sample = parser.BuildSampleText(3, includeExplanation: true);
        byte[] docx = parser.BuildDocxBytesFromText("Đề mẫu", sample);

        using var ms = new MemoryStream(docx);
        string extracted = await parser.ExtractTextFromFileAsync(ms, "de_mau.docx");
        ParsePreviewResponseDto parsed = parser.ParseRawText(extracted);

        Assert.True(parsed.IsValid);
        Assert.Equal(3, parsed.QuestionCount);
    }

    [Fact]
    public void GenerateExamExport_AndBundleZip_DoesNotMutateOriginalExam()
    {
        var generator = new ExamPdfGeneratorService();
        Exam exam = BuildSampleExam();
        List<string> originalOrder = exam.ExamQuestions.OrderBy(q => q.QuestionOrder).Select(q => q.Content).ToList();

        ExportedFileResultDto singlePdf = generator.GenerateExamExport(
            exam, null, null,
            new ExportExamPdfRequestDto { PaperSize = "A4", ShuffleQuestions = true, ShuffleOptions = true, VariantCount = 1, IncludeAnswerKey = true, QrEnabled = true },
            "http://localhost:4200/share/de-mau");

        Assert.Equal("application/pdf", singlePdf.ContentType);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(singlePdf.Content, 0, 4));

        ExportedFileResultDto bundle = generator.GenerateBundleZip(
            exam, null, null,
            new ExportExamPdfRequestDto { PaperSize = "A4", VariantCount = 1, IncludeAnswerKey = true, QrEnabled = true },
            "http://localhost:4200/share/de-mau");

        Assert.Equal("application/zip", bundle.ContentType);
        using var zip = new ZipArchive(new MemoryStream(bundle.Content), ZipArchiveMode.Read);
        Assert.Equal(4, zip.Entries.Count); // Exam PDF + Answer Key PDF + OMR PDF + QR PNG

        List<string> afterOrder = exam.ExamQuestions.OrderBy(q => q.QuestionOrder).Select(q => q.Content).ToList();
        Assert.Equal(originalOrder, afterOrder);
    }

    [Fact]
    public void GenerateOmrKeyPdf_AndQrPosterPdf_AndVariantBalance_Work()
    {
        var generator = new ExamPdfGeneratorService();
        Exam exam = BuildSampleExam();

        ExportedFileResultDto omrKey = generator.GenerateAnswerSheetKeyPdf(exam, new ExportOmrKeyRequestDto { ExamId = 1, PaperSize = "A4" }, null);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(omrKey.Content, 0, 4));

        ExportedFileResultDto poster = generator.GenerateQrPosterPdf(exam.Title, "http://localhost:4200/share/de-mau", generator.GenerateQrPngBytes("http://localhost:4200/share/de-mau"));
        Assert.Equal("%PDF", Encoding.ASCII.GetString(poster.Content, 0, 4));

        List<VariantBalanceReportDto> balance = generator.BuildVariantBalanceReports(exam, new VariantPreviewRequestDto { VariantCount = 3, ShuffleQuestions = true, ShuffleOptions = true });
        Assert.Equal(3, balance.Count);
    }

    [Fact]
    public async Task CreateExamAsync_InvalidFolder_Throws422Br06()
    {
        var repo = new FakeExamAuthoringRepository { FolderOwned = false };
        var service = BuildService(repo);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.CreateExamAsync(10, new CreateExamRequestDto
        {
            Title = "Đề 15 phút",
            FolderId = 999,
            MaterialType = "MULTIPLE_CHOICE_EXAM",
            RawSourceText = "Câu 1: Test?\n*A. Đúng\nB. Sai"
        }));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task BulkDeleteQuestions_DeletingAllQuestions_Throws422Br07()
    {
        var repo = new FakeExamAuthoringRepository { StoredExam = BuildSampleExam(ownerId: 10) };
        var service = BuildService(repo);

        var ex = await Assert.ThrowsAsync<AppException>(() => service.BulkDeleteQuestionsAsync(
            10, 1, new BulkDeleteQuestionsRequestDto { QuestionIds = new List<long> { 1, 2 } }));

        Assert.Equal(422, ex.StatusCode);
    }

    [Fact]
    public async Task QualityCheck_DetectsDuplicateQuestionStem()
    {
        Exam exam = BuildSampleExam(ownerId: 10);
        exam.ExamQuestions.Last().Content = exam.ExamQuestions.First().Content;
        var repo = new FakeExamAuthoringRepository { StoredExam = exam };
        var service = BuildService(repo);

        ExamQualityCheckResponseDto report = await service.RunQualityCheckAsync(10, 1);

        Assert.False(report.IsReadyToPublish);
        Assert.Contains(report.Issues, i => i.Contains("trùng lặp"));
    }

    [Fact]
    public async Task ShareService_AnswerVisibilityNone_HidesHasAnswerKeyBr12_AndExportsCleanPdf()
    {
        var repo = new FakeExamAuthoringRepository
        {
            PublicExam = new VPublicLibraryExam
            {
                ExamId = 5,
                Title = "Đề không đáp án",
                ShareSlug = "de-khong-dap-an",
                AnswerVisibility = "NONE",
                HasAnswerKey = true,
                QuestionCount = 10,
                LecturerName = "TS. Nguyễn A",
                SubjectName = "Toán học"
            },
            PublicFullExam = BuildSampleExam(ownerId: 10)
        };

        var service = new ShareService(repo, new ExamPdfGeneratorService());
        ShareResolveResponseDto result = await service.ResolveSlugAsync("de-khong-dap-an");
        ExportedFileResultDto cleanPdf = await service.ExportPublicExamPdfAsync("de-khong-dap-an");

        Assert.Equal("EXAM", result.ResourceType);
        Assert.False(result.HasAnswerKey);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(cleanPdf.Content, 0, 4));
    }

    [Fact]
    public async Task PrintTemplateService_ExportOmr_SupportsShortExamCounts()
    {
        var repo = new FakeExamAuthoringRepository { StoredExam = BuildSampleExam(ownerId: 10) };
        var service = new PrintTemplateService(
            new FakeHeaderTemplateRepository(),
            new FakePrintLayoutPresetRepository(),
            repo,
            new ExamPdfGeneratorService());

        ExportedFileResultDto singleQ = await service.ExportAnswerSheetPdfAsync(10, new ExportAnswerSheetPdfRequestDto { QuestionCount = 1, PaperSize = "A4" });
        ExportedFileResultDto twoQ = await service.ExportAnswerSheetPdfAsync(10, new ExportAnswerSheetPdfRequestDto { QuestionCount = 2, PaperSize = "A4" });
        ExportedFileResultDto keyTwoQ = await service.ExportAnswerSheetKeyPdfAsync(10, new ExportOmrKeyRequestDto { ExamId = 1, PaperSize = "A4" });

        Assert.Equal("%PDF", Encoding.ASCII.GetString(singleQ.Content, 0, 4));
        Assert.Equal("phieu_to_omr_2cau_a4.pdf", twoQ.FileName);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(twoQ.Content, 0, 4));
        Assert.Equal("%PDF", Encoding.ASCII.GetString(keyTwoQ.Content, 0, 4));
    }

    private static ExamAuthoringService BuildService(FakeExamAuthoringRepository repo) => new(
        repo,
        new FakeHeaderTemplateRepository(),
        new FakePrintLayoutPresetRepository(),
        new ExamTextParserService(),
        new ExamPdfGeneratorService());

    private static Exam BuildSampleExam(long ownerId = 10) => new()
    {
        Id = 1,
        OwnerId = ownerId,
        FolderId = 2,
        Title = "Kiểm tra 15 phút Toán 10",
        MaterialType = "MULTIPLE_CHOICE_EXAM",
        DefaultPaperSize = "A4",
        Visibility = "PRIVATE",
        AnswerVisibility = "NONE",
        QuestionCount = 2,
        HasAnswerKey = true,
        ExamQuestions = new List<ExamQuestion>
        {
            new()
            {
                Id = 1, QuestionOrder = 1, QuestionType = "SINGLE_CHOICE", Content = "Câu hỏi thứ nhất",
                QuestionOptions = new List<QuestionOption>
                {
                    new() { Id = 11, OptionOrder = 1, OptionLabel = "A", Content = "Đáp án 1", IsCorrect = true },
                    new() { Id = 12, OptionOrder = 2, OptionLabel = "B", Content = "Đáp án 2", IsCorrect = false }
                }
            },
            new()
            {
                Id = 2, QuestionOrder = 2, QuestionType = "SINGLE_CHOICE", Content = "Câu hỏi thứ hai",
                QuestionOptions = new List<QuestionOption>
                {
                    new() { Id = 21, OptionOrder = 1, OptionLabel = "A", Content = "Phương án 1", IsCorrect = false },
                    new() { Id = 22, OptionOrder = 2, OptionLabel = "B", Content = "Phương án 2", IsCorrect = true }
                }
            }
        }
    };

    private sealed class FakeExamAuthoringRepository : IExamAuthoringRepository
    {
        public bool FolderOwned { get; set; } = true;
        public Exam? StoredExam { get; set; }
        public VPublicLibraryExam? PublicExam { get; set; }
        public Exam? PublicFullExam { get; set; }
        public ExamCollection? PublicCollection { get; set; }

        public Task<List<Folder>> GetFoldersByOwnerAsync(long ownerId, CancellationToken cancellationToken = default) => Task.FromResult(new List<Folder>());
        public Task<bool> FolderBelongsToOwnerAsync(long folderId, long ownerId, CancellationToken cancellationToken = default) => Task.FromResult(FolderOwned);
        public Task<Exam?> GetByIdWithQuestionsAsync(long examId, bool asNoTracking, CancellationToken cancellationToken = default) => Task.FromResult(StoredExam);
        public Task<List<Exam>> GetExamsByOwnerAsync(long ownerId, CancellationToken cancellationToken = default) => Task.FromResult(StoredExam is null ? new List<Exam>() : new List<Exam> { StoredExam });
        public Task<List<ExamCollection>> GetCollectionsByOwnerAsync(long ownerId, CancellationToken cancellationToken = default) => Task.FromResult(new List<ExamCollection>());
        public Task<Exam> CreateExamWithQuestionsAsync(Exam exam, CancellationToken cancellationToken = default) { exam.Id = 100; StoredExam = exam; return Task.FromResult(exam); }
        public Task<Exam> UpdateExamWithQuestionsAsync(Exam exam, List<ExamQuestion> newQuestions, CancellationToken cancellationToken = default) { exam.ExamQuestions = newQuestions; StoredExam = exam; return Task.FromResult(exam); }
        public Task UpdateExamMetadataAsync(Exam exam, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<ExamQuestion> AddQuestionAsync(Exam exam, ExamQuestion question, CancellationToken cancellationToken = default) => Task.FromResult(question);
        public Task<ExamQuestion> UpdateSingleQuestionAsync(Exam exam, ExamQuestion existing, List<QuestionOption> newOptions, CancellationToken cancellationToken = default) => Task.FromResult(existing);
        public Task DeleteQuestionsAndReindexAsync(Exam exam, List<long> questionIdsToDelete, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task ReorderQuestionsAsync(Exam exam, List<long> orderedQuestionIds, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<bool> ShareSlugExistsAsync(string slug, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task UpdateShareSettingsAsync(Exam exam, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<VPublicLibraryExam?> GetPublicLibraryExamBySlugAsync(string slug, CancellationToken cancellationToken = default) => Task.FromResult(PublicExam);
        public Task<Exam?> GetPublicExamWithQuestionsBySlugAsync(string slug, CancellationToken cancellationToken = default) => Task.FromResult(PublicFullExam);
        public Task<ExamCollection?> GetPublicCollectionBySlugAsync(string slug, CancellationToken cancellationToken = default) => Task.FromResult(PublicCollection);
    }

    private sealed class FakeHeaderTemplateRepository : IHeaderTemplateRepository
    {
        public Task<List<HeaderTemplate>> GetByOwnerAsync(long ownerId, string? q = null, CancellationToken cancellationToken = default) => Task.FromResult(new List<HeaderTemplate>());
        public Task<HeaderTemplate?> GetByIdAsync(long id, bool asNoTracking, CancellationToken cancellationToken = default) => Task.FromResult<HeaderTemplate?>(null);
        public Task<List<Exam>> GetExamsUsingTemplateAsync(long ownerId, long templateId, CancellationToken cancellationToken = default) => Task.FromResult(new List<Exam>());
        public Task<HeaderTemplate> SaveAsync(HeaderTemplate template, bool clearOtherDefaults, CancellationToken cancellationToken = default) => Task.FromResult(template);
        public Task DeleteAndUnlinkExamsAsync(HeaderTemplate template, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakePrintLayoutPresetRepository : IPrintLayoutPresetRepository
    {
        public Task<List<PrintLayoutPreset>> GetByOwnerAsync(long ownerId, string? q = null, string? paperSize = null, byte? columnCount = null, CancellationToken cancellationToken = default) => Task.FromResult(new List<PrintLayoutPreset>());
        public Task<PrintLayoutPreset?> GetByIdAsync(long id, bool asNoTracking, CancellationToken cancellationToken = default) => Task.FromResult<PrintLayoutPreset?>(null);
        public Task<List<Exam>> GetExamsUsingPresetAsync(long ownerId, long presetId, CancellationToken cancellationToken = default) => Task.FromResult(new List<Exam>());
        public Task<PrintLayoutPreset> SaveAsync(PrintLayoutPreset preset, bool clearOtherDefaults, CancellationToken cancellationToken = default) => Task.FromResult(preset);
        public Task DeleteAndUnlinkExamsAsync(PrintLayoutPreset preset, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
