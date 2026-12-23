using System.Text;
using System.Text.RegularExpressions;
using CodeClash.Common.Enums;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Arena;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Data.Sqlite;
using UglyToad.PdfPig;

namespace CodeClash.Services.Data;

public class ProblemDocumentImportService : IProblemDocumentImportService
{
    public const string DefaultSoftUniSetupSql = """
        CREATE TABLE Towns (TownID INT PRIMARY KEY, Name TEXT);
        CREATE TABLE Addresses (AddressID INT PRIMARY KEY, AddressText TEXT, TownID INT);
        CREATE TABLE Departments (DepartmentID INT PRIMARY KEY, Name TEXT, ManagerID INT);
        CREATE TABLE Employees (
            EmployeeID INT PRIMARY KEY,
            FirstName TEXT,
            LastName TEXT,
            MiddleName TEXT,
            JobTitle TEXT,
            DepartmentID INT,
            ManagerID INT,
            HireDate TEXT,
            Salary REAL,
            AddressID INT
        );

        INSERT INTO Towns VALUES
        (1, 'Newport Hills'), (2, 'Kenmore'), (3, 'Seattle'), (4, 'Redmond'), (5, 'Bellevue');

        INSERT INTO Addresses VALUES
        (1, '1400 Gate Drive', 1),
        (2, '8192 Seagull Court', 2),
        (3, '7842 Ygnacio Valley Road', 3),
        (4, '4350 Minute Dr.', 1),
        (5, '101 Main St.', 4);

        INSERT INTO Departments VALUES
        (1, 'Engineering', 1),
        (2, 'Tool Design', 2),
        (3, 'Sales', 268),
        (4, 'Marketing', 2),
        (5, 'Purchasing', 1),
        (6, 'Production', 1),
        (7, 'Finance', 268);

        INSERT INTO Employees VALUES
        (1, 'Guy', 'Gilbert', 'R', 'Production Technician', 6, 16, '1998-07-31 00:00:00', 12500.00, 1),
        (2, 'Kevin', 'Brown', 'F', 'Marketing Assistant', 4, 6, '1999-02-26 00:00:00', 13500.00, 2),
        (3, 'Roberto', 'Tamburello', NULL, 'Engineering Manager', 1, 12, '1999-12-12 00:00:00', 43300.00, 3),
        (4, 'Rob', 'Walters', NULL, 'Senior Tool Designer', 2, 3, '2000-01-05 00:00:00', 29800.00, 4),
        (5, 'Thierry', 'D''Hers', 'B', 'Tool Designer', 2, 263, '2000-01-11 00:00:00', 25000.00, 5),
        (6, 'David', 'Bradley', 'M', 'Marketing Manager', 4, 109, '2000-01-20 00:00:00', 37500.00, 1),
        (12, 'Terri', 'Duffy', 'Lee', 'Vice President of Engineering', 1, 109, '1998-03-01 00:00:00', 63500.00, 2),
        (16, 'Jo', 'Brown', 'A', 'Production Supervisor', 6, 21, '1998-08-11 00:00:00', 25000.00, 3),
        (263, 'Ovidiu', 'Cracium', 'V', 'Senior Tool Designer', 2, 3, '2000-12-05 00:00:00', 28800.00, 4),
        (268, 'Stephen', 'Jiang', 'Y', 'North American Sales Manager', 3, 273, '2001-01-04 00:00:00', 48100.00, 5),
        (273, 'Brian', 'Welcker', 'S', 'Vice President of Sales', 3, 109, '2001-02-15 00:00:00', 72100.00, 1),
        (275, 'Michael', 'Blythe', 'G', 'Sales Representative', 3, 268, '2001-05-31 00:00:00', 23100.00, 2),
        (276, 'Linda', 'Mitchell', 'C', 'Sales Representative', 3, 268, '2001-06-01 00:00:00', 23100.00, 3),
        (277, 'Jillian', 'Carson', NULL, 'Sales Representative', 3, 268, '2001-06-01 00:00:00', 23100.00, 4),
        (280, 'Deborah', 'Poe', 'E', 'Accounts Payable Specialist', 7, 268, '2001-01-19 00:00:00', 19000.00, 1),
        (281, 'Wendy', 'Kahn', 'Beth', 'Finance Manager', 7, 109, '2001-01-26 00:00:00', 43300.00, 2),
        (282, 'Candy', 'Spoon', 'L', 'Accounts Receivable Specialist', 7, 281, '2001-02-07 00:00:00', 19000.00, 3),
        (283, 'David', 'Barber', 'M', 'Assistant to the Chief Financial Officer', 7, 281, '2001-02-13 00:00:00', 13500.00, 4),
        (290, 'A. Scott', 'Wright', NULL, 'Master Scheduler', 6, 16, '2000-03-10 00:00:00', 21000.00, 1),
        (291, 'Alan', 'Brewer', NULL, 'Scheduling Assistant', 6, 290, '2000-04-15 00:00:00', 16000.00, 2),
        (292, 'Alejandro', 'McGuel', NULL, 'Production Technician', 6, 16, '2000-05-20 00:00:00', 13500.00, 3),
        (293, 'Alex', 'Nayberg', NULL, 'Production Technician', 6, 16, '2000-06-11 00:00:00', 13500.00, 4);
        """;

