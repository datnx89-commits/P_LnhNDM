using System.IO.Compression;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IServices;
using ExamFlow.Domain.Entities;

namespace ExamFlow.Infrastructure.Implement.Services;

public partial class ExamTextParserService : IExamTextParserService
{
    private static readonly XNamespace WordNs = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

    public ParsePreviewResponseDto ParseRawText(string rawSourceText)
    {
        var response = new ParsePreviewResponseDto();
        if (string.IsNullOrWhiteSpace(rawSourceText))
        {
            response.Warnings.Add("Đề kiểm tra phải có tối thiểu 1 câu hỏi (BR-07).");
            return response;
        }

        List<string> blocks = SplitIntoQuestionBlocks(rawSourceText);
        int order = 1;

        foreach (string block in blocks)
        {
            List<string> lines = block.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
            if (lines.Count == 0) continue;

            var stemLines = new List<string>();
            var options = new List<ParsedOptionDto>();
            string? explanation = null;

            foreach (string line in lines)
            {
                Match expMatch = ExplanationRegex().Match(line);
                if (expMatch.Success)
                {
                    explanation = expMatch.Groups[1].Value.Trim();
                    continue;
                }

                Match optMatch = OptionRegex().Match(line);
                if (optMatch.Success)
                {
                    options.Add(new ParsedOptionDto
                    {
                        OptionOrder = (byte)(options.Count + 1),
                        OptionLabel = optMatch.Groups[2].Value.ToUpperInvariant(),
                        Content = optMatch.Groups[3].Value.Trim(),
                        IsCorrect = optMatch.Groups[1].Success
                    });
                    continue;
                }

                string cleanedStem = QuestionPrefixRegex().Replace(line, string.Empty).Trim();
                if (cleanedStem.Length > 0) stemLines.Add(cleanedStem);
            }

            bool hasQuestionPrefix = QuestionPrefixRegex().IsMatch(lines[0]);
            string stem = string.Join(" ", stemLines).Trim();
            if (stem.Length == 0) response.Warnings.Add($"Câu {order}: Thiếu nội dung câu hỏi.");
            if (!hasQuestionPrefix && options.Count < 2)
                response.Warnings.Add($"Câu {order}: Chưa đúng cú pháp câu hỏi (cần bắt đầu bằng 'Câu {order}:' hoặc có từ 2 phương án A., B.).");

            int correctCount = options.Count(o => o.IsCorrect);
            if (options.Count == 1) response.Warnings.Add($"Câu {order}: Câu trắc nghiệm phải có ít nhất 2 phương án lựa chọn (BR-07).");
            if (options.Count >= 2 && correctCount == options.Count)
                response.Warnings.Add($"Câu {order}: Không được chọn tất cả phương án đều là đáp án đúng.");
            if (options.Any(o => string.IsNullOrWhiteSpace(o.Content))) response.Warnings.Add($"Câu {order}: Có phương án bị trống nội dung.");
            if (options.Select(o => o.OptionLabel).Distinct(StringComparer.OrdinalIgnoreCase).Count() != options.Count)
                response.Warnings.Add($"Câu {order}: Có nhãn phương án (A/B/C/D) bị trùng lặp.");

            string questionType = options.Count == 0
                ? "TEXT_ONLY"
                : correctCount > 1 ? "MULTIPLE_CHOICE" : "SINGLE_CHOICE";

            response.Questions.Add(new ParsedQuestionDto
            {
                QuestionOrder = order,
                QuestionType = questionType,
                Content = stem,
                Explanation = string.IsNullOrWhiteSpace(explanation) ? null : explanation,
                Options = options
            });

            order++;
        }

        response.QuestionCount = response.Questions.Count;
        response.HasAnswerKey = response.Questions.Any(q => q.Options.Any(o => o.IsCorrect));
        if (response.QuestionCount == 0) response.Warnings.Add("Đề kiểm tra phải có tối thiểu 1 câu hỏi (BR-07).");
        response.IsValid = response.QuestionCount >= 1 && response.Warnings.Count == 0;
        return response;
    }

