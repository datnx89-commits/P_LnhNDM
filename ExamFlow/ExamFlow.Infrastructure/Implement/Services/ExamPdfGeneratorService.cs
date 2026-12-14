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
        List<ExamQuestion> sourceQuestions = exam.ExamQuestions
            .OrderBy(q => q.QuestionOrder)
            .ToList();

        byte[]? qrBytes = options.QrEnabled && !string.IsNullOrWhiteSpace(shareUrl)
            ? GenerateQrPngBytes(shareUrl)
            : null;

        string safeBaseName = SanitizeFileName(exam.Title);

        if (options.VariantCount <= 1)
        {
            string variantCode = "101";
            List<PreparedQuestion> prepared = PrepareVariantQuestions(
                sourceQuestions,
                options.ShuffleQuestions,
                options.ShuffleOptions,
                seed: 101);

            byte[] pdfBytes = RenderExamVariantPdf(
                exam.Title,
                variantCode,
                prepared,
                headerTemplate,
                layoutPreset,
                options,
                qrBytes);

            return new ExportedFileResultDto
            {
                Content = pdfBytes,
                ContentType = "application/pdf",
                FileName = $"{safeBaseName}_ma_{variantCode}.pdf"
            };
        }

        using var zipStream = new MemoryStream();
        using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            for (int v = 0; v < options.VariantCount; v++)
            {
                string variantCode = (101 + v).ToString();
                List<PreparedQuestion> prepared = PrepareVariantQuestions(
                    sourceQuestions,
                    options.ShuffleQuestions,
                    options.ShuffleOptions,
                    seed: 101 + v * 37);

                byte[] pdfBytes = RenderExamVariantPdf(
                    exam.Title,
                    variantCode,
                    prepared,
                    headerTemplate,
                    layoutPreset,
                    options,
                    qrBytes);

                ZipArchiveEntry entry = archive.CreateEntry($"{safeBaseName}_ma_{variantCode}.pdf", CompressionLevel.Fastest);
                using Stream entryStream = entry.Open();
                entryStream.Write(pdfBytes, 0, pdfBytes.Length);
            }
        }

        return new ExportedFileResultDto
        {
            Content = zipStream.ToArray(),
            ContentType = "application/zip",
            FileName = $"{safeBaseName}_{options.VariantCount}_ma_de.zip"
        };
    }

    public ExportedFileResultDto GenerateAnswerSheetPdf(
        ExportAnswerSheetPdfRequestDto options,
        HeaderTemplate? headerTemplate)
    {
        PageSize pageSize = ResolvePageSize(options.PaperSize);
        int totalQuestions = options.QuestionCount;
        int columnCount = totalQuestions <= 40 ? 2 : totalQuestions <= 90 ? 3 : 4;
        int rowsPerColumn = (int)Math.Ceiling(totalQuestions / (double)columnCount);

        byte[] pdfBytes = Document.Create(container =>
        {
            container.Page(page =>
            {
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
                                string org = string.Join(" · ", new[] { headerTemplate.SchoolName, headerTemplate.DepartmentName }
                                    .Where(s => !string.IsNullOrWhiteSpace(s)));
                                if (org.Length > 0)
                                {
                                    left.Item().Text(org).FontSize(9).SemiBold();
                                }
                            }

                            left.Item().Text("PHIẾU TRẢ LỜI TRẮC NGHIỆM (OMR)").FontSize(14).Bold();
                            left.Item().Text("Họ và tên: ..................................................  Lớp: .................  Môn: .........................").FontSize(9.5f);
                        });

                        if (options.ShowIdBoxes)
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

                    col.Item().Text($"Tổng số câu: {totalQuestions}  |  Khổ giấy: {options.PaperSize}  |  Tô kín 1 ô tròn cho mỗi câu.").FontSize(8.5f).FontColor(Colors.Grey.Darken2);

                    col.Item().Row(gridRow =>
                    {
                        gridRow.Spacing(8);
                        for (int c = 0; c < columnCount; c++)
                        {
                            int start = c * rowsPerColumn + 1;
                            int end = Math.Min(totalQuestions, (c + 1) * rowsPerColumn);

                            gridRow.RelativeItem().Border(0.75f).BorderColor(Colors.Grey.Lighten1).Padding(5).Column(qCol =>
                            {
                                qCol.Spacing(3);
                                for (int qNum = start; qNum <= end; qNum++)
                                {
                                    int currentNum = qNum;
                                    qCol.Item().Row(itemRow =>
                                    {
                                        itemRow.ConstantItem(24).AlignMiddle().Text($"{currentNum:00}.").FontSize(9).SemiBold();
                                        foreach (string opt in new[] { "A", "B", "C", "D" })
                                        {
                                            itemRow.AutoItem().PaddingRight(5).Width(16).Height(16)
                                                .Border(0.75f).BorderColor(Colors.Black)
                                                .AlignCenter().AlignMiddle()
                                                .Text(opt).FontSize(8);
                                        }
                                    });
                                }
                            });
                        }
                    });
                });

                page.Footer().AlignCenter().Text("ExamFlow — Phiếu trả lời trắc nghiệm").FontSize(8).FontColor(Colors.Grey.Darken1);
            });
        }).GeneratePdf();

        return new ExportedFileResultDto
        {
            Content = pdfBytes,
            ContentType = "application/pdf",
            FileName = $"phieu_to_omr_{totalQuestions}cau_{options.PaperSize.ToLowerInvariant()}.pdf"
        };
    }

    public byte[] GenerateQrPngBytes(string content)
    {
        using var generator = new QRCodeGenerator();
        using QRCodeData qrData = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
        var pngQr = new PngByteQRCode(qrData);
        return pngQr.GetGraphic(8);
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
                                string org = string.Join(" · ", new[] { headerTemplate.SchoolName, headerTemplate.DepartmentName }
                                    .Where(s => !string.IsNullOrWhiteSpace(s)));
                                if (org.Length > 0)
                                {
                                    left.Item().Text(org).FontSize(Math.Max(9, fontSize - 1.5f)).SemiBold();
                                }

                                if (!string.IsNullOrWhiteSpace(headerTemplate.SubjectLabel))
                                {
                                    left.Item().Text(headerTemplate.SubjectLabel).FontSize(Math.Max(9, fontSize - 1)).Italic();
                                }
                            }

                            left.Item().PaddingTop(2).Text(examTitle).FontSize(fontSize + 2.5f).Bold();

                            bool showStudent = headerTemplate?.ShowStudentFields ?? true;
                            if (showStudent)
                            {
                                left.Item().PaddingTop(3)
                                    .Text($"Họ và tên: ............................................  Lớp: ..............  Mã đề: {variantCode}")
                                    .FontSize(Math.Max(9, fontSize - 1));
                            }
                            else
                            {
                                left.Item().PaddingTop(2).Text($"Mã đề: {variantCode}").FontSize(Math.Max(9, fontSize - 1)).SemiBold();
                            }

                            if (!string.IsNullOrWhiteSpace(headerTemplate?.CustomNote))
                            {
                                left.Item().PaddingTop(2).Text(headerTemplate.CustomNote).FontSize(Math.Max(8.5f, fontSize - 2)).Italic();
                            }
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
                        List<PreparedQuestion> leftList = questions.Take(half).ToList();
                        List<PreparedQuestion> rightList = questions.Skip(half).ToList();

                        col.Item().Row(twoCol =>
                        {
                            twoCol.Spacing(14);
                            twoCol.RelativeItem().Column(c1 => RenderQuestionList(c1, leftList, 1, answerSpaceLines, fontSize));
                            twoCol.RelativeItem().Column(c2 => RenderQuestionList(c2, rightList, half + 1, answerSpaceLines, fontSize));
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
                            .Text($"BẢNG ĐÁP ÁN — {examTitle} (MÃ ĐỀ {variantCode})")
                            .FontSize(fontSize + 1).Bold();

                        col.Item().PaddingTop(6).Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.ConstantColumn(55);
                                cols.ConstantColumn(80);
                                cols.RelativeColumn();
                            });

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
                        t.Span("Trang ");
                        t.CurrentPageNumber();
                        t.Span(" / ");
                        t.TotalPages();
                    });
                });
            });
        }).GeneratePdf();
    }

    private static void RenderQuestionList(
        ColumnDescriptor col,
        List<PreparedQuestion> questions,
        int startIndex,
        short answerSpaceLines,
        float fontSize)
    {
        col.Spacing(8);
        for (int i = 0; i < questions.Count; i++)
        {
            PreparedQuestion q = questions[i];
            int displayNumber = startIndex + i;

            col.Item().ShowEntire().Column(qBox =>
            {
                qBox.Spacing(2);
                qBox.Item().Text(text =>
                {
                    text.Span($"Câu {displayNumber}: ").Bold();
                    text.Span(q.Content);
                });

                if (q.Options.Count > 0)
                {
                    foreach (PreparedOption opt in q.Options)
                    {
                        qBox.Item().PaddingLeft(10).Text(t =>
                        {
                            t.Span($"{opt.Label}. ").SemiBold();
                            t.Span(opt.Content);
                        });
                    }
                }
                else if (answerSpaceLines > 0)
                {
                    for (int line = 0; line < answerSpaceLines; line++)
                    {
                        qBox.Item().PaddingTop(fontSize * 0.8f).LineHorizontal(0.5f).LineColor(Colors.Grey.Medium);
                    }
                }
            });
        }
    }

    // BR-08: Tạo bản sao danh sách câu hỏi/đáp án trong RAM để trộn, tuyệt đối không sửa entity gốc.
    private static List<PreparedQuestion> PrepareVariantQuestions(
        List<ExamQuestion> sourceQuestions,
        bool shuffleQuestions,
        bool shuffleOptions,
        int seed)
    {
        var rng = new Random(seed);
        List<PreparedQuestion> list = sourceQuestions.Select(q => new PreparedQuestion
        {
            Content = q.Content,
            Explanation = q.Explanation,
            Options = q.QuestionOptions
                .OrderBy(o => o.OptionOrder)
                .Select(o => new PreparedOption
                {
                    Label = o.OptionLabel,
                    Content = o.Content,
                    IsCorrect = o.IsCorrect
                })
                .ToList()
        }).ToList();

        if (shuffleQuestions && list.Count > 1)
        {
            FisherYatesShuffle(list, rng);
        }

        if (shuffleOptions)
        {
            foreach (PreparedQuestion q in list)
            {
                if (q.Options.Count > 1)
                {
                    FisherYatesShuffle(q.Options, rng);
                    for (int i = 0; i < q.Options.Count; i++)
                    {
                        q.Options[i].Label = i < OptionLabels.Length ? OptionLabels[i] : ((char)('A' + i)).ToString();
                    }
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
            if (c == 'đ' || c == 'Đ')
            {
                sb.Append('d');
                continue;
            }

            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '_');
            }
        }

        string result = sb.ToString().Trim('_');
        return string.IsNullOrEmpty(result) ? "examflow_de_thi" : result[..Math.Min(48, result.Length)];
    }

    private sealed class PreparedQuestion
    {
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
