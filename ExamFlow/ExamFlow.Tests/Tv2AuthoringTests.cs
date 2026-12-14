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
    public async Task ExtractTextFromFileAsync_Docx_ExtractsVietnameseParagraphs()
    {
        var parser = new ExamTextParserService();
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            ZipArchiveEntry entry = zip.CreateEntry("word/document.xml");
            await using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
            await writer.WriteAsync("""
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
                  <w:body>
                    <w:p><w:r><w:t>Câu 1: 2 + 2 bằng mấy?</w:t></w:r></w:p>
                    <w:p><w:r><w:t>A. 3</w:t></w:r></w:p>
                    <w:p><w:r><w:t>*B. 4</w:t></w:r></w:p>
                  </w:body>
                </w:document>
                """);
        }

        ms.Position = 0;
        string extracted = await parser.ExtractTextFromFileAsync(ms, "de_toan.docx");
        ParsePreviewResponseDto parsed = parser.ParseRawText(extracted);

        Assert.True(parsed.IsValid);
        Assert.Single(parsed.Questions);
        Assert.Equal("2 + 2 bằng mấy?", parsed.Questions[0].Content);
        Assert.True(parsed.Questions[0].Options[1].IsCorrect);
    }

    [Fact]
    public void GenerateExamExport_MultiVariantShuffle_DoesNotMutateOriginalExam()
    {
        var generator = new ExamPdfGeneratorService();
        Exam exam = BuildSampleExam();
        List<string> originalOrder = exam.ExamQuestions.OrderBy(q => q.QuestionOrder).Select(q => q.Content).ToList();

        ExportedFileResultDto singlePdf = generator.GenerateExamExport(
            exam,
            headerTemplate: null,
            layoutPreset: null,
            new ExportExamPdfRequestDto
            {
                PaperSize = "A4",
                ShuffleQuestions = true,
                ShuffleOptions = true,
                VariantCount = 1,
                IncludeAnswerKey = true,
                QrEnabled = true
            },
            "http://localhost:4200/share/de-mau");

        Assert.Equal("application/pdf", singlePdf.ContentType);
        Assert.True(singlePdf.Content.Length > 500);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(singlePdf.Content, 0, 4));

        ExportedFileResultDto zipResult = generator.GenerateExamExport(
            exam,
            headerTemplate: null,
            layoutPreset: new PrintLayoutPreset { PaperSize = "A5", ColumnCount = 2, FontSize = 10.5m, MarginTopMm = 12, MarginBottomMm = 12, MarginLeftMm = 12, MarginRightMm = 12 },
            new ExportExamPdfRequestDto
            {
                PaperSize = "A5",
                ShuffleQuestions = true,
                ShuffleOptions = true,
                VariantCount = 3,
                IncludeAnswerKey = true,
                QrEnabled = false
            },
            null);

        Assert.Equal("application/zip", zipResult.ContentType);
        using var zip = new ZipArchive(new MemoryStream(zipResult.Content), ZipArchiveMode.Read);
        Assert.Equal(3, zip.Entries.Count);

        // BR-08: Thứ tự câu hỏi gốc trong entity tuyệt đối không bị thay đổi.
        List<string> afterOrder = exam.ExamQuestions.OrderBy(q => q.QuestionOrder).Select(q => q.Content).ToList();
        Assert.Equal(originalOrder, afterOrder);
    }

    [Fact]
    public void GenerateAnswerSheetPdf_ProducesValidPdf()
    {
        var generator = new ExamPdfGeneratorService();
        ExportedFileResultDto omr = generator.GenerateAnswerSheetPdf(
            new ExportAnswerSheetPdfRequestDto { QuestionCount = 50, PaperSize = "A4", ShowIdBoxes = true },
            new HeaderTemplate { Name = "Mẫu chuẩn", SchoolName = "ĐH FPT", DepartmentName = "SE" });

        Assert.Equal("application/pdf", omr.ContentType);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(omr.Content, 0, 4));
    }

    [Fact]
    public async Task CreateExamAsync_InvalidFolder_Throws422Br06()
    {
        var repo = new FakeExamAuthoringRepository { FolderOwned = false };
        var service = new ExamAuthoringService(
            repo,
            new FakeHeaderTemplateRepository(),
            new FakePrintLayoutPresetRepository(),
            new ExamTextParserService(),
            new ExamPdfGeneratorService());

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
    public async Task UpdateExamAsync_DifferentOwner_Throws403Br03()
    {
        var repo = new FakeExamAuthoringRepository { StoredExam = BuildSampleExam(ownerId: 10) };
        var service = new ExamAuthoringService(
            repo,
            new FakeHeaderTemplateRepository(),
            new FakePrintLayoutPresetRepository(),
            new ExamTextParserService(),
            new ExamPdfGeneratorService());

        var ex = await Assert.ThrowsAsync<AppException>(() => service.UpdateExamAsync(99, 1, new UpdateExamRequestDto
        {
            Title = "Sửa trái phép",
            FolderId = 1,
            RawSourceText = "Câu 1: Test?\n*A. Đúng\nB. Sai"
        }));

        Assert.Equal(403, ex.StatusCode);
    }

    [Fact]
    public async Task ShareService_AnswerVisibilityNone_HidesHasAnswerKeyBr12()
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
            }
        };

        var service = new ShareService(repo);
        ShareResolveResponseDto result = await service.ResolveSlugAsync("de-khong-dap-an");

        Assert.Equal("EXAM", result.ResourceType);
        Assert.Equal("NONE", result.AnswerVisibility);
        Assert.False(result.HasAnswerKey);
    }

    private static Exam BuildSampleExam(long ownerId = 10)
    {
        return new Exam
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
                    Id = 1,
                    QuestionOrder = 1,
                    QuestionType = "SINGLE_CHOICE",
                    Content = "Câu hỏi thứ nhất",
                    QuestionOptions = new List<QuestionOption>
                    {
                        new() { OptionOrder = 1, OptionLabel = "A", Content = "Đáp án 1", IsCorrect = true },
                        new() { OptionOrder = 2, OptionLabel = "B", Content = "Đáp án 2", IsCorrect = false }
                    }
                },
                new()
                {
                    Id = 2,
                    QuestionOrder = 2,
                    QuestionType = "SINGLE_CHOICE",
                    Content = "Câu hỏi thứ hai",
                    QuestionOptions = new List<QuestionOption>
                    {
                        new() { OptionOrder = 1, OptionLabel = "A", Content = "Phương án 1", IsCorrect = false },
                        new() { OptionOrder = 2, OptionLabel = "B", Content = "Phương án 2", IsCorrect = true }
                    }
                }
            }
        };
    }

    private sealed class FakeExamAuthoringRepository : IExamAuthoringRepository
    {
        public bool FolderOwned { get; set; } = true;
        public Exam? StoredExam { get; set; }
        public VPublicLibraryExam? PublicExam { get; set; }
        public ExamCollection? PublicCollection { get; set; }

        public Task<List<Folder>> GetFoldersByOwnerAsync(long ownerId, CancellationToken cancellationToken = default)
            => Task.FromResult(new List<Folder>());

        public Task<bool> FolderBelongsToOwnerAsync(long folderId, long ownerId, CancellationToken cancellationToken = default)
            => Task.FromResult(FolderOwned);

        public Task<Exam?> GetByIdWithQuestionsAsync(long examId, bool asNoTracking, CancellationToken cancellationToken = default)
            => Task.FromResult(StoredExam);

        public Task<Exam> CreateExamWithQuestionsAsync(Exam exam, CancellationToken cancellationToken = default)
        {
            exam.Id = 100;
            StoredExam = exam;
            return Task.FromResult(exam);
        }

        public Task<Exam> UpdateExamWithQuestionsAsync(Exam exam, List<ExamQuestion> newQuestions, CancellationToken cancellationToken = default)
        {
            exam.ExamQuestions = newQuestions;
            StoredExam = exam;
            return Task.FromResult(exam);
        }

        public Task<bool> ShareSlugExistsAsync(string slug, CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public Task UpdateShareSettingsAsync(Exam exam, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<VPublicLibraryExam?> GetPublicLibraryExamBySlugAsync(string slug, CancellationToken cancellationToken = default)
            => Task.FromResult(PublicExam);

        public Task<ExamCollection?> GetPublicCollectionBySlugAsync(string slug, CancellationToken cancellationToken = default)
            => Task.FromResult(PublicCollection);
    }

    private sealed class FakeHeaderTemplateRepository : IHeaderTemplateRepository
    {
        public Task<List<HeaderTemplate>> GetByOwnerAsync(long ownerId, CancellationToken cancellationToken = default) => Task.FromResult(new List<HeaderTemplate>());
        public Task<HeaderTemplate?> GetByIdAsync(long id, bool asNoTracking, CancellationToken cancellationToken = default) => Task.FromResult<HeaderTemplate?>(null);
        public Task<HeaderTemplate> SaveAsync(HeaderTemplate template, bool clearOtherDefaults, CancellationToken cancellationToken = default) => Task.FromResult(template);
        public Task DeleteAndUnlinkExamsAsync(HeaderTemplate template, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakePrintLayoutPresetRepository : IPrintLayoutPresetRepository
    {
        public Task<List<PrintLayoutPreset>> GetByOwnerAsync(long ownerId, CancellationToken cancellationToken = default) => Task.FromResult(new List<PrintLayoutPreset>());
        public Task<PrintLayoutPreset?> GetByIdAsync(long id, bool asNoTracking, CancellationToken cancellationToken = default) => Task.FromResult<PrintLayoutPreset?>(null);
        public Task<PrintLayoutPreset> SaveAsync(PrintLayoutPreset preset, bool clearOtherDefaults, CancellationToken cancellationToken = default) => Task.FromResult(preset);
        public Task DeleteAndUnlinkExamsAsync(PrintLayoutPreset preset, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