    public NormalizeTextResponseDto NormalizeRawText(string rawSourceText)
    {
        ParsePreviewResponseDto parsed = ParseRawText(rawSourceText);
        var changes = new List<string>();
        var sb = new StringBuilder();

        for (int i = 0; i < parsed.Questions.Count; i++)
        {
            ParsedQuestionDto q = parsed.Questions[i];
            if (i > 0) sb.AppendLine();
            sb.AppendLine($"Câu {i + 1}: {q.Content}");

            for (int j = 0; j < q.Options.Count; j++)
            {
                ParsedOptionDto opt = q.Options[j];
                string expectedLabel = ((char)('A' + j)).ToString();
                if (!string.Equals(opt.OptionLabel, expectedLabel, StringComparison.Ordinal))
                {
                    changes.Add($"Câu {i + 1}: chuẩn hóa nhãn {opt.OptionLabel} → {expectedLabel}");
                }

                string star = opt.IsCorrect ? "*" : string.Empty;
                sb.AppendLine($"{star}{expectedLabel}. {opt.Content}");
            }

            if (!string.IsNullOrWhiteSpace(q.Explanation))
            {
                sb.AppendLine($"Giải thích: {q.Explanation}");
            }
        }

        if (changes.Count == 0 && parsed.QuestionCount > 0)
        {
            changes.Add("Đã chuẩn hóa đánh số Câu 1..N, khoảng trắng và dấu ngắt dòng chuẩn.");
        }

        return new NormalizeTextResponseDto
        {
            NormalizedText = sb.ToString().TrimEnd(),
            QuestionCount = parsed.QuestionCount,
            ChangesApplied = changes
        };
    }