    public async Task<List<ImportedProblemItemViewModel>> ParseDocumentAsync(
        Stream fileStream,
        string fileName,
        Stream? databaseStream = null,
        string? databaseFileName = null)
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
        string? uploadedSetupSql = null;
        if (databaseStream != null && !string.IsNullOrWhiteSpace(databaseFileName))
        {
            uploadedSetupSql = await ExtractSetupSqlFromDatabaseFileAsync(databaseStream, databaseFileName);
        }

        return ParseProblemsFromText(rawText, Path.GetFileNameWithoutExtension(fileName), uploadedSetupSql);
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
                    string cleanHeading = text.TrimStart('*', ' ').Trim();
                    bool isDocTitle = styleId.Equals("Title", StringComparison.OrdinalIgnoreCase);
                    bool isSubSection = Regex.IsMatch(
                        cleanHeading,
                        @"^(Overview|Implementation|Details(\s+about.*)?|Requirements|Constraints|Input|Output|Examples?|Hints?|Note|Notes|Description|Structure|Testing|Bonus|Void\s+\w+\(.*\)|Implement\s+(void|int|bool|string|double)\s+\w+.*|IsEmpty|SwitchElements|Resize|Shrink|Shift.*)$",
                        RegexOptions.IgnoreCase);

                    if (isDocTitle)
                    {
                        sb.AppendLine($"[SECTION] {cleanHeading}");
                    }
                    else if (isSubSection)
                    {
                        sb.AppendLine(cleanHeading);
                    }
                    else
                    {
                        sb.AppendLine($"### Задача: {cleanHeading}");
                    }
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

