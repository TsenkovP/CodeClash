using System.Text;
using System.Text.RegularExpressions;
using CodeClash.Common.Enums;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Arena;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using UglyToad.PdfPig;

namespace CodeClash.Services.Data;

public class ProblemDocumentImportService : IProblemDocumentImportService
{
    public async Task<List<ImportedProblemItemViewModel>> ParseDocumentAsync(Stream fileStream, string fileName)
    {
        string ext = Path.GetExtension(fileName).ToLowerInvariant();
        string rawText = ext switch
        {
            ".pdf" => ExtractTextFromPdf(fileStream),
            ".docx" => ExtractTextFromDocx(fileStream),
            ".txt" or ".md" => await ExtractTextFromPlainAsync(fileStream),
            _ => throw new InvalidOperationException("Неподдържан формат. Качете .pdf, .docx, .txt или .md файл.")
        };

        if (string.IsNullOrWhiteSpace(rawText))
        {
            throw new InvalidOperationException("Документът е празен или не съдържа разпознаваем текст (ако е сканирано изображение в PDF, конвертирайте го с OCR).");
        }

        return ParseProblemsFromText(rawText, Path.GetFileNameWithoutExtension(fileName));
    }

    private static string ExtractTextFromPdf(Stream stream)
    {
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        ms.Position = 0;

        var sb = new StringBuilder();
        using var pdf = PdfDocument.Open(ms);
        foreach (var page in pdf.GetPages())
        {
            string pageText = page.Text;
            sb.AppendLine(pageText);
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private static string ExtractTextFromDocx(Stream stream)
    {
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        ms.Position = 0;

        var sb = new StringBuilder();
        using var doc = WordprocessingDocument.Open(ms, false);
        var body = doc.MainDocumentPart?.Document?.Body;
        if (body == null) return string.Empty;

        foreach (var element in body.Elements())
        {
            if (element is Paragraph p)
            {
                sb.AppendLine(p.InnerText);
            }
            else if (element is Table tbl)
            {
                foreach (var row in tbl.Elements<TableRow>())
                {
                    var cells = row.Elements<TableCell>().Select(c => c.InnerText.Trim());
                    sb.AppendLine(string.Join(" | ", cells));
                }
            }
        }
        return sb.ToString();
    }

    private static async Task<string> ExtractTextFromPlainAsync(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return await reader.ReadToEndAsync();
    }

    private static List<ImportedProblemItemViewModel> ParseProblemsFromText(string rawText, string fallbackTitle)
    {
        string normalized = rawText.Replace("\r\n", "\n").Replace("\r", "\n");
        var lines = normalized.Split('\n');

        var taskHeaderRegex = new Regex(@"^\s*(?:#+\s*)?(?:Задача|Problem)\s*(?:\d+\s*)?[:.\-]\s*(.+)$", RegexOptions.IgnoreCase);
        var blocks = new List<(string Title, List<string> Lines)>();
        List<string>? currentLines = null;
        string currentTitle = fallbackTitle;

        foreach (var line in lines)
        {
            var m = taskHeaderRegex.Match(line);
            if (m.Success)
            {
                if (currentLines != null)
                {
                    blocks.Add((currentTitle, currentLines));
                }
                currentTitle = m.Groups[1].Value.Trim();
                currentLines = new List<string>();
            }
            else
            {
                currentLines ??= new List<string>();
                currentLines.Add(line);
            }
        }

        if (currentLines != null && currentLines.Any(l => !string.IsNullOrWhiteSpace(l)))
        {
            blocks.Add((currentTitle, currentLines));
        }

        var result = new List<ImportedProblemItemViewModel>();
        foreach (var (title, blockLines) in blocks)
        {
            result.Add(ParseSingleProblemBlock(title, blockLines));
        }

        return result;
    }

    private static ImportedProblemItemViewModel ParseSingleProblemBlock(string title, List<string> lines)
    {
        var item = new ImportedProblemItemViewModel
        {
            Title = string.IsNullOrWhiteSpace(title) ? "Импортирана задача" : title.Trim()
        };

        var sectionRegex = new Regex(
            @"^\s*(?:#+\s*)?(?<key>Език|Language|Точки|Points|Условие|Description|Начален код|Starter\s*Code|SQL\s*скрипт|Setup\s*SQL|Примерен\s*вход|Sample\s*Input|Вход|Input|Примерен\s*изход|Очакван\s*изход|Sample\s*Output|Изход|Output|Скрит\s*вход|Hidden\s*Input|Скрит\s*изход|Hidden\s*Output)\s*:\s*(?<val>.*)$",
            RegexOptions.IgnoreCase);

        string activeSection = "description";
        var buffers = new Dictionary<string, StringBuilder>(StringComparer.OrdinalIgnoreCase)
        {
            ["description"] = new(),
            ["starter"] = new(),
            ["sql"] = new(),
            ["sampleIn"] = new(),
            ["sampleOut"] = new(),
            ["hiddenIn"] = new(),
            ["hiddenOut"] = new()
        };

        foreach (var rawLine in lines)
        {
            var match = sectionRegex.Match(rawLine);
            if (match.Success)
            {
                string key = match.Groups["key"].Value.Trim().ToLowerInvariant();
                string inlineVal = match.Groups["val"].Value.Trim();

                if (key is "език" or "language")
                {
                    item.Language = inlineVal.Contains("sql", StringComparison.OrdinalIgnoreCase)
                        ? ProblemLanguage.Sql
                        : ProblemLanguage.CSharp;
                    continue;
                }

                if (key is "точки" or "points")
                {
                    var digits = new string(inlineVal.Where(char.IsDigit).ToArray());
                    if (int.TryParse(digits, out int pts) && pts >= 10 && pts <= 500)
                    {
                        item.MaxPoints = pts;
                    }
                    continue;
                }

                activeSection = key switch
                {
                    "условие" or "description" => "description",
                    "начален код" or "starter code" or "startercode" => "starter",
                    "sql скрипт" or "sqlscript" or "setup sql" or "setupsql" => "sql",
                    "примерен вход" or "sample input" or "sampleinput" or "вход" or "input" => "sampleIn",
                    "примерен изход" or "очакван изход" or "sample output" or "sampleoutput" or "изход" or "output" => "sampleOut",
                    "скрит вход" or "hidden input" or "hiddeninput" => "hiddenIn",
                    "скрит изход" or "hidden output" or "hiddenoutput" => "hiddenOut",
                    _ => activeSection
                };

                if (!string.IsNullOrEmpty(inlineVal))
                {
                    buffers[activeSection].AppendLine(inlineVal);
                }
            }
            else
            {
                buffers[activeSection].AppendLine(rawLine);
            }
        }

        item.Description = buffers["description"].ToString().Trim();
        item.StarterCode = NullIfWhiteSpace(buffers["starter"].ToString());
        item.SetupSqlScript = NullIfWhiteSpace(buffers["sql"].ToString());
        item.SampleInput = NullIfWhiteSpace(buffers["sampleIn"].ToString());
        item.SampleExpectedOutput = buffers["sampleOut"].ToString().Trim();
        item.HiddenInput = NullIfWhiteSpace(buffers["hiddenIn"].ToString());
        item.HiddenExpectedOutput = NullIfWhiteSpace(buffers["hiddenOut"].ToString());

        if (string.IsNullOrWhiteSpace(item.Description))
        {
            item.Description = string.Join(Environment.NewLine, lines).Trim();
        }

        if (string.IsNullOrWhiteSpace(item.StarterCode) && item.Language == ProblemLanguage.CSharp)
        {
            item.StarterCode = "using System;\n\nclass Program\n{\n    static void Main()\n    {\n        // Вашият код тук\n    }\n}";
        }

        return item;
    }

    private static string? NullIfWhiteSpace(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public byte[] GenerateSampleDocxTemplate()
    {
        using var ms = new MemoryStream();
        using (var doc = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document, true))
        {
            var mainPart = doc.AddMainDocumentPart();
            mainPart.Document = new Document();
            var body = mainPart.Document.AppendChild(new Body());

            string[] templateLines =
            {
                "Задача 1: Сума на две числа",
                "Език: C#",
                "Точки: 100",
                "Условие:",
                "Напишете програма, която прочита две цели числа от стандартния вход (на отделни редове) и отпечатва тяхната сума.",
                "Начален код:",
                "using System;",
                "class Program { static void Main() { int a = int.Parse(Console.ReadLine()!); int b = int.Parse(Console.ReadLine()!); Console.WriteLine(a + b); } }",
                "Вход:",
                "4",
                "7",
                "Изход:",
                "11",
                "Скрит вход:",
                "-15",
                "25",
                "Скрит изход:",
                "10",
                "",
                "Задача 2: Отличници по информатика",
                "Език: SQL",
                "Точки: 100",
                "Условие:",
                "Изведете имената (Name) на всички ученици от таблица Students с оценка (Grade) по-голяма или равна на 5.50, подредени по азбучен ред.",
                "SQL скрипт:",
                "CREATE TABLE Students (Id INT, Name TEXT, Grade REAL); INSERT INTO Students VALUES (1, 'Борис', 5.20), (2, 'Анна', 6.00), (3, 'Виктор', 5.75);",
                "Изход:",
                "Анна",
                "Виктор"
            };

            foreach (var line in templateLines)
            {
                var p = body.AppendChild(new Paragraph());
                var r = p.AppendChild(new Run());
                r.AppendChild(new Text(line) { Space = SpaceProcessingModeValues.Preserve });
            }

            mainPart.Document.Save();
        }

        return ms.ToArray();
    }
}