    public string SerializeQuestionsToRawText(IEnumerable<ExamQuestion> questions)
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
                string star = opt.IsCorrect ? "*" : string.Empty;
                sb.AppendLine($"{star}{opt.OptionLabel}. {opt.Content}");
            }

            if (!string.IsNullOrWhiteSpace(q.Explanation))
            {
                sb.AppendLine($"Giải thích: {q.Explanation}");
            }
        }

        return sb.ToString().TrimEnd();
    }

    public async Task<string> ExtractTextFromFileAsync(Stream fileStream, string fileName, CancellationToken cancellationToken = default)
    {
        string ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (ext == ".txt")
        {
            using var reader = new StreamReader(fileStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            return await reader.ReadToEndAsync(cancellationToken);
        }

        if (ext == ".docx") return ExtractDocxText(fileStream);
        throw new AppException(400, "Chỉ hỗ trợ nhập file định dạng .docx hoặc .txt.");
    }

    public byte[] BuildDocxBytesFromText(string title, string textContent)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteZipEntry(zip, "[Content_Types].xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>" +
                "</Types>");

            WriteZipEntry(zip, "_rels/.rels",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/>" +
                "</Relationships>");

            var bodySb = new StringBuilder();
            string[] lines = textContent.Replace("\r\n", "\n").Split('\n');
            foreach (string line in lines)
            {
                string escaped = SecurityElement.Escape(line) ?? string.Empty;
                bodySb.Append($"<w:p><w:r><w:t xml:space=\"preserve\">{escaped}</w:t></w:r></w:p>");
            }

            WriteZipEntry(zip, "word/document.xml",
                "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\">" +
                $"<w:body>{bodySb}</w:body></w:document>");
        }

        return ms.ToArray();
    }

    public string BuildSampleText(int questionCount, bool includeExplanation)
    {
        int count = Math.Clamp(questionCount, 1, 20);
        var sb = new StringBuilder();

        for (int i = 1; i <= count; i++)
        {
            if (i > 1) sb.AppendLine();
            if (i % 5 == 0)
            {
                sb.AppendLine($"Câu {i}: Trình bày ngắn gọn khái niệm trọng tâm bài {i} (câu tự luận mẫu).");
            }
            else if (i % 3 == 0)
            {
                sb.AppendLine($"Câu {i}: Chọn tất cả các khẳng định đúng ở câu mẫu số {i}:");
                sb.AppendLine("*A. Phương án đúng thứ nhất");
                sb.AppendLine("*B. Phương án đúng thứ hai");
                sb.AppendLine("C. Phương án gây nhiễu 1");
                sb.AppendLine("D. Phương án gây nhiễu 2");
                if (includeExplanation) sb.AppendLine($"Giải thích: Câu {i} thuộc dạng chọn nhiều đáp án (MULTIPLE_CHOICE).");
            }
            else
            {
                sb.AppendLine($"Câu {i}: Nội dung câu hỏi trắc nghiệm mẫu số {i} là gì?");
                sb.AppendLine("A. Phương án A");
                sb.AppendLine("*B. Phương án B (đáp án đúng)");
                sb.AppendLine("C. Phương án C");
                sb.AppendLine("D. Phương án D");
                if (includeExplanation) sb.AppendLine($"Giải thích: Phương án B là đáp án chính xác cho câu {i}.");
            }
        }

        return sb.ToString().TrimEnd();
    }

    private static void WriteZipEntry(ZipArchive zip, string entryName, string content)
    {
        ZipArchiveEntry entry = zip.CreateEntry(entryName, CompressionLevel.Fastest);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        writer.Write(content);
    }

    private static List<string> SplitIntoQuestionBlocks(string raw)
    {
        string normalized = raw.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        string[] blankSplit = BlankLineSplitRegex().Split(normalized);
        var result = new List<string>();

        foreach (string chunk in blankSplit)
        {
            string trimmed = chunk.Trim();
            if (trimmed.Length == 0) continue;

            string[] lines = trimmed.Split('\n');
            var current = new List<string>();
            foreach (string line in lines)
            {
                if (current.Count > 0 && QuestionPrefixRegex().IsMatch(line.TrimStart()))
                {
                    result.Add(string.Join("\n", current));
                    current.Clear();
                }

                current.Add(line);
            }

            if (current.Count > 0) result.Add(string.Join("\n", current));
        }

        return result;
    }

    private static string ExtractDocxText(Stream fileStream)
    {
        try
        {
            using var archive = new ZipArchive(fileStream, ZipArchiveMode.Read, leaveOpen: true);
            ZipArchiveEntry? docEntry = archive.GetEntry("word/document.xml");
            if (docEntry is null) throw new AppException(400, "File .docx không hợp lệ (thiếu word/document.xml).");

            using Stream xmlStream = docEntry.Open();
            XDocument doc = XDocument.Load(xmlStream);
            XElement? body = doc.Root?.Element(WordNs + "body");
            if (body is null) return string.Empty;

            var sb = new StringBuilder();
            foreach (XElement p in body.Elements(WordNs + "p"))
            {
                var lineSb = new StringBuilder();
                foreach (XNode node in p.DescendantNodes())
                {
                    if (node is XElement el)
                    {
                        if (el.Name == WordNs + "t") lineSb.Append(el.Value);
                        else if (el.Name == WordNs + "br" || el.Name == WordNs + "cr") lineSb.Append('\n');
                        else if (el.Name == WordNs + "tab") lineSb.Append(' ');
                    }
                }

                sb.AppendLine(lineSb.ToString().TrimEnd());
            }

            return sb.ToString().Trim();
        }
        catch (AppException) { throw; }
        catch (Exception) { throw new AppException(400, "Không thể đọc file .docx. Vui lòng kiểm tra lại định dạng file."); }
    }

    [GeneratedRegex(@"\n\s*\n+")]
    private static partial Regex BlankLineSplitRegex();

    [GeneratedRegex(@"^(?:Câu|Question)\s+\d+\s*[:\.]\s*", RegexOptions.IgnoreCase)]
    private static partial Regex QuestionPrefixRegex();

    [GeneratedRegex(@"^(\*)?([A-H])[\.\)]\s*(.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex OptionRegex();

    [GeneratedRegex(@"^(?:Giải thích|Explanation)\s*:\s*(.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex ExplanationRegex();
}