    private static List<ImportedProblemItemViewModel> ParseProblemsFromText(string rawText, string fallbackTitle, string? uploadedSetupSql = null)
    {
        string normalized = rawText.Replace("\r\n", "\n").Replace("\r", "\n");

        bool fileSuggestsSql = Regex.IsMatch(
            fallbackTitle,
            @"(sql|join|subquer|database|db|queries|crud|table|trigger|procedure)",
            RegexOptions.IgnoreCase);

        normalized = Regex.Replace(
            normalized,
            @"(?<!\n)\s+(\d+\.\s*Задача\s*[„""'«]?[^\n""'»]{2,80}[""'»]?)",
            "\n$1",
            RegexOptions.IgnoreCase);

        var lines = normalized.Split('\n');

        var taskHeaderRegex = new Regex(
            @"^\s*(?:#+\s*)?(?:(?:Задача|Problem)\s*(?:\d+\s*)?[:.\-]\s*(?<t1>.+)|(?<num>\d+)\.\s*Задача\s*[:.\-]?\s*(?<t2>.+))$",
            RegexOptions.IgnoreCase);

        var solutionHeaderRegex = new Regex(
            @"^\s*(?:#+\s*)?(?:Solution|Решение)\s*[:.\-]\s*(?<st>.+)$",
            RegexOptions.IgnoreCase);

        var nonProblemHeaderRegex = new Regex(
            @"^\s*(?:#+\s*)?(?:Summary|Table\s+of\s+Contents|License|Join\s+Overview|Types\s+of)\b",
            RegexOptions.IgnoreCase);

        var blocks = new List<(string Title, List<string> Lines, bool IsExplicitTask)>();
        var solutionLinesByTitle = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        List<string>? currentLines = null;
        string currentTitle = fallbackTitle;
        bool currentIsExplicit = false;
        string? currentSolutionTitle = null;
        bool ignoringSlide = false;

        foreach (var line in lines)
        {
            string trimmed = line.Trim();

            if (line.StartsWith("[SECTION] "))
            {
                continue;
            }

            if (Regex.IsMatch(trimmed, @"^(Software\s*University|SoftUni|https?://judge\.softuni\.org/\S+|Check your solution here:.*|\d{1,2})$", RegexOptions.IgnoreCase))
            {
                continue;
            }

            var solMatch = solutionHeaderRegex.Match(trimmed);
            if (solMatch.Success)
            {
                if (currentLines != null && currentLines.Any(l => !string.IsNullOrWhiteSpace(l)))
                {
                    blocks.Add((currentTitle, currentLines, currentIsExplicit));
                    currentLines = null;
                }

                currentSolutionTitle = solMatch.Groups["st"].Value.Trim();
                solutionLinesByTitle[currentSolutionTitle] = new List<string>();
                ignoringSlide = false;
                continue;
            }

            if (nonProblemHeaderRegex.IsMatch(trimmed))
            {
                if (currentLines != null && currentLines.Any(l => !string.IsNullOrWhiteSpace(l)))
                {
                    blocks.Add((currentTitle, currentLines, currentIsExplicit));
                    currentLines = null;
                }
                currentSolutionTitle = null;
                ignoringSlide = true;
                continue;
            }

            var m = taskHeaderRegex.Match(line);
            if (m.Success)
            {
                currentSolutionTitle = null;
                ignoringSlide = false;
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
            else if (currentSolutionTitle != null)
            {
                solutionLinesByTitle[currentSolutionTitle].Add(line);
            }
            else if (!ignoringSlide)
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
            solutionLinesByTitle.TryGetValue(title, out var solLines);
            result.Add(ParseSingleProblemBlock(title, blockLines, solLines, fileSuggestsSql, uploadedSetupSql));
        }

        return result;
    }

    private static ImportedProblemItemViewModel ParseSingleProblemBlock(
        string title,
        List<string> lines,
        List<string>? solutionLines,
        bool fileSuggestsSql,
        string? uploadedSetupSql = null)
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

            if (activeSection == "description" && isImplicitTableIntro)
            {
                buffers["description"].AppendLine(rawLine);
                activeSection = "sampleOut";
                isExampleTableMode = true;
                exampleTableLineCount = 0;
                continue;
            }

            if (activeSection == "description" && !trimmed.StartsWith("•") &&
                (trimmed.Contains(" | ") || Regex.IsMatch(trimmed, @"^1\s+\S+")))
            {
                activeSection = "sampleOut";
                isExampleTableMode = true;
                exampleTableLineCount = 0;
            }

            if (activeSection == "sampleOut" && isExampleTableMode)
            {
                if (trimmed.StartsWith("•") || Regex.IsMatch(trimmed, @"^(Order|Sort|Hint)\b", RegexOptions.IgnoreCase))
                {
                    buffers["description"].AppendLine(rawLine);
                    continue;
                }

                if (trimmed.StartsWith("…") || trimmed.StartsWith("..."))
                {
                    continue;
                }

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

        // Разпознаваме SQL задачи по име на файл или съдържание на условието
        bool looksLikeSql = fileSuggestsSql ||
            Regex.IsMatch(
                item.Description + " " + item.Title,
                @"\b(SQL|query|queries|SELECT|JOIN|CREATE\s+TABLE|CREATE\s+VIEW|SoftUni\s+database|Employees|Departments|Towns|Addresses|HireDate|Salary|EmployeeID|DepartmentID|база\s+данни|SQL\s+заявка)\b",
                RegexOptions.IgnoreCase);

        if (!hasExplicitLanguage && looksLikeSql)
        {
            item.Language = ProblemLanguage.Sql;
        }

        // Ако е качен файл с примерна база данни (.sql / .db), го прилагаме директно към SQL задачите
        if (!string.IsNullOrWhiteSpace(uploadedSetupSql))
        {
            if (!hasExplicitLanguage)
            {
                item.Language = ProblemLanguage.Sql;
            }
            if (item.Language == ProblemLanguage.Sql && string.IsNullOrWhiteSpace(item.SetupSqlScript))
            {
                item.SetupSqlScript = uploadedSetupSql;
            }
        }
        else if (item.Language == ProblemLanguage.Sql && string.IsNullOrWhiteSpace(item.SetupSqlScript))
        {
            bool mentionsSoftUniTables = Regex.IsMatch(
                item.Description + " " + item.Title,
                @"\b(SoftUni|Employees|Departments|Towns|Addresses)\b",
                RegexOptions.IgnoreCase);

            if (mentionsSoftUniTables)
            {
                item.SetupSqlScript = DefaultSoftUniSetupSql;
            }
        }

        // Ако в PDF-а таблицата е била картинка, но има Solution слайд и SetupSqlScript, изпълняваме решението и генерираме очаквания изход!
        if (item.Language == ProblemLanguage.Sql &&
            string.IsNullOrWhiteSpace(item.SampleExpectedOutput) &&
            !string.IsNullOrWhiteSpace(item.SetupSqlScript) &&
            solutionLines != null && solutionLines.Count > 0)
        {
            string? extractedQuery = ExtractSqlQueryFromSolutionLines(solutionLines);
            if (!string.IsNullOrWhiteSpace(extractedQuery))
            {
                string? computedOutput = TryExecuteReferenceSql(item.SetupSqlScript, extractedQuery);
                if (!string.IsNullOrWhiteSpace(computedOutput))
                {
                    item.SampleExpectedOutput = computedOutput;
                }
            }
        }

        if (item.Language == ProblemLanguage.Sql)
        {
            item.StarterCode = null;
        }
        else if (string.IsNullOrWhiteSpace(item.StarterCode))
        {
            item.StarterCode = "using System;\n\nclass Program\n{\n    static void Main()\n    {\n        // Вашият код тук\n    }\n}";
        }

        return item;
    }

    private static string? ExtractSqlQueryFromSolutionLines(List<string> solutionLines)
    {
        var sqlLines = new List<string>();
        bool started = false;

        foreach (var raw in solutionLines)
        {
            string line = raw.Replace(" | ", " ").Trim();
            if (string.IsNullOrWhiteSpace(line)) continue;

            if (!started && Regex.IsMatch(line, @"^(SELECT|WITH)\b", RegexOptions.IgnoreCase))
            {
                started = true;
            }

            if (started)
            {
                // Пропускаме бележки от диаграми в слайдовете (напр. "Table Departments", "Self-join", "Subquery")
                if (Regex.IsMatch(line, @"^(Table\s+\w+|Self-join|Subquery|Cross\s+Table\s+Selection|Join\s+Condition)$", RegexOptions.IgnoreCase))
                {
                    continue;
                }

                // Поправяме типични PDF OCR артефакти в слайдовете (напр. "a. AddressID" -> "a.AddressID", "' 1/1/1999°" -> "'2001-01-01'")
                line = Regex.Replace(line, @"(\b[a-zA-Z])\.\s+([a-zA-Z_])", "$1.$2");
                line = Regex.Replace(line, @"'1/1/1999[^']*'", "'1999-01-01'");
                sqlLines.Add(line);
            }
        }

        return sqlLines.Count > 0 ? string.Join(" ", sqlLines) : null;
    }

    public static string TranslateTSqlToSqlite(string sql)
    {
        string result = sql.Trim().TrimEnd(';');

        // 1. Преобразуване на SELECT TOP N ... в SELECT ... LIMIT N
        var topMatch = Regex.Match(result, @"^\s*SELECT\s+TOP\s+(\d+)\s+", RegexOptions.IgnoreCase);
        if (topMatch.Success)
        {
            string limit = topMatch.Groups[1].Value;
            result = Regex.Replace(result, @"^\s*SELECT\s+TOP\s+\d+\s+", "SELECT ", RegexOptions.IgnoreCase);
            if (!Regex.IsMatch(result, @"\bLIMIT\s+\d+\s*$", RegexOptions.IgnoreCase))
            {
                result += $" LIMIT {limit}";
            }
        }

        // 2. Преобразуване на конкатенация с '+' между низове в '||' (напр. FirstName + ' ' + LastName)
        result = Regex.Replace(result, @"\s*\+\s*'([^']*)'\s*\+\s*", " || '$1' || ");

        return result;
    }

    private static string? TryExecuteReferenceSql(string setupSql, string referenceQuery)
    {
        try
        {
            using var connection = new SqliteConnection("Data Source=:memory:");
            connection.Open();

            using (var setupCmd = connection.CreateCommand())
            {
                setupCmd.CommandText = setupSql;
                setupCmd.ExecuteNonQuery();
            }

            using var queryCmd = connection.CreateCommand();
            queryCmd.CommandText = TranslateTSqlToSqlite(referenceQuery);

            var sb = new StringBuilder();
            using var reader = queryCmd.ExecuteReader();
            while (reader.Read())
            {
                var rowValues = new string[reader.FieldCount];
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    rowValues[i] = reader.IsDBNull(i) ? "NULL" : reader.GetValue(i).ToString() ?? string.Empty;
                }
                sb.AppendLine(string.Join(" | ", rowValues));
            }

            return sb.ToString().Trim();
        }
        catch
        {
            return null;
        }
    }

