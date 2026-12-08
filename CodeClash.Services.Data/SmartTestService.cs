using System.Collections.Concurrent;
using System.Text;
using System.Text.RegularExpressions;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.SmartTest;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using UglyToad.PdfPig;

namespace CodeClash.Services.Data;

public class SmartTestService : ISmartTestService
{
    private class SmartTestEntity
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public List<SmartQuestionEntity> Questions { get; set; } = new();
    }

    private class SmartQuestionEntity
    {
        public int Id { get; set; }
        public string Text { get; set; } = string.Empty;
        public string? CodeSnippet { get; set; }
        public SmartQuestionType Type { get; set; }
        public int Points { get; set; }
        public List<string> Options { get; set; } = new();
        public int CorrectOptionIndex { get; set; }
        public string ExpectedOpenAnswer { get; set; } = string.Empty;
        public string? Explanation { get; set; }
    }

    private static readonly ConcurrentDictionary<int, SmartTestEntity> TestsStore = new();
    private static readonly ConcurrentDictionary<string, SmartTestResultViewModel> ResultsStore = new();
    private static int nextTestId = 3;
    private static int nextQuestionId = 100;
    private static readonly object SeedLock = new();
    private static bool isSeeded = false;

    public SmartTestService()
    {
        EnsureSeeded();
    }

    private static void EnsureSeeded()
    {
        if (isSeeded) return;
        lock (SeedLock)
        {
            if (isSeeded) return;

            TestsStore[1] = new SmartTestEntity
            {
                Id = 1,
                Title = "SmartTest: Основи на C# и ООП — Входно ниво",
                Subject = "Програмиране (C# / .NET 9)",
                Description = "Комбиниран електронен тест по модела на SmartTest с въпроси с избираем отговор и отворени въпроси за проверка на знанията по типове данни, LINQ и ООП.",
                DurationMinutes = 20,
                Questions = new List<SmartQuestionEntity>
                {
                    new()
                    {
                        Id = 1,
                        Text = "Кой модификатор за достъп в C# позволява член на клас да бъде достъпен само в самия клас и в неговите наследници?",
                        Type = SmartQuestionType.SingleChoice,
                        Points = 5,
                        Options = new List<string> { "private", "protected", "internal", "public" },
                        CorrectOptionIndex = 1,
                        Explanation = "Модификаторът protected ограничава достъпа до текущия клас и производните (наследяващите) класове."
                    },
                    new()
                    {
                        Id = 2,
                        Text = "Какъв ще бъде изходът на конзолата след изпълнение на следния C# фрагмент?",
                        CodeSnippet = "var nums = new[] { 2, 4, 6, 8 };\nConsole.WriteLine(nums.Where(x => x > 4).Sum());",
                        Type = SmartQuestionType.SingleChoice,
                        Points = 5,
                        Options = new List<string> { "10", "14", "18", "20" },
                        CorrectOptionIndex = 1,
                        Explanation = "Филтърът Where(x => x > 4) оставя елементите 6 и 8, чиято сума е 14."
                    },
                    new()
                    {
                        Id = 3,
                        Text = "Коя ключова дума се използва в C#, за да може метод от базов клас да бъде пренаписан (overridden) в наследник?",
                        Type = SmartQuestionType.SingleChoice,
                        Points = 5,
                        Options = new List<string> { "static", "sealed", "virtual", "readonly" },
                        CorrectOptionIndex = 2,
                        Explanation = "Методът в базовия клас се маркира с virtual (или abstract), за да може да бъде пренаписан с override."
                    },
                    new()
                    {
                        Id = 4,
                        Text = "Въпрос с отворен отговор: Напишете LINQ израз или метод, с който от списък `students` (с property `Score`) се взимат само учениците с успех над 5.50.",
                        Type = SmartQuestionType.OpenAnswer,
                        Points = 10,
                        ExpectedOpenAnswer = "students.Where(s => s.Score > 5.50)",
                        Explanation = "Използва се разширяващият метод .Where(...) с ламбда израз s => s.Score > 5.50."
                    },
                    new()
                    {
                        Id = 5,
                        Text = "Въпрос с отворен отговор: Обяснете накратко каква е основната разлика между референтен тип (class) и стойностен тип (struct) в C#.",
                        Type = SmartQuestionType.OpenAnswer,
                        Points = 10,
                        ExpectedOpenAnswer = "class се съхранява в heap и се подава по референция, докато struct се съхранява в stack и се копира по стойност.",
                        Explanation = "Референтните типове (class) сочат към обект в динамичната памет (Heap), а стойностните (struct) копират самата стойност."
                    }
                }
            };

            TestsStore[2] = new SmartTestEntity
            {
                Id = 2,
                Title = "SmartTest: Релационни бази данни и SQL",
                Subject = "Бази данни (SQL)",
                Description = "Теоретичен и практически тест с избираеми и отворени въпроси върху JOIN операции, агрегатни функции и нормализация.",
                DurationMinutes = 15,
                Questions = new List<SmartQuestionEntity>
                {
                    new()
                    {
                        Id = 6,
                        Text = "Коя клауза в SQL се използва за филтриране на резултатите СЛЕД групиране с GROUP BY?",
                        Type = SmartQuestionType.SingleChoice,
                        Points = 5,
                        Options = new List<string> { "WHERE", "HAVING", "ORDER BY", "DISTINCT" },
                        CorrectOptionIndex = 1,
                        Explanation = "WHERE филтрира редовете преди групиране, а HAVING филтрира вече групираните записи."
                    },
                    new()
                    {
                        Id = 7,
                        Text = "Какъв тип връзка (JOIN) връща всички записи от лявата таблица и съвпадащите записи от дясната (или NULL при липса на съвпадение)?",
                        Type = SmartQuestionType.SingleChoice,
                        Points = 5,
                        Options = new List<string> { "INNER JOIN", "LEFT JOIN", "CROSS JOIN", "SELF JOIN" },
                        CorrectOptionIndex = 1,
                        Explanation = "LEFT OUTER JOIN (LEFT JOIN) запазва всички редове от лявата таблица."
                    },
                    new()
                    {
                        Id = 8,
                        Text = "Въпрос с отворен отговор: Напишете SQL заявка, която връща имената (`FirstName`, `LastName`) на всички служители от таблица `Employees`, чиято заплата (`Salary`) е по-голяма от 3000.",
                        Type = SmartQuestionType.OpenAnswer,
                        Points = 10,
                        ExpectedOpenAnswer = "SELECT FirstName, LastName FROM Employees WHERE Salary > 3000",
                        Explanation = "Стандартна SELECT заявка с клауза WHERE Salary > 3000."
                    }
                }
            };

            isSeeded = true;
        }
    }

    public IEnumerable<SmartTestListItemViewModel> GetAllTests()
    {
        return TestsStore.Values
            .OrderBy(t => t.Id)
            .Select(t => new SmartTestListItemViewModel
            {
                Id = t.Id,
                Title = t.Title,
                Subject = t.Subject,
                Description = t.Description,
                DurationMinutes = t.DurationMinutes,
                QuestionsCount = t.Questions.Count,
                MaxPoints = t.Questions.Sum(q => q.Points),
                AttemptsCount = ResultsStore.Values.Count(r => r.TestId == t.Id)
            })
            .ToList();
    }

    public SmartTestTakeViewModel? GetTestForTaking(int testId)
    {
        if (!TestsStore.TryGetValue(testId, out var test))
        {
            return null;
        }

        return new SmartTestTakeViewModel
        {
            Id = test.Id,
            Title = test.Title,
            Subject = test.Subject,
            Description = test.Description,
            DurationMinutes = test.DurationMinutes,
            MaxPoints = test.Questions.Sum(q => q.Points),
            Questions = test.Questions.Select((q, idx) => new SmartQuestionTakeViewModel
            {
                Id = q.Id,
                Number = idx + 1,
                Text = q.Text,
                CodeSnippet = q.CodeSnippet,
                Type = q.Type,
                Points = q.Points,
                Options = q.Options.ToList()
            }).ToList()
        };
    }

    public SmartTestResultViewModel? EvaluateSubmission(SmartTestSubmissionInputModel input, string studentName)
    {
        if (!TestsStore.TryGetValue(input.TestId, out var test))
        {
            return null;
        }

        int totalEarned = 0;
        int totalMax = test.Questions.Sum(q => q.Points);
        var results = new List<SmartQuestionResultViewModel>();

        for (int i = 0; i < test.Questions.Count; i++)
        {
            var q = test.Questions[i];
            input.Answers.TryGetValue(q.Id, out string? rawAnswer);
            rawAnswer = (rawAnswer ?? string.Empty).Trim();

            int earned = 0;
            string displayUserAnswer = string.IsNullOrWhiteSpace(rawAnswer) ? "(Без отговор)" : rawAnswer;
            string displayCorrectAnswer = string.Empty;

            if (q.Type == SmartQuestionType.SingleChoice)
            {
                displayCorrectAnswer = q.CorrectOptionIndex >= 0 && q.CorrectOptionIndex < q.Options.Count
                    ? q.Options[q.CorrectOptionIndex]
                    : string.Empty;

                if (int.TryParse(rawAnswer, out int chosenIdx) && chosenIdx >= 0 && chosenIdx < q.Options.Count)
                {
                    displayUserAnswer = q.Options[chosenIdx];
                    if (chosenIdx == q.CorrectOptionIndex)
                    {
                        earned = q.Points;
                    }
                }
            }
            else
            {
                displayCorrectAnswer = q.ExpectedOpenAnswer;
                earned = EvaluateOpenAnswer(rawAnswer, q.ExpectedOpenAnswer, q.Points);
            }

            totalEarned += earned;
            results.Add(new SmartQuestionResultViewModel
            {
                Number = i + 1,
                QuestionText = q.Text,
                CodeSnippet = q.CodeSnippet,
                Type = q.Type,
                UserAnswer = displayUserAnswer,
                CorrectAnswer = displayCorrectAnswer,
                Explanation = q.Explanation,
                EarnedPoints = earned,
                MaxPoints = q.Points
            });
        }

        double percentage = totalMax > 0 ? Math.Round((double)totalEarned / totalMax * 100.0, 1) : 0;
        double bgGrade = ComputeBulgarianGrade(percentage);

        var attempt = new SmartTestResultViewModel
        {
            AttemptId = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant(),
            TestId = test.Id,
            TestTitle = test.Title,
            StudentName = string.IsNullOrWhiteSpace(studentName) ? "Гост участник" : studentName,
            SubmittedOn = DateTime.Now,
            TimeSpentSeconds = Math.Max(1, input.TimeSpentSeconds),
            EarnedPoints = totalEarned,
            MaxPoints = totalMax,
            Percentage = percentage,
            BulgarianGrade = bgGrade,
            QuestionResults = results
        };

        ResultsStore[attempt.AttemptId] = attempt;
        return attempt;
    }

    public SmartTestResultViewModel? GetResultById(string attemptId)
    {
        ResultsStore.TryGetValue(attemptId, out var res);
        return res;
    }

    public IEnumerable<SmartTestResultViewModel> GetRecentResults(int count = 50)
    {
        return ResultsStore.Values
            .OrderByDescending(r => r.SubmittedOn)
            .Take(count)
            .ToList();
    }

    public bool UpdateAttemptQuestionScore(string attemptId, int questionNumber, int newPoints)
    {
        if (!ResultsStore.TryGetValue(attemptId, out var attempt))
        {
            return false;
        }

        var qRes = attempt.QuestionResults.FirstOrDefault(q => q.Number == questionNumber);
        if (qRes == null)
        {
            return false;
        }

        qRes.EarnedPoints = Math.Clamp(newPoints, 0, qRes.MaxPoints);
        attempt.EarnedPoints = attempt.QuestionResults.Sum(q => q.EarnedPoints);
        attempt.Percentage = attempt.MaxPoints > 0
            ? Math.Round((double)attempt.EarnedPoints / attempt.MaxPoints * 100.0, 1)
            : 0;
        attempt.BulgarianGrade = ComputeBulgarianGrade(attempt.Percentage);
        return true;
    }

    public int CreateTest(SmartTestCreateViewModel model)
    {
        int id = Interlocked.Increment(ref nextTestId);
        var entity = new SmartTestEntity
        {
            Id = id,
            Title = model.Title.Trim(),
            Subject = model.Subject.Trim(),
            Description = model.Description?.Trim() ?? string.Empty,
            DurationMinutes = Math.Clamp(model.DurationMinutes, 5, 180)
        };

        foreach (var q in model.Questions.Where(x => !string.IsNullOrWhiteSpace(x.Text)))
        {
            int qId = Interlocked.Increment(ref nextQuestionId);
            if (q.Type == SmartQuestionType.SingleChoice)
            {
                var opts = new List<string>
                {
                    q.OptionA?.Trim() ?? "Вариант А",
                    q.OptionB?.Trim() ?? "Вариант Б",
                    q.OptionC?.Trim() ?? "Вариант В",
                    q.OptionD?.Trim() ?? "Вариант Г"
                };

                entity.Questions.Add(new SmartQuestionEntity
                {
                    Id = qId,
                    Text = q.Text.Trim(),
                    CodeSnippet = string.IsNullOrWhiteSpace(q.CodeSnippet) ? null : q.CodeSnippet.Trim(),
                    Type = SmartQuestionType.SingleChoice,
                    Points = Math.Clamp(q.Points, 1, 100),
                    Options = opts,
                    CorrectOptionIndex = Math.Clamp(q.CorrectOptionIndex, 0, 3),
                    Explanation = q.Explanation?.Trim()
                });
            }
            else
            {
                entity.Questions.Add(new SmartQuestionEntity
                {
                    Id = qId,
                    Text = q.Text.Trim(),
                    CodeSnippet = string.IsNullOrWhiteSpace(q.CodeSnippet) ? null : q.CodeSnippet.Trim(),
                    Type = SmartQuestionType.OpenAnswer,
                    Points = Math.Clamp(q.Points, 1, 100),
                    ExpectedOpenAnswer = q.ExpectedOpenAnswer?.Trim() ?? string.Empty,
                    Explanation = q.Explanation?.Trim()
                });
            }
        }

        TestsStore[id] = entity;
        return id;
    }

    public bool DeleteTest(int testId)
    {
        return TestsStore.TryRemove(testId, out _);
    }

    public async Task<SmartTestCreateViewModel> ParseTestFromDocumentAsync(Stream stream, string fileName)
    {
        string ext = Path.GetExtension(fileName).ToLowerInvariant();
        string rawText = ext switch
        {
            ".pdf" => ExtractTextFromPdf(stream),
            ".docx" => ExtractTextFromDocx(stream),
            _ => await ExtractTextFromPlainAsync(stream)
        };

        return ParseSmartTestText(rawText, Path.GetFileNameWithoutExtension(fileName));
    }

    public byte[] GenerateSampleTestDocxTemplate()
    {
        using var ms = new MemoryStream();
        using (var doc = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document, true))
        {
            var mainPart = doc.AddMainDocumentPart();
            mainPart.Document = new Document();
            var body = mainPart.Document.AppendChild(new Body());

            void AddLine(string text, bool bold = false)
            {
                var p = new Paragraph();
                var r = new Run();
                if (bold) r.RunProperties = new RunProperties(new Bold());
                r.Append(new Text(text));
                p.Append(r);
                body.Append(p);
            }

            AddLine("ТЕСТ: ОСНОВИ НА ПРОГРАМИРАНЕТО (C#)", true);
            AddLine("Време за работа: 25 минути");
            AddLine("1. Кой тип данни в C# съхранява цели числа?");
            AddLine("[ ] А) string");
            AddLine("[ ] Б) int");
            AddLine("[ ] В) double");
            AddLine("[ ] Г) bool");
            AddLine("2. Напишете цикъл или LINQ израз, който сумира числата в масив arr (отворен отговор).");
            AddLine("Отговор: arr.Sum()");
            AddLine("");
            AddLine("КЛЮЧ С ВЕРНИТЕ ОТГОВОРИ", true);
            AddLine("1 | Б | Тип int се използва за цели числа.");
            AddLine("2 | arr.Sum() | Използва се методът Sum().");

            mainPart.Document.Save();
        }
        return ms.ToArray();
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
            // Групираме думите по Y-координата, за да запазим реалните нови редове от PDF документа
            var words = page.GetWords().ToList();
            if (words.Count > 0)
            {
                var lines = words
                    .GroupBy(w => Math.Round(w.BoundingBox.Bottom / 4.0) * 4.0)
                    .OrderByDescending(g => g.Key);

                foreach (var lineGroup in lines)
                {
                    var lineText = string.Join(" ", lineGroup.OrderBy(w => w.BoundingBox.Left).Select(w => w.Text));
                    sb.AppendLine(lineText);
                }
            }
            else
            {
                sb.AppendLine(page.Text);
            }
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
        if (body != null)
        {
            foreach (var elem in body.ChildElements)
            {
                if (elem is Paragraph p)
                {
                    sb.AppendLine(p.InnerText);
                }
                else if (elem is Table tbl)
                {
                    foreach (var row in tbl.Elements<TableRow>())
                    {
                        var cells = row.Elements<TableCell>().Select(c => c.InnerText.Trim());
                        sb.AppendLine(string.Join(" | ", cells));
                    }
                }
            }
        }
        return sb.ToString();
    }

    private static async Task<string> ExtractTextFromPlainAsync(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        return await reader.ReadToEndAsync();
    }

    private static SmartTestCreateViewModel ParseSmartTestText(string rawText, string fallbackTitle)
    {
        string normalized = rawText.Replace("\r\n", "\n").Replace("\r", "\n");

        // Реконструираме нови редове преди заглавия и ключови секции, в случай че PDF екстрактът е слял редовете
        normalized = Regex.Replace(normalized, @"(?i)(ПРИЛОЖЕНИЕ ЗА УЧИТЕЛЯ|КЛЮЧ С ВЕРНИТЕ ОТГОВОРИ|ЛИСТ ЗА ОТГОВОРИ НА УЧЕНИКА)", "\n$1");
        normalized = Regex.Replace(normalized, @"(Страница\s+\d+\s+от\s+\d+)", "\n$1\n");
        normalized = Regex.Replace(normalized, @"(Учебна програма по Информатика[^\n]*)", "\n$1\n");
        normalized = Regex.Replace(normalized, @"(ИНФОРМАТИКА\s+\d+\.\s*КЛАС\s+ТЕСТ:[^\n]*)", "\n$1\n");

        // 1. Извличане на заглавие и време за работа
        string title = $"SmartTest: {fallbackTitle}";
        var titleMatch = Regex.Match(normalized, @"(?:ТЕСТ|TEST)\s*:\s*([^\n]+)", RegexOptions.IgnoreCase);
        if (titleMatch.Success)
        {
            string candidateTitle = titleMatch.Groups[1].Value.Trim();
            int cutIdx = candidateTitle.IndexOf("Име на ученика", StringComparison.OrdinalIgnoreCase);
            if (cutIdx > 0) candidateTitle = candidateTitle[..cutIdx].Trim();
            if (!string.IsNullOrWhiteSpace(candidateTitle))
            {
                title = candidateTitle;
            }
        }

        int duration = 30;
        var timeMatch = Regex.Match(normalized, @"Време за работа\s*:\s*(\d+)", RegexOptions.IgnoreCase);
        if (timeMatch.Success && int.TryParse(timeMatch.Groups[1].Value, out int parsedMinutes))
        {
            duration = Math.Clamp(parsedMinutes, 5, 180);
        }

        // 2. Разделяне на тялото с въпроси от "ЛИСТ ЗА ОТГОВОРИ" / "ПРИЛОЖЕНИЕ ЗА УЧИТЕЛЯ: КЛЮЧ"
        string questionsPart = normalized;
        string answerKeyPart = string.Empty;

        var keySplitMatch = Regex.Match(normalized, @"(?i)(?:ПРИЛОЖЕНИЕ ЗА УЧИТЕЛЯ|КЛЮЧ С ВЕРНИТЕ ОТГОВОРИ|ОТГОВОРИ И КРИТЕРИИ)");
        if (keySplitMatch.Success)
        {
            questionsPart = normalized[..keySplitMatch.Index];
            answerKeyPart = normalized[keySplitMatch.Index..];
        }

        var sheetMatch = Regex.Match(questionsPart, @"(?i)ЛИСТ ЗА ОТГОВОРИ НА УЧЕНИКА");
        if (sheetMatch.Success)
        {
            questionsPart = questionsPart[..sheetMatch.Index];
        }

        // Почистване на колонтитули от PDF страници
        questionsPart = Regex.Replace(questionsPart, @"(?m)^.*Страница\s+\d+\s+от\s+\d+.*$", "");
        questionsPart = Regex.Replace(questionsPart, @"(?m)^.*Учебна програма по Информатика.*$", "");
        questionsPart = Regex.Replace(questionsPart, @"(?m)^.*ИНФОРМАТИКА\s+\d+\.\s*КЛАС\s+ТЕСТ:.*$", "");

        // Гарантираме нов ред преди всеки номер на въпрос (1. , 2. , ... 99. ) след край на изречение/вариант
        questionsPart = Regex.Replace(questionsPart, @"(?<=[\.\?\)\];\n])\s+(\d{1,2})\.\s+(?=[А-ЯA-Z„""])", "\n$1. ");

        // 3. Извличане на ключа с верните отговори
        var answerKey = ParseAnswerKey(answerKeyPart);

        // 4. Разделяне на въпросите по номерация: "1. ...", "2. ..."
        var qMatches = Regex.Matches(questionsPart, @"(?m)^\s*(\d{1,2})\.\s+(.+)$");
        var questions = new List<SmartQuestionCreateInputModel>();

        for (int i = 0; i < qMatches.Count; i++)
        {
            int qNum = int.Parse(qMatches[i].Groups[1].Value);
            int startIdx = qMatches[i].Index + qMatches[i].Groups[1].Length + 2;
            int endIdx = (i + 1 < qMatches.Count) ? qMatches[i + 1].Index : questionsPart.Length;
            string block = questionsPart[startIdx..endIdx].Trim();

            var parsedQ = ParseSingleQuestionBlock(qNum, block, answerKey);
            if (parsedQ != null)
            {
                questions.Add(parsedQ);
            }
        }

        return new SmartTestCreateViewModel
        {
            Title = title,
            Subject = "Информатика и ИТ",
            Description = $"Автоматично импортиран тест от документ ({questions.Count} въпроса).",
            DurationMinutes = duration,
            Questions = questions
        };
    }

    private static Dictionary<int, (string Answer, string Explanation)> ParseAnswerKey(string keySection)
    {
        var map = new Dictionary<int, (string, string)>();
        if (string.IsNullOrWhiteSpace(keySection))
        {
            return map;
        }

        var lines = keySection.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();

            // Вариант А: "1 | В | Тема | Обосновка" или "1 В Тема..."
            var m = Regex.Match(line, @"^(\d{1,2})\s*(?:\|\s*)?([АБВГABCΓ]|[^\s|]+)\s*(?:\|\s*(.*))?$");
            if (m.Success && int.TryParse(m.Groups[1].Value, out int num) && num >= 1 && num <= 100)
            {
                string ans = m.Groups[2].Value.Trim();
                string rest = m.Groups[3].Value.Trim();
                map[num] = (ans, rest);
                continue;
            }

            // Вариант Б (таблица в PDF): номерът е сам на ред "1", на следващия ред е "| В" или "В"
            if (int.TryParse(line, out int loneNum) && loneNum >= 1 && loneNum <= 100 && i + 1 < lines.Length)
            {
                string nextLine = lines[i + 1].Trim().TrimStart('|').Trim();
                if (nextLine.Length > 0)
                {
                    string ansToken = nextLine.Split(new[] { ' ', '|' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
                    string expl = (i + 3 < lines.Length) ? lines[i + 3].Trim().TrimStart('|').Trim() : string.Empty;
                    if (!string.IsNullOrWhiteSpace(ansToken))
                    {
                        map[loneNum] = (ansToken, expl);
                    }
                }
            }
        }

        return map;
    }

    private static SmartQuestionCreateInputModel? ParseSingleQuestionBlock(
        int qNum,
        string block,
        Dictionary<int, (string Answer, string Explanation)> answerKey)
    {
        string cleaned = Regex.Replace(block, @"\[\s*\]", " ");
        cleaned = Regex.Replace(cleaned, @"(?m)^\s*\[\s*$", " ");
        cleaned = Regex.Replace(cleaned, @"(?m)^\s*\]\s*$", " ");

        // Нормализираме случай от PDF като "[ ] \n ) myCar.Drive(100);" -> "Г) myCar.Drive(100);"
        cleaned = Regex.Replace(cleaned, @"(?m)^\s*\)\s+", "Г) ");
        cleaned = Regex.Replace(cleaned, @"\s+\)\s+(?=myCar)", "\nГ) ");

        var optRegex = new Regex(@"(?:^|\n|\s)([АБВГABCΓ])\)\s*", RegexOptions.Multiline);
        var optMatches = optRegex.Matches(cleaned);

        answerKey.TryGetValue(qNum, out var keyEntry);

        if (optMatches.Count >= 2)
        {
            string questionText = Regex.Replace(cleaned[..optMatches[0].Index].Trim(), @"\s+", " ");
            var options = new List<string> { "", "", "", "" };

            for (int i = 0; i < optMatches.Count; i++)
            {
                char letter = char.ToUpperInvariant(optMatches[i].Groups[1].Value[0]);
                int optIdx = MapLetterToOptionIndex(letter, i);

                int valStart = optMatches[i].Index + optMatches[i].Length;
                int valEnd = (i + 1 < optMatches.Count) ? optMatches[i + 1].Index : cleaned.Length;
                string optText = Regex.Replace(cleaned[valStart..valEnd].Trim(), @"\s+", " ");

                if (optIdx >= 0 && optIdx < 4)
                {
                    options[optIdx] = optText;
                }
            }

            int correctIdx = 0;
            if (!string.IsNullOrWhiteSpace(keyEntry.Answer))
            {
                char ansChar = char.ToUpperInvariant(keyEntry.Answer.Trim()[0]);
                int mapped = MapLetterToOptionIndex(ansChar, -1);
                if (mapped >= 0 && mapped < 4)
                {
                    correctIdx = mapped;
                }
            }

            return new SmartQuestionCreateInputModel
            {
                Text = questionText,
                Type = SmartQuestionType.SingleChoice,
                Points = 1,
                OptionA = options[0],
                OptionB = options[1],
                OptionC = options[2],
                OptionD = options[3],
                CorrectOptionIndex = correctIdx,
                Explanation = keyEntry.Explanation
            };
        }

        // Въпрос с отворен отговор
        string openText = cleaned;
        string expectedOpen = keyEntry.Answer ?? string.Empty;

        var inlineAnsMatch = Regex.Match(cleaned, @"(?im)^(?:Отговор|Еталон|Answer)\s*:\s*(.+)$");
        if (inlineAnsMatch.Success)
        {
            expectedOpen = inlineAnsMatch.Groups[1].Value.Trim();
            openText = cleaned[..inlineAnsMatch.Index].Trim();
        }

        openText = Regex.Replace(openText, @"\s+", " ").Trim();
        if (string.IsNullOrWhiteSpace(openText))
        {
            return null;
        }

        return new SmartQuestionCreateInputModel
        {
            Text = openText,
            Type = SmartQuestionType.OpenAnswer,
            Points = 5,
            ExpectedOpenAnswer = expectedOpen,
            Explanation = keyEntry.Explanation
        };
    }

    private static int MapLetterToOptionIndex(char letter, int fallback)
    {
        return letter switch
        {
            'А' or 'A' => 0,
            'Б' or 'B' => 1,
            'В' or 'C' => 2,
            'Г' or 'D' or 'Γ' => 3,
            _ => fallback
        };
    }

    private static int EvaluateOpenAnswer(string userAnswer, string expectedAnswer, int maxPoints)
    {
        if (string.IsNullOrWhiteSpace(userAnswer) || string.IsNullOrWhiteSpace(expectedAnswer))
        {
            return 0;
        }

        string normUser = NormalizeTokenText(userAnswer);
        string normExpected = NormalizeTokenText(expectedAnswer);

        if (normUser == normExpected || normUser.Contains(normExpected))
        {
            return maxPoints;
        }

        var stopWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "the", "and", "from", "into", "that", "with", "for", "се", "на", "в", "и", "от", "за", "по", "с", "че", "е", "са"
        };

        var keywords = expectedAnswer
            .Split(new[] { ' ', ',', '.', ';', '(', ')', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(w => w.Trim().ToLowerInvariant())
            .Where(w => w.Length >= 3 && !stopWords.Contains(w))
            .Distinct()
            .ToList();

        if (keywords.Count == 0)
        {
            return 0;
        }

        string lowerUser = userAnswer.ToLowerInvariant();
        int matched = keywords.Count(k => lowerUser.Contains(k));
        double ratio = (double)matched / keywords.Count;

        if (ratio >= 0.70) return maxPoints;
        if (ratio >= 0.40) return Math.Max(1, maxPoints / 2);

        return 0;
    }

    private static string NormalizeTokenText(string text)
    {
        return string.Join(" ", text
            .Trim()
            .ToLowerInvariant()
            .Split(new[] { ' ', '\n', '\r', '\t', ';' }, StringSplitOptions.RemoveEmptyEntries));
    }

    private static double ComputeBulgarianGrade(double percentage)
    {
        if (percentage < 50.0) return 2.00;
        double grade = 3.00 + ((percentage - 50.0) / 50.0) * 3.00;
        return Math.Round(Math.Clamp(grade, 2.00, 6.00), 2);
    }
}
