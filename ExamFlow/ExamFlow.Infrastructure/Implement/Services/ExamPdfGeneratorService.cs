using System.IO.Compression;
using System.Text;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ExamFlow.Infrastructure.Implement.Services;

public class ExamPdfGeneratorService : IExamPdfGeneratorService
{
    private static readonly string[] OptionLabels = { "A", "B", "C", "D", "E", "F", "G", "H" };

    static ExamPdfGeneratorService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = true;
        QuestPDF.Settings.ThrowOnMissingFontFamilies = false;
    }

    public ExportedFileResultDto GenerateExamExport(
        Exam exam,
        HeaderTemplate? headerTemplate,
        PrintLayoutPreset? layoutPreset,
        ExportExamPdfRequestDto options,
        string? shareUrl)
    {
        List<ExamQuestion> sourceQuestions = exam.ExamQuestions.OrderBy(q => q.QuestionOrder).ToList();
        byte[]? qrBytes = options.QrEnabled && !string.IsNullOrWhiteSpace(shareUrl) ? GenerateQrPngBytes(shareUrl) : null;
        string safeBaseName = SanitizeFileName(exam.Title);

        if (options.VariantCount <= 1)
        {
            List<PreparedQuestion> prepared = PrepareVariantQuestions(sourceQuestions, options.ShuffleQuestions, options.ShuffleOptions, 101);
            byte[] pdfBytes = RenderExamVariantPdf(exam.Title, "101", prepared, headerTemplate, layoutPreset, options, qrBytes);
            return new ExportedFileResultDto { Content = pdfBytes, ContentType = "application/pdf", FileName = $"{safeBaseName}_ma_101.pdf" };
        }

        using var zipStream = new MemoryStream();
        using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            for (int v = 0; v < options.VariantCount; v++)
            {
                string variantCode = (101 + v).ToString();
                List<PreparedQuestion> prepared = PrepareVariantQuestions(sourceQuestions, options.ShuffleQuestions, options.ShuffleOptions, 101 + v * 37);
                byte[] pdfBytes = RenderExamVariantPdf(exam.Title, variantCode, prepared, headerTemplate, layoutPreset, options, qrBytes);
                WriteBytesEntry(archive, $"{safeBaseName}_ma_{variantCode}.pdf", pdfBytes);
            }
        }

        return new ExportedFileResultDto { Content = zipStream.ToArray(), ContentType = "application/zip", FileName = $"{safeBaseName}_{options.VariantCount}_ma_de.zip" };
    }

    public ExportedFileResultDto GenerateCleanPublicExamPdf(Exam exam)
    {
        var opts = new ExportExamPdfRequestDto
        {
            PaperSize = exam.DefaultPaperSize,
            ShuffleQuestions = false,
            ShuffleOptions = false,
            VariantCount = 1,
            IncludeAnswerKey = false,
            QrEnabled = false
        };

        return GenerateExamExport(exam, null, null, opts, null);
    }

    public ExportedFileResultDto GenerateAnswerKeyPdf(Exam exam, HeaderTemplate? headerTemplate)
    {
        List<PreparedQuestion> questions = PrepareVariantQuestions(exam.ExamQuestions.OrderBy(q => q.QuestionOrder).ToList(), false, false, 101);
        byte[] pdfBytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(15, Unit.Millimetre);
                page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(10.5f).FontColor(Colors.Black));

                page.Content().Column(col =>
                {
                    col.Spacing(8);
                    if (headerTemplate is not null)
                    {
                        string org = string.Join(" · ", new[] { headerTemplate.SchoolName, headerTemplate.DepartmentName }.Where(s => !string.IsNullOrWhiteSpace(s)));
                        if (org.Length > 0) col.Item().Text(org).FontSize(9.5f).SemiBold();
                    }

                    col.Item().BorderBottom(1).BorderColor(Colors.Black).PaddingBottom(4)
                        .Text($"BẢNG ĐÁP ÁN & LỜI GIẢI CHI TIẾT — {exam.Title}").FontSize(13).Bold();

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c => { c.ConstantColumn(52); c.ConstantColumn(76); c.RelativeColumn(); });
                        table.Header(h =>
                        {
                            h.Cell().BorderBottom(1).Padding(4).Text("Câu").Bold();
                            h.Cell().BorderBottom(1).Padding(4).Text("Đáp án").Bold();
                            h.Cell().BorderBottom(1).Padding(4).Text("Lời giải / Ghi chú").Bold();
                        });

                        for (int i = 0; i < questions.Count; i++)
                        {
                            PreparedQuestion q = questions[i];
                            string correct = string.Join(", ", q.Options.Where(o => o.IsCorrect).Select(o => o.Label));
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text($"Câu {i + 1}");
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(string.IsNullOrEmpty(correct) ? "—" : correct).SemiBold();
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(q.Explanation ?? string.Empty);
                        }
                    });
                });

                page.Footer().AlignCenter().Text("ExamFlow — Bảng đáp án giảng viên").FontSize(8.5f).FontColor(Colors.Grey.Darken1);
            });
        }).GeneratePdf();

        return new ExportedFileResultDto { Content = pdfBytes, ContentType = "application/pdf", FileName = $"{SanitizeFileName(exam.Title)}_dap_an.pdf" };
    }

    public ExportedFileResultDto GenerateMultiVariantKeyPdf(Exam exam, VariantPreviewRequestDto options)
    {
        List<VariantPreviewItemDto> variants = BuildVariantPreviews(exam, options);
        int questionCount = variants.FirstOrDefault()?.Questions.Count ?? 0;

        byte[] pdfBytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(14, Unit.Millimetre);
                page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(9.5f).FontColor(Colors.Black));

                page.Content().Column(col =>
                {
                    col.Spacing(8);
                    col.Item().BorderBottom(1).BorderColor(Colors.Black).PaddingBottom(4)
                        .Text($"BẢNG ĐÁP ÁN TỔNG HỢP ({variants.Count} MÃ ĐỀ) — {exam.Title}").FontSize(12.5f).Bold();

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(44);
                            foreach (var _ in variants) c.RelativeColumn();
                        });

                        table.Header(h =>
                        {
                            h.Cell().BorderBottom(1).Padding(3).Text("Câu").Bold();
                            foreach (VariantPreviewItemDto v in variants)
                                h.Cell().BorderBottom(1).Padding(3).Text($"Mã {v.VariantCode}").Bold().AlignCenter();
                        });

                        for (int i = 0; i < questionCount; i++)
                        {
                            int idx = i;
                            table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(3).Text($"{idx + 1}");
                            foreach (VariantPreviewItemDto v in variants)
                            {
                                string ans = idx < v.Questions.Count ? v.Questions[idx].CorrectLabels : "—";
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(3).Text(ans).AlignCenter();
                            }
                        }
                    });
                });
            });
        }).GeneratePdf();

        return new ExportedFileResultDto { Content = pdfBytes, ContentType = "application/pdf", FileName = $"{SanitizeFileName(exam.Title)}_bang_dap_an_{variants.Count}ma.pdf" };
    }

    public ExportedFileResultDto GenerateBundleZip(
        Exam exam,
        HeaderTemplate? headerTemplate,
        PrintLayoutPreset? layoutPreset,
        ExportExamPdfRequestDto options,
        string? shareUrl)
    {
        string safeBaseName = SanitizeFileName(exam.Title);
        using var zipStream = new MemoryStream();
        using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            ExportedFileResultDto examPdf = GenerateExamExport(exam, headerTemplate, layoutPreset, options, shareUrl);
            WriteBytesEntry(archive, examPdf.FileName, examPdf.Content);

            ExportedFileResultDto keyPdf = GenerateAnswerKeyPdf(exam, headerTemplate);
            WriteBytesEntry(archive, keyPdf.FileName, keyPdf.Content);

            ExportedFileResultDto omrPdf = GenerateAnswerSheetPdf(
                new ExportAnswerSheetPdfRequestDto { QuestionCount = Math.Max(1, exam.QuestionCount), PaperSize = options.PaperSize, ShowIdBoxes = true },
                headerTemplate);
            WriteBytesEntry(archive, omrPdf.FileName, omrPdf.Content);

            if (!string.IsNullOrWhiteSpace(shareUrl))
            {
                WriteBytesEntry(archive, $"qr_{safeBaseName}.png", GenerateQrPngBytes(shareUrl));
            }
        }

        return new ExportedFileResultDto { Content = zipStream.ToArray(), ContentType = "application/zip", FileName = $"{safeBaseName}_tron_bo_xuat_ban.zip" };
    }

    public ExportedFileResultDto GenerateAnswerSheetPdf(ExportAnswerSheetPdfRequestDto options, HeaderTemplate? headerTemplate)
    {
        return RenderOmrDocument(options.QuestionCount, options.PaperSize, options.ShowIdBoxes, headerTemplate, "PHIẾU TRẢ LỜI TRẮC NGHIỆM (OMR)", null, null);
    }

    public ExportedFileResultDto GenerateAnswerSheetKeyPdf(Exam exam, ExportOmrKeyRequestDto options, HeaderTemplate? headerTemplate)
    {
        var keyMap = exam.ExamQuestions
            .OrderBy(q => q.QuestionOrder)
            .ToDictionary(
                q => q.QuestionOrder,
                q => q.QuestionOptions.Where(o => o.IsCorrect).Select(o => o.OptionLabel.ToUpperInvariant()).ToHashSet());

        return RenderOmrDocument(
            Math.Max(1, exam.QuestionCount),
            options.PaperSize,
            options.ShowIdBoxes,
            headerTemplate,
            $"PHIẾU TÔ ĐÁP ÁN GỐC (KEY) — {exam.Title}",
            keyMap,
            $"omr_key_{SanitizeFileName(exam.Title)}.pdf");
    }

    public ExportedFileResultDto GenerateAnswerSheetBatchPdf(ExportOmrBatchRequestDto options, HeaderTemplate? headerTemplate)
    {
        PageSize pageSize = ResolvePageSize(options.PaperSize);
        byte[] pdfBytes = Document.Create(container =>
        {
            for (int v = 0; v < options.VariantCount; v++)
            {
                string code = (101 + v).ToString();
                container.Page(page => RenderOmrPage(page, pageSize, options.QuestionCount, options.PaperSize, options.ShowIdBoxes, headerTemplate, $"PHIẾU TRẢ LỜI TRẮC NGHIỆM — MÃ ĐỀ {code}", null));
            }
        }).GeneratePdf();

        return new ExportedFileResultDto { Content = pdfBytes, ContentType = "application/pdf", FileName = $"phieu_to_omr_{options.VariantCount}ma_{options.QuestionCount}cau.pdf" };
    }

    public ExportedFileResultDto GenerateLayoutSamplePreviewPdf(PrintLayoutPreset preset, HeaderTemplate? headerTemplate)
    {
        var sampleExam = new Exam
        {
            Title = $"Xem thử bố cục — {preset.Name}",
            DefaultPaperSize = preset.PaperSize,
            ExamQuestions = Enumerable.Range(1, 6).Select(i => new ExamQuestion
            {
                QuestionOrder = i,
                QuestionType = i == 6 ? "TEXT_ONLY" : "SINGLE_CHOICE",
                Content = i == 6 ? "Câu tự luận mẫu để kiểm tra số dòng trống làm bài theo preset." : $"Câu hỏi mẫu số {i} kiểm tra căn lề, cỡ chữ {preset.FontSize:0.#}pt và chia {preset.ColumnCount} cột.",
                QuestionOptions = i == 6 ? new List<QuestionOption>() : new List<QuestionOption>
                {
                    new() { OptionOrder = 1, OptionLabel = "A", Content = "Phương án mẫu A", IsCorrect = false },
                    new() { OptionOrder = 2, OptionLabel = "B", Content = "Phương án mẫu B", IsCorrect = true },
                    new() { OptionOrder = 3, OptionLabel = "C", Content = "Phương án mẫu C", IsCorrect = false },
                    new() { OptionOrder = 4, OptionLabel = "D", Content = "Phương án mẫu D", IsCorrect = false }
                }
            }).ToList()
        };

        return GenerateExamExport(sampleExam, headerTemplate, preset, new ExportExamPdfRequestDto { PaperSize = preset.PaperSize, VariantCount = 1, IncludeAnswerKey = false }, null);
    }

    public ExportedFileResultDto GenerateQrPosterPdf(string title, string shareUrl, byte[] qrBytes)
    {
        byte[] pdfBytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24, Unit.Millimetre);
                page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(12).FontColor(Colors.Black));

                page.Content().AlignCenter().AlignMiddle().Column(col =>
                {
                    col.Spacing(14);
                    col.Item().AlignCenter().Text("EXAMFLOW — QUÉT MÃ QR ĐỂ ÔN TẬP & ĐỐI CHIẾU ĐÁP ÁN").FontSize(13).Bold();
                    col.Item().AlignCenter().Text(title).FontSize(18).Bold();
                    col.Item().AlignCenter().Border(1.5f).BorderColor(Colors.Black).Padding(12).Width(240).Height(240).Image(qrBytes);
                    col.Item().AlignCenter().Text(shareUrl).FontSize(11).FontColor(Colors.Grey.Darken2);
                    col.Item().AlignCenter().Text("Mở camera điện thoại quét mã QR trên để truy cập nhanh bài kiểm tra.").FontSize(10.5f).Italic();
                });
            });
        }).GeneratePdf();

        return new ExportedFileResultDto { Content = pdfBytes, ContentType = "application/pdf", FileName = $"poster_qr_{SanitizeFileName(title)}.pdf" };
    }

    public List<VariantPreviewItemDto> BuildVariantPreviews(Exam exam, VariantPreviewRequestDto options)
    {
        List<ExamQuestion> source = exam.ExamQuestions.OrderBy(q => q.QuestionOrder).ToList();
        var list = new List<VariantPreviewItemDto>(options.VariantCount);

        for (int v = 0; v < options.VariantCount; v++)
        {
            string code = (101 + v).ToString();
            List<PreparedQuestion> prepared = PrepareVariantQuestions(source, options.ShuffleQuestions, options.ShuffleOptions, 101 + v * 37);

            list.Add(new VariantPreviewItemDto
            {
                VariantCode = code,
                Questions = prepared.Select((q, idx) => new VariantQuestionPreviewDto
                {
                    DisplayOrder = idx + 1,
                    OriginalOrder = q.OriginalOrder,
                    Content = q.Content,
                    CorrectLabels = string.Join(", ", q.Options.Where(o => o.IsCorrect).Select(o => o.Label)) is { Length: > 0 } s ? s : "—",
                    Options = q.Options.Select((o, oi) => new ParsedOptionDto
                    {
                        OptionOrder = (byte)(oi + 1),
                        OptionLabel = o.Label,
                        Content = o.Content,
                        IsCorrect = o.IsCorrect
                    }).ToList()
                }).ToList()
            });
        }

        return list;
    }

    public List<VariantBalanceReportDto> BuildVariantBalanceReports(Exam exam, VariantPreviewRequestDto options)
    {
        List<VariantPreviewItemDto> previews = BuildVariantPreviews(exam, options);
        var reports = new List<VariantBalanceReportDto>(previews.Count);

        foreach (VariantPreviewItemDto v in previews)
        {
            var counts = new Dictionary<string, int> { ["A"] = 0, ["B"] = 0, ["C"] = 0, ["D"] = 0 };
            int maxStreak = 0, streak = 0;
            string? prevLabel = null;

            foreach (VariantQuestionPreviewDto q in v.Questions)
            {
                List<string> correct = q.Options.Where(o => o.IsCorrect).Select(o => o.OptionLabel).ToList();
                foreach (string lbl in correct) counts[lbl] = counts.GetValueOrDefault(lbl) + 1;

                string? single = correct.Count == 1 ? correct[0] : null;
                if (single is not null && single == prevLabel) streak++;
                else streak = single is not null ? 1 : 0;

                prevLabel = single;
                if (streak > maxStreak) maxStreak = streak;
            }

            reports.Add(new VariantBalanceReportDto { VariantCode = v.VariantCode, LabelCounts = counts, MaxConsecutiveSameLabel = maxStreak });
        }

        return reports;
    }

    public byte[] GenerateQrPngBytes(string content)
    {
        using var generator = new QRCodeGenerator();
        using QRCodeData qrData = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        return new PngByteQRCode(qrData).GetGraphic(8);
    }

    private static ExportedFileResultDto RenderOmrDocument(
        int totalQuestions,
        string paperSizeName,
        bool showIdBoxes,
        HeaderTemplate? headerTemplate,
        string heading,
        Dictionary<int, HashSet<string>>? filledAnswers,
        string? customFileName)
    {
        PageSize pageSize = ResolvePageSize(paperSizeName);
        byte[] pdfBytes = Document.Create(container =>
        {
            container.Page(page => RenderOmrPage(page, pageSize, totalQuestions, paperSizeName, showIdBoxes, headerTemplate, heading, filledAnswers));
        }).GeneratePdf();

        return new ExportedFileResultDto
        {
            Content = pdfBytes,
            ContentType = "application/pdf",
            FileName = customFileName ?? $"phieu_to_omr_{totalQuestions}cau_{paperSizeName.ToLowerInvariant()}.pdf"
        };
    }

    private static void RenderOmrPage(
        PageDescriptor page,
        PageSize pageSize,
        int totalQuestions,
        string paperSizeName,
        bool showIdBoxes,
        HeaderTemplate? headerTemplate,
        string heading,
        Dictionary<int, HashSet<string>>? filledAnswers)
    {
        int columnCount = totalQuestions <= 1 ? 1 : totalQuestions <= 40 ? 2 : totalQuestions <= 90 ? 3 : 4;
        int rowsPerColumn = (int)Math.Ceiling(totalQuestions / (double)columnCount);

        page.Size(pageSize);
        page.Margin(14, Unit.Millimetre);
        page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(10).FontColor(Colors.Black));

        page.Content().Column(col =>
        {
            col.Spacing(8);
            col.Item().BorderBottom(1).BorderColor(Colors.Black).PaddingBottom(6).Row(row =>
            {
                row.RelativeItem().Column(left =>
                {
                    if (headerTemplate is not null)
                    {
                        string org = string.Join(" · ", new[] { headerTemplate.SchoolName, headerTemplate.DepartmentName }.Where(s => !string.IsNullOrWhiteSpace(s)));
                        if (org.Length > 0) left.Item().Text(org).FontSize(9).SemiBold();
                    }

                    left.Item().Text(heading).FontSize(13.5f).Bold();
                    left.Item().Text("Họ và tên: ..................................................  Lớp: .................  Môn: .........................").FontSize(9.5f);
                });

                if (showIdBoxes)
                {
                    row.ConstantItem(120).Border(1).BorderColor(Colors.Grey.Darken1).Padding(4).Column(box =>
                    {
                        box.Item().Text("SỐ BÁO DANH").FontSize(8).Bold().AlignCenter();
                        box.Item().PaddingTop(2).Text("[ ][ ][ ][ ][ ][ ]").FontSize(10).AlignCenter();
                        box.Item().PaddingTop(4).Text("MÃ ĐỀ").FontSize(8).Bold().AlignCenter();
                        box.Item().PaddingTop(2).Text("[ ][ ][ ]").FontSize(10).AlignCenter();
                    });
                }
            });

            col.Item().Text($"Tổng số câu: {totalQuestions}  |  Khổ giấy: {paperSizeName}").FontSize(8.5f).FontColor(Colors.Grey.Darken2);

            col.Item().Row(gridRow =>
            {
                gridRow.Spacing(8);
                for (int c = 0; c < columnCount; c++)
                {
                    int start = c * rowsPerColumn + 1;
                    if (start > totalQuestions) continue;
                    int end = Math.Min(totalQuestions, (c + 1) * rowsPerColumn);

                    gridRow.RelativeItem().Border(0.75f).BorderColor(Colors.Grey.Lighten1).Padding(5).Column(qCol =>
                    {
                        qCol.Spacing(3);
                        for (int qNum = start; qNum <= end; qNum++)
                        {
                            int currentNum = qNum;
                            HashSet<string>? filled = filledAnswers is not null && filledAnswers.TryGetValue(currentNum, out HashSet<string>? set) ? set : null;
                            qCol.Item().Row(itemRow =>
                            {
                                itemRow.ConstantItem(24).AlignMiddle().Text($"{currentNum:00}.").FontSize(9).SemiBold();
                                foreach (string opt in new[] { "A", "B", "C", "D" })
                                {
                                    bool isMarked = filled is not null && filled.Contains(opt);
                                    var cell = itemRow.AutoItem().PaddingRight(5).Width(16).Height(16).Border(0.75f).BorderColor(Colors.Black);
                                    if (isMarked) cell = cell.Background(Colors.Black);
                                    cell.AlignCenter().AlignMiddle().Text(opt).FontSize(8).FontColor(isMarked ? Colors.White : Colors.Black);
                                }
                            });
                        }
                    });
                }
            });
        });

        page.Footer().AlignCenter().Text("ExamFlow — Phiếu trả lời trắc nghiệm").FontSize(8).FontColor(Colors.Grey.Darken1);
    }

    private static byte[] RenderExamVariantPdf(
        string examTitle,
        string variantCode,
        List<PreparedQuestion> questions,
        HeaderTemplate? headerTemplate,
        PrintLayoutPreset? layoutPreset,
        ExportExamPdfRequestDto options,
        byte[]? qrBytes)
    {
        PageSize pageSize = ResolvePageSize(options.PaperSize);
        float fontSize = layoutPreset is not null ? (float)layoutPreset.FontSize : 11.5f;
        float marginTop = layoutPreset?.MarginTopMm ?? 15;
        float marginBottom = layoutPreset?.MarginBottomMm ?? 15;
        float marginLeft = layoutPreset?.MarginLeftMm ?? 15;
        float marginRight = layoutPreset?.MarginRightMm ?? 15;
        int columns = layoutPreset?.ColumnCount == 2 ? 2 : 1;
        short answerSpaceLines = layoutPreset?.AnswerSpaceLines ?? 0;

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(pageSize);
                page.MarginTop(marginTop, Unit.Millimetre);
                page.MarginBottom(marginBottom, Unit.Millimetre);
                page.MarginLeft(marginLeft, Unit.Millimetre);
                page.MarginRight(marginRight, Unit.Millimetre);
                page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(fontSize).FontColor(Colors.Black));

                page.Content().Column(col =>
                {
                    col.Spacing(8);
                    col.Item().BorderBottom(1).BorderColor(Colors.Black).PaddingBottom(6).Row(headerRow =>
                    {
                        headerRow.RelativeItem().Column(left =>
                        {
                            if (headerTemplate is not null)
                            {
                                string org = string.Join(" · ", new[] { headerTemplate.SchoolName, headerTemplate.DepartmentName }.Where(s => !string.IsNullOrWhiteSpace(s)));
                                if (org.Length > 0) left.Item().Text(org).FontSize(Math.Max(9, fontSize - 1.5f)).SemiBold();
                                if (!string.IsNullOrWhiteSpace(headerTemplate.SubjectLabel)) left.Item().Text(headerTemplate.SubjectLabel).FontSize(Math.Max(9, fontSize - 1)).Italic();
                            }

                            left.Item().PaddingTop(2).Text(examTitle).FontSize(fontSize + 2.5f).Bold();
                            bool showStudent = headerTemplate?.ShowStudentFields ?? true;
                            left.Item().PaddingTop(3).Text(showStudent
                                ? $"Họ và tên: ............................................  Lớp: ..............  Mã đề: {variantCode}"
                                : $"Mã đề: {variantCode}").FontSize(Math.Max(9, fontSize - 1));
                            if (!string.IsNullOrWhiteSpace(headerTemplate?.CustomNote))
                                left.Item().PaddingTop(2).Text(headerTemplate.CustomNote).FontSize(Math.Max(8.5f, fontSize - 2)).Italic();
                        });

                        if (qrBytes is not null)
                        {
                            headerRow.ConstantItem(62).AlignRight().Column(qrCol =>
                            {
                                qrCol.Item().Width(54).Height(54).Image(qrBytes);
                                qrCol.Item().Text($"MÃ {variantCode}").FontSize(7.5f).Bold().AlignCenter();
                            });
                        }
                    });

                    if (columns == 2)
                    {
                        int half = (int)Math.Ceiling(questions.Count / 2.0);
                        col.Item().Row(twoCol =>
                        {
                            twoCol.Spacing(14);
                            twoCol.RelativeItem().Column(c1 => RenderQuestionList(c1, questions.Take(half).ToList(), 1, answerSpaceLines, fontSize));
                            twoCol.RelativeItem().Column(c2 => RenderQuestionList(c2, questions.Skip(half).ToList(), half + 1, answerSpaceLines, fontSize));
                        });
                    }
                    else
                    {
                        col.Item().Column(singleCol => RenderQuestionList(singleCol, questions, 1, answerSpaceLines, fontSize));
                    }

                    if (options.IncludeAnswerKey && questions.Any(q => q.Options.Any(o => o.IsCorrect)))
                    {
                        col.Item().PageBreak();
                        col.Item().BorderBottom(1).BorderColor(Colors.Black).PaddingBottom(4)
                            .Text($"BẢNG ĐÁP ÁN — {examTitle} (MÃ ĐỀ {variantCode})").FontSize(fontSize + 1).Bold();

                        col.Item().PaddingTop(6).Table(table =>
                        {
                            table.ColumnsDefinition(c => { c.ConstantColumn(55); c.ConstantColumn(80); c.RelativeColumn(); });
                            table.Header(h =>
                            {
                                h.Cell().BorderBottom(1).Padding(4).Text("Câu").Bold();
                                h.Cell().BorderBottom(1).Padding(4).Text("Đáp án").Bold();
                                h.Cell().BorderBottom(1).Padding(4).Text("Lời giải").Bold();
                            });

                            for (int i = 0; i < questions.Count; i++)
                            {
                                PreparedQuestion q = questions[i];
                                string correct = string.Join(", ", q.Options.Where(o => o.IsCorrect).Select(o => o.Label));
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text($"Câu {i + 1}");
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(string.IsNullOrEmpty(correct) ? "—" : correct).SemiBold();
                                table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(q.Explanation ?? string.Empty);
                            }
                        });
                    }
                });

                page.Footer().Row(f =>
                {
                    f.RelativeItem().Text($"Mã đề {variantCode}").FontSize(8.5f).FontColor(Colors.Grey.Darken1);
                    f.RelativeItem().AlignRight().Text(t =>
                    {
                        t.DefaultTextStyle(s => s.FontSize(8.5f).FontColor(Colors.Grey.Darken1));
                        t.Span("Trang "); t.CurrentPageNumber(); t.Span(" / "); t.TotalPages();
                    });
                });
            });
        }).GeneratePdf();
    }

    private static void RenderQuestionList(ColumnDescriptor col, List<PreparedQuestion> questions, int startIndex, short answerSpaceLines, float fontSize)
    {
        col.Spacing(8);
        for (int i = 0; i < questions.Count; i++)
        {
            PreparedQuestion q = questions[i];
            int displayNumber = startIndex + i;
            col.Item().ShowEntire().Column(qBox =>
            {
                qBox.Spacing(2);
                qBox.Item().Text(text => { text.Span($"Câu {displayNumber}: ").Bold(); text.Span(q.Content); });

                if (q.Options.Count > 0)
                {
                    foreach (PreparedOption opt in q.Options)
                        qBox.Item().PaddingLeft(10).Text(t => { t.Span($"{opt.Label}. ").SemiBold(); t.Span(opt.Content); });
                }
                else if (answerSpaceLines > 0)
                {
                    for (int line = 0; line < answerSpaceLines; line++)
                        qBox.Item().PaddingTop(fontSize * 0.8f).LineHorizontal(0.5f).LineColor(Colors.Grey.Medium);
                }
            });
        }
    }

    private static List<PreparedQuestion> PrepareVariantQuestions(List<ExamQuestion> sourceQuestions, bool shuffleQuestions, bool shuffleOptions, int seed)
    {
        var rng = new Random(seed);
        List<PreparedQuestion> list = sourceQuestions.Select(q => new PreparedQuestion
        {
            OriginalOrder = q.QuestionOrder,
            Content = q.Content,
            Explanation = q.Explanation,
            Options = q.QuestionOptions.OrderBy(o => o.OptionOrder).Select(o => new PreparedOption
            {
                Label = o.OptionLabel,
                Content = o.Content,
                IsCorrect = o.IsCorrect
            }).ToList()
        }).ToList();

        if (shuffleQuestions && list.Count > 1) FisherYatesShuffle(list, rng);
        if (shuffleOptions)
        {
            foreach (PreparedQuestion q in list)
            {
                if (q.Options.Count > 1)
                {
                    FisherYatesShuffle(q.Options, rng);
                    for (int i = 0; i < q.Options.Count; i++)
                        q.Options[i].Label = i < OptionLabels.Length ? OptionLabels[i] : ((char)('A' + i)).ToString();
                }
            }
        }

        return list;
    }

    private static void FisherYatesShuffle<T>(IList<T> items, Random rng)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }

    private static void WriteBytesEntry(ZipArchive archive, string entryName, byte[] data)
    {
        ZipArchiveEntry entry = archive.CreateEntry(entryName, CompressionLevel.Fastest);
        using Stream s = entry.Open();
        s.Write(data, 0, data.Length);
    }

    private static PageSize ResolvePageSize(string paperSize) => paperSize.ToUpperInvariant() switch
    {
        "A5" => PageSizes.A5,
        "B5" => PageSizes.B5,
        "LETTER" => PageSizes.Letter,
        _ => PageSizes.A4
    };

    private static string SanitizeFileName(string title)
    {
        string normalized = title.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char c in normalized)
        {
            if (c == 'đ' || c == 'Đ') { sb.Append('d'); continue; }
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                sb.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '_');
        }

        string result = sb.ToString().Trim('_');
        return string.IsNullOrEmpty(result) ? "examflow_de_thi" : result[..Math.Min(48, result.Length)];
    }

    private sealed class PreparedQuestion
    {
        public int OriginalOrder { get; set; }
        public string Content { get; set; } = string.Empty;
        public string? Explanation { get; set; }
        public List<PreparedOption> Options { get; set; } = new();
    }

    private sealed class PreparedOption
    {
        public string Label { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
    }
}