    private static string NormalizeExampleTableRow(string row)
    {
        string cleaned = Regex.Replace(row.Trim(), @"^\d+\s*\|\s*", "");
        var parts = cleaned.Split('|').Select(p => p.Trim()).Where(p => p.Length > 0);
        return string.Join(" | ", parts);
    }

    private static async Task<string> ExtractSetupSqlFromDatabaseFileAsync(Stream dbStream, string fileName)
    {
        string ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (ext == ".sql" || ext == ".txt")
        {
            using var reader = new StreamReader(dbStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            string rawSql = await reader.ReadToEndAsync();
            return NormalizeUploadedSqlScript(rawSql);
        }

        if (ext == ".db" || ext == ".sqlite" || ext == ".sqlite3")
        {
            string tempFile = Path.Combine(Path.GetTempPath(), $"import_db_{Guid.NewGuid():N}{ext}");
            try
            {
                await using (var fs = File.Create(tempFile))
                {
                    await dbStream.CopyToAsync(fs);
                }

                var sb = new StringBuilder();
                await using var conn = new SqliteConnection($"Data Source={tempFile};Mode=ReadOnly");
                await conn.OpenAsync();

                var tables = new List<(string Name, string Sql)>();
                await using (var schemaCmd = conn.CreateCommand())
                {
                    schemaCmd.CommandText = "SELECT name, sql FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%' AND sql IS NOT NULL;";
                    await using var reader = await schemaCmd.ExecuteReaderAsync();
                    while (await reader.ReadAsync())
                    {
                        tables.Add((reader.GetString(0), reader.GetString(1)));
                    }
                }

                foreach (var (tableName, createSql) in tables)
                {
                    sb.AppendLine(createSql.TrimEnd(';') + ";");

                    await using var dataCmd = conn.CreateCommand();
                    dataCmd.CommandText = $"SELECT * FROM [{tableName}];";
                    await using var dataReader = await dataCmd.ExecuteReaderAsync();
                    while (await dataReader.ReadAsync())
                    {
                        var vals = new string[dataReader.FieldCount];
                        for (int i = 0; i < dataReader.FieldCount; i++)
                        {
                            if (dataReader.IsDBNull(i))
                            {
                                vals[i] = "NULL";
                            }
                            else
                            {
                                var val = dataReader.GetValue(i);
                                if (val is int or long or double or float or decimal)
                                {
                                    vals[i] = Convert.ToString(val, System.Globalization.CultureInfo.InvariantCulture) ?? "0";
                                }
                                else
                                {
                                    string escaped = (val.ToString() ?? string.Empty).Replace("'", "''");
                                    vals[i] = $"'{escaped}'";
                                }
                            }
                        }
                        sb.AppendLine($"INSERT INTO [{tableName}] VALUES ({string.Join(", ", vals)});");
                    }
                    sb.AppendLine();
                }

                return sb.ToString().Trim();
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    try { File.Delete(tempFile); } catch { }
                }
            }
        }

        throw new InvalidOperationException("Неподдържан формат за база данни. Използвайте .sql, .db или .sqlite файл.");
    }

