using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ExamFlow.Application.Common;
using ExamFlow.Application.DTOs.Lecturer;
using ExamFlow.Application.Interfaces.IServices;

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
            List<string> lines = block
                .Split('\n')
                .Select(l => l.Trim())
                .Where(l => l.Length > 0)
                .ToList();

            if (lines.Count == 0)
            {
                continue;
            }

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
                    bool isCorrect = optMatch.Groups[1].Success;
                    string label = optMatch.Groups[2].Value.ToUpperInvariant();
                    string content = optMatch.Groups[3].Value.Trim();

                    options.Add(new ParsedOptionDto
                    {
                        OptionOrder = (byte)(options.Count + 1),
                        OptionLabel = label,
                        Content = content,
                        IsCorrect = isCorrect
                    });
                    continue;
                }

                string cleanedStem = QuestionPrefixRegex().Replace(line, string.Empty).Trim();
                if (cleanedStem.Length > 0)
                {
                    stemLines.Add(cleanedStem);
                }
            }

            string stem = string.Join(" ", stemLines).Trim();
            if (stem.Length == 0)
            {
                response.Warnings.Add($"Câu {order}: Thiếu nội dung câu hỏi.");
            }

            int correctCount = options.Count(o => o.IsCorrect);
            if (options.Count == 1)
            {
                response.Warnings.Add($"Câu {order}: Câu trắc nghiệm phải có ít nhất 2 phương án lựa chọn (BR-07).");
            }

            if (options.Any(o => string.IsNullOrWhiteSpace(o.Content)))
            {
                response.Warnings.Add($"Câu {order}: Có phương án bị trống nội dung.");
            }

            if (options.Select(o => o.OptionLabel).Distinct(StringComparer.OrdinalIgnoreCase).Count() != options.Count)
            {
                response.Warnings.Add($"Câu {order}: Có nhãn phương án (A/B/C/D) bị trùng lặp.");
            }

            string questionType = options.Count == 0
                ? "TEXT_ONLY"
                : correctCount > 1
                    ? "MULTIPLE_CHOICE"
                    : "SINGLE_CHOICE";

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

        if (response.QuestionCount == 0)
        {
            response.Warnings.Add("Đề kiểm tra phải có tối thiểu 1 câu hỏi (BR-07).");
        }

        response.IsValid = response.QuestionCount >= 1 && response.Warnings.Count == 0;
        return response;
    }

    public async Task<string> ExtractTextFromFileAsync(Stream fileStream, string fileName, CancellationToken cancellationToken = default)
    {
        string ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (ext == ".txt")
        {
            using var reader = new StreamReader(fileStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            return await reader.ReadToEndAsync(cancellationToken);
        }

        if (ext == ".docx")
        {
            return ExtractDocxText(fileStream);
        }

        throw new AppException(400, "Chỉ hỗ trợ nhập file định dạng .docx hoặc .txt.");
    }

    private static List<string> SplitIntoQuestionBlocks(string raw)
    {
        string normalized = raw.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        string[] blankSplit = BlankLineSplitRegex().Split(normalized);

        var result = new List<string>();
        foreach (string chunk in blankSplit)
        {
            string trimmed = chunk.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            // Hỗ trợ trường hợp giảng viên không chừa dòng trống giữa hai "Câu N:" liên tiếp.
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

            if (current.Count > 0)
            {
                result.Add(string.Join("\n", current));
            }
        }

        return result;
    }

    private static string ExtractDocxText(Stream fileStream)
    {
        try
        {
            using var archive = new ZipArchive(fileStream, ZipArchiveMode.Read, leaveOpen: true);
            ZipArchiveEntry? docEntry = archive.GetEntry("word/document.xml");
            if (docEntry is null)
            {
                throw new AppException(400, "File .docx không hợp lệ (thiếu word/document.xml).");
            }

            using Stream xmlStream = docEntry.Open();
            XDocument doc = XDocument.Load(xmlStream);
            XElement? body = doc.Root?.Element(WordNs + "body");
            if (body is null)
            {
                return string.Empty;
            }

            var sb = new StringBuilder();
            foreach (XElement p in body.Elements(WordNs + "p"))
            {
                var lineSb = new StringBuilder();
                foreach (XNode node in p.DescendantNodes())
                {
                    if (node is XElement el)
                    {
                        if (el.Name == WordNs + "t")
                        {
                            lineSb.Append(el.Value);
                        }
                        else if (el.Name == WordNs + "br" || el.Name == WordNs + "cr")
                        {
                            lineSb.Append('\n');
                        }
                        else if (el.Name == WordNs + "tab")
                        {
                            lineSb.Append(' ');
                        }
                    }
                }

                sb.AppendLine(lineSb.ToString().TrimEnd());
            }

            return sb.ToString().Trim();
        }
        catch (AppException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new AppException(400, "Không thể đọc file .docx. Vui lòng kiểm tra lại định dạng file.");
        }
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
