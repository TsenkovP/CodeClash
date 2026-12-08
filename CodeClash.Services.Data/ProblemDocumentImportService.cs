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
            ".pdf" => ExtractTextFromPdfWithLines(fileStream),
            ".docx" => ExtractTextFromDocxWithHeadings(fileStream),
            ".txt" or ".md" => await ExtractTextFromPlainAsync(fileStream),
            _ => throw new InvalidOperationException("Неподдържан формат. Качете .pdf, .docx, .txt или .md файл.")
        };

        if (string.IsNullOrWhiteSpace(rawText))
        {
            throw new InvalidOperationException("Документът е празен или не съдържа разпознаваем текст.");
        }

        rawText = CleanExtractedText(rawText);
        return ParseProblemsFromText(rawText, Path.GetFileNameWithoutExtension(fileName));
    }

    private static string CleanExtractedText(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        string cleaned = text.Normalize(NormalizationForm.FormKC);

        var sb = new StringBuilder(cleaned.Length);
        foreach (char ch in cleaned)
        {
            if ((ch >= '\uE000' && ch <= '\uF8FF') || ch == '\u274F' || ch == '\u2750' || ch == '\u25A1' || ch == '\u25AA' || ch == '\u25AB')
            {
                sb.Append("• ");
            }
            else if (ch == '\uFFFD' || (char.IsControl(ch) && ch != '\n' && ch != '\r' && ch != '\t'))
            {
            }
            else
            {
                sb.Append(ch);
            }
        }

        cleaned = sb.ToString();
        cleaned = cleaned.Replace("!\"#", "");
        cleaned = Regex.Replace(cleaned, @"(?:\$\s*){2,}", "");
        cleaned = Regex.Replace(cleaned, @"^\s*[•\$❏]+\s*$", "", RegexOptions.Multiline);
        cleaned = Regex.Replace(cleaned, @"^\s*•\s+•\s*", "• ", RegexOptions.Multiline);
        cleaned = Regex.Replace(cleaned, @"[ \t]{2,}", " ");
        cleaned = Regex.Replace(cleaned, @"\n{3,}", "\n\n");

        return cleaned.Trim();
    }

    private static string ExtractTextFromPdfWithLines(Stream stream)
    {
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        ms.Position = 0;

        var sb = new StringBuilder();
        using var pdf = PdfDocument.Open(ms);

        foreach (var page in pdf.GetPages())
        {
            var words = page.GetWords().ToList();
            if (!words.Any())
            {
                if (!string.IsNullOrWhiteSpace(page.Text))
                {
                    sb.AppendLine(page.Text);
                }
                continue;
            }

            var sortedWords = words
                .OrderByDescending(w => Math.Round(w.BoundingBox.Bottom / 4.0))
                .ThenBy(w => w.BoundingBox.Left)
                .ToList();

            double? currentY = null;
            var lineWords = new List<UglyToad.PdfPig.Content.Word>();

            foreach (var word in sortedWords)
            {
                double y = word.BoundingBox.Bottom;
                if (currentY == null || Math.Abs(y - currentY.Value) <= 4.5)
                {
                    lineWords.Add(word);
                    currentY ??= y;
                }
                else
                {
                    sb.AppendLine(JoinPdfLineWords(lineWords));
                    lineWords.Clear();
                    lineWords.Add(word);
                    currentY = y;
                }
            }

            if (lineWords.Any())
            {
                sb.AppendLine(JoinPdfLineWords(lineWords));
            }

            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static string JoinPdfLineWords(List<UglyToad.PdfPig.Content.Word> lineWords)
    {
        if (lineWords.Count == 0) return string.Empty;
        var ordered = lineWords.OrderBy(w => w.BoundingBox.Left).ToList();
        var sb = new StringBuilder(ordered[0].Text);

        for (int i = 1; i < ordered.Count; i++)
        {
            double gap = ordered[i].BoundingBox.Left - ordered[i - 1].BoundingBox.Right;
            double avgCharWidth = Math.Max(4.0, ordered[i - 1].BoundingBox.Width / Math.Max(1, ordered[i - 1].Text.Length));

            // Ако разстоянието между думите е голямо (колона в таблица), слагаме разделител " | "
            if (gap > avgCharWidth * 2.4)
            {
                sb.Append(" | ");
            }
            else
            {
                sb.Append(' ');
            }
            sb.Append(ordered[i].Text);
        }

        return sb.ToString();
    }

    private static string ExtractTextFromDocxWithHeadings(Stream stream)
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
                string text = p.InnerText.Trim();
                if (string.IsNullOrEmpty(text))
                {
                    sb.AppendLine();
                    continue;
                }

                string? styleId = p.ParagraphProperties?.ParagraphStyleId?.Val?.Value;
                bool isSectionPart = Regex.IsMatch(text, @"^(Part\s+[IVXLC]+|Част\s+\d+|Exercises:|Упражнения:)", RegexOptions.IgnoreCase);

                if (isSectionPart)
                {
                    sb.AppendLine($"[SECTION] {text}");
                }
                else if (!string.IsNullOrEmpty(styleId) &&
                         (styleId.StartsWith("Heading", StringComparison.OrdinalIgnoreCase) ||
                          styleId.StartsWith("Title", StringComparison.OrdinalIgnoreCase) ||
                          styleId.Contains("Заглавие", StringComparison.OrdinalIgnoreCase)))
                {
                    sb.AppendLine($"### Задача: {text.TrimStart('*', ' ')}");
                }
                else
                {
                    sb.AppendLine(text);
                }
            }
            else if (element is Table tbl)
            {
                foreach (var row in tbl.Elements<TableRow>())
                {
                    var cells = row.Elements<TableCell>().Select(c => Regex.Replace(c.InnerText.Trim(), @"\s+", " "));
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

        normalized = Regex.Replace(
            normalized,
            @"(?<!\n)\s+(\d+\.\s*Задача\s*[„""'«]?[^\n""'»]{2,80}[""'»]?)",
            "\n$1",
            RegexOptions.IgnoreCase);

        var lines = normalized.Split('\n');

        var taskHeaderRegex = new Regex(
            @"^\s*(?:#+\s*)?(?:(?:Задача|Problem)\s*(?:\d+\s*)?[:.\-]\s*(?<t1>.+)|(?<num>\d+)\.\s*Задача\s*[:.\-]?\s*(?<t2>.+))$",
            RegexOptions.IgnoreCase);

        var nonProblemHeaderRegex = new Regex(
            @"^\s*(?:#+\s*)?(?:Solution|Решение|Summary|Table\s+of\s+Contents|License)\s*[:.\-]?",
            RegexOptions.IgnoreCase);

        var blocks = new List<(string Title, List<string> Lines, bool IsExplicitTask)>();
        List<string>? currentLines = null;
        string currentTitle = fallbackTitle;
        bool currentIsExplicit = false;
        bool ignoringSolutionSlide = false;

        foreach (var line in lines)
        {
            string trimmed = line.Trim();

            if (line.StartsWith("[SECTION] "))
            {
                continue;
            }

            // Пропускаме водни знаци и системни редове от презентации
            if (Regex.IsMatch(trimmed, @"^(Software\s*University|SoftUni|https?://judge\.softuni\.org/\S+|Check your solution here:.*|\d{1,2})$", RegexOptions.IgnoreCase))
            {
                continue;
            }

            if (nonProblemHeaderRegex.IsMatch(trimmed))
            {
                if (currentLines != null && currentLines.Any(l => !string.IsNullOrWhiteSpace(l)))
                {
                    blocks.Add((currentTitle, currentLines, currentIsExplicit));
                    currentLines = null;
                }
                ignoringSolutionSlide = true;
                continue;
            }

            var m = taskHeaderRegex.Match(line);
            if (m.Success)
            {
                ignoringSolutionSlide = false;
                if (currentLines != null && currentLines.Any(l => !string.IsNullOrWhiteSpace(l)))
                {
                    blocks.Add((currentTitle, currentLines, currentIsExplicit));
                }

                string rawTitle = m.Groups["t1"].Success ? m.Groups["t1"].Value : m.Groups["t2"].Value;
                string numPrefix = m.Groups["num"].Success ? $"{m.Groups["num"].Value}. " : string.Empty;
                currentTitle = (numPrefix + rawTitle.Trim().Trim('„', '"', '“', '”', '«', '»')).Trim();
                currentLines = new List<string>();
                currentIsExplicit = true;
            }
            else if (!ignoringSolutionSlide)
            {
                currentLines ??= new List<string>();
                currentLines.Add(line);
            }
        }

        if (currentLines != null && currentLines.Any(l => !string.IsNullOrWhiteSpace(l)))
        {
            blocks.Add((currentTitle, currentLines, currentIsExplicit));
        }

        if (blocks.Count > 1 && !blocks[0].IsExplicitTask)
        {
            blocks.RemoveAt(0);
        }

        var result = new List<ImportedProblemItemViewModel>();
        foreach (var (title, blockLines, _) in blocks)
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
            @"^\s*(?:#+\s*)?(?<key>Език|Language|Точки|Points|Условие|Description|Начален код|Starter\s*Code|SQL\s*скрипт|Setup\s*SQL|Примерен\s*вход|Sample\s*Input|Вход|Input|Примерен\s*изход|Очакван\s*изход|Sample\s*Output|Изход|Output|Example\s*Output|Example|Пример|Скрит\s*вход|Hidden\s*Input|Скрит\s*изход|Hidden\s*Output)\s*:?\s*(?<val>.*)$",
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

        bool hasExplicitLanguage = false;
        bool isExampleTableMode = false;
        int exampleTableLineCount = 0;

        foreach (var rawLine in lines)
        {
            string trimmed = rawLine.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                if (!isExampleTableMode)
                {
                    buffers[activeSection].AppendLine();
                }
                continue;
            }

            var match = sectionRegex.Match(rawLine);
            bool isStandaloneExampleHeader = Regex.IsMatch(
                trimmed,
                @"^(Example|Example\s+Output|Output|Пример|Примерен\s+изход|Очакван\s+изход)$",
                RegexOptions.IgnoreCase);

            // Разпознаваме и въвеждащи фрази в презентации на SoftUni преди примерната таблица
            bool isImplicitTableIntro = Regex.IsMatch(
                trimmed,
                @"(exact\s+format.*shown\s+below|follow\s+the\s+specified\s+format)",
                RegexOptions.IgnoreCase);

            if (match.Success && (rawLine.Contains(':') || isStandaloneExampleHeader))
            {
                string key = match.Groups["key"].Value.Trim().ToLowerInvariant();
                string inlineVal = match.Groups["val"].Value.Trim();

                if (key is "език" or "language")
                {
                    hasExplicitLanguage = true;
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

                if (key is "example" or "example output" or "пример")
                {
                    activeSection = "sampleOut";
                    isExampleTableMode = true;
                    exampleTableLineCount = 0;
                    if (!string.IsNullOrEmpty(inlineVal))
                    {
                        buffers["sampleOut"].AppendLine(NormalizeExampleTableRow(inlineVal));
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

                isExampleTableMode = false;
                if (!string.IsNullOrEmpty(inlineVal))
                {
                    buffers[activeSection].AppendLine(inlineVal);
                }
                continue;
            }

            // Ако в слайда има фраза "The exact format ... is shown below" или табличен ред с колони (" | "), превключваме към очакван изход
            if (activeSection == "description" && isImplicitTableIntro)
            {
                buffers["description"].AppendLine(rawLine);
                activeSection = "sampleOut";
                isExampleTableMode = true;
                exampleTableLineCount = 0;
                continue;
            }

            // Автоматично засичане на таблица с резултат в SoftUni PDF (ред с "|" или номериран ред "1 | ..." / заглавен ред на колони)
            if (activeSection == "description" && !trimmed.StartsWith("•") &&
                (trimmed.Contains(" | ") || Regex.IsMatch(trimmed, @"^1\s+\S+")))
            {
                activeSection = "sampleOut";
                isExampleTableMode = true;
                exampleTableLineCount = 0;
            }

            if (activeSection == "sampleOut" && isExampleTableMode)
            {
                // Ако след таблицата следва ново условие с булет (напр. "• Order them by EmployeeID"), го връщаме в Description
                if (trimmed.StartsWith("•") || Regex.IsMatch(trimmed, @"^(Order|Sort|Hint)\b", RegexOptions.IgnoreCase))
                {
                    buffers["description"].AppendLine(rawLine);
                    continue;
                }

                if (trimmed.StartsWith("…") || trimmed.StartsWith("..."))
                {
                    continue;
                }

                // Първият ред на таблицата в SoftUni обикновено е заглавието на колоните (напр. "FirstName | LastName | Town") — пропускаме го, ако не започва с цифра
                if (exampleTableLineCount == 0 && !char.IsDigit(trimmed[0]))
                {
                    exampleTableLineCount++;
                    continue;
                }

                exampleTableLineCount++;
                string cleanedRow = NormalizeExampleTableRow(trimmed);
                if (!string.IsNullOrWhiteSpace(cleanedRow))
                {
                    buffers["sampleOut"].AppendLine(cleanedRow);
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

        if (!hasExplicitLanguage &&
            Regex.IsMatch(item.Description, @"\b(SQL\s+query|Create\s+a\s+query|Write\s+a\s+query|SELECT\s+|JOIN\s+|CREATE\s+TABLE|CREATE\s+VIEW|SoftUni\s+database|база\s+данни|SQL\s+заявка)\b", RegexOptions.IgnoreCase))
        {
            item.Language = ProblemLanguage.Sql;
        }

        if (string.IsNullOrWhiteSpace(item.StarterCode) && item.Language == ProblemLanguage.CSharp)
        {
            item.StarterCode = "using System;\n\nclass Program\n{\n    static void Main()\n    {\n        // Вашият код тук\n    }\n}";
        }

        return item;
    }

    private static string NormalizeExampleTableRow(string row)
    {
        // Премахва водещия номер на ред от таблиците в презентациите на SoftUni (напр. "1 | 268 | Stephen | Jiang | Sales" -> "268 | Stephen | Jiang | Sales")
        string cleaned = Regex.Replace(row.Trim(), @"^\d+\s*\|\s*", "");
        // Нормализира интервалите около разделителя "|"
        var parts = cleaned.Split('|').Select(p => p.Trim()).Where(p => p.Length > 0);
        return string.Join(" | ", parts);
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