    private static string NormalizeUploadedSqlScript(string sql)
{
    // Премахваме /* ... */ и -- ... коментарите от файла
    sql = Regex.Replace(sql, @"/\*.*?\*/", "", RegexOptions.Singleline);
    sql = Regex.Replace(sql, @"--[^\r\n]*", "");
        string cleaned = Regex.Replace(sql, @"^\s*(CREATE\s+DATABASE|ALTER\s+DATABASE|USE\s+\[?\w+\]?|SET\s+ANSI_NULLS.*|SET\s+QUOTED_IDENTIFIER.*|GO)\s*;?\s*$", "", RegexOptions.IgnoreCase | RegexOptions.Multiline);
        cleaned = Regex.Replace(cleaned, @"\bIDENTITY\s*\(\s*\d+\s*,\s*\d+\s*\)", "", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"\bN?VARCHAR\s*\(\s*(?:MAX|\d+)\s*\)", "TEXT", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"\bN?CHAR\s*\(\s*\d+\s*\)", "TEXT", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"\b(?:DATETIME2?|SMALLDATETIME|DATE)\b", "TEXT", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"\b(?:DECIMAL|NUMERIC|MONEY|SMALLMONEY)\s*(?:\(\s*\d+\s*(?:,\s*\d+\s*)?\))?", "REAL", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"\bBIT\b", "INT", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"\bINT\s+PRIMARY\s+KEY", "INTEGER PRIMARY KEY", RegexOptions.IgnoreCase);
        cleaned = Regex.Replace(cleaned, @"\bN'([^']*)'", "'$1'");
        cleaned = Regex.Replace(cleaned, @"\n{3,}", "\n\n");
        return cleaned.Trim();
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
