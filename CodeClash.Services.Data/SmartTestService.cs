using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Text;
using System.Text.RegularExpressions;
using CodeClash.Data;
using CodeClash.Data.Models;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.SmartTest;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig;

namespace CodeClash.Services.Data;

public class SmartTestService : ISmartTestService
{
    private readonly ApplicationDbContext dbContext;

    public SmartTestService(ApplicationDbContext dbContext)
    {
        this.dbContext = dbContext;
        EnsureSeeded();
    }

    private void EnsureSeeded()
    {
        if (this.dbContext.Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true)
        {
            this.dbContext.Database.ExecuteSqlRaw(@"
                CREATE TABLE IF NOT EXISTS ""SmartTests"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SmartTests"" PRIMARY KEY AUTOINCREMENT,
                    ""Title"" TEXT NOT NULL,
                    ""Subject"" TEXT NOT NULL,
                    ""Description"" TEXT NOT NULL,
                    ""DurationMinutes"" INTEGER NOT NULL,
                    ""ShuffleQuestions"" INTEGER NOT NULL DEFAULT 0,
                    ""ShuffleOptions"" INTEGER NOT NULL DEFAULT 0,
                    ""QuestionTimeLimitSeconds"" INTEGER NULL,
                    ""OneQuestionPerPage"" INTEGER NOT NULL DEFAULT 0,
                    ""StrictMode"" INTEGER NOT NULL DEFAULT 0,
                    ""CreatedOn"" TEXT NOT NULL
                );
                CREATE TABLE IF NOT EXISTS ""SmartQuestions"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SmartQuestions"" PRIMARY KEY AUTOINCREMENT,
                    ""SmartTestId"" INTEGER NOT NULL,
                    ""Text"" TEXT NOT NULL,
                    ""CodeSnippet"" TEXT NULL,
                    ""Type"" INTEGER NOT NULL,
                    ""Points"" INTEGER NOT NULL,
                    ""OptionA"" TEXT NULL,
                    ""OptionB"" TEXT NULL,
                    ""OptionC"" TEXT NULL,
                    ""OptionD"" TEXT NULL,
                    ""CorrectOptionIndex"" INTEGER NOT NULL,
                    ""ExpectedOpenAnswer"" TEXT NOT NULL,
                    ""Explanation"" TEXT NULL,
                    CONSTRAINT ""FK_SmartQuestions_SmartTests_SmartTestId"" FOREIGN KEY (""SmartTestId"") REFERENCES ""SmartTests"" (""Id"") ON DELETE CASCADE
                );
                CREATE TABLE IF NOT EXISTS ""SmartTestAttempts"" (
                    ""Id"" TEXT NOT NULL CONSTRAINT ""PK_SmartTestAttempts"" PRIMARY KEY,
                    ""SmartTestId"" INTEGER NOT NULL,
                    ""TestTitle"" TEXT NOT NULL,
                    ""StudentName"" TEXT NOT NULL,
                    ""SubmittedOn"" TEXT NOT NULL,
                    ""TimeSpentSeconds"" INTEGER NOT NULL,
                    ""ExitAttempts"" INTEGER NOT NULL DEFAULT 0,
                    ""EarnedPoints"" INTEGER NOT NULL,
                    ""MaxPoints"" INTEGER NOT NULL,
                    ""Percentage"" REAL NOT NULL,
                    ""BulgarianGrade"" REAL NOT NULL,
                    CONSTRAINT ""FK_SmartTestAttempts_SmartTests_SmartTestId"" FOREIGN KEY (""SmartTestId"") REFERENCES ""SmartTests"" (""Id"") ON DELETE CASCADE
                );
                CREATE TABLE IF NOT EXISTS ""SmartQuestionAnswers"" (
                    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_SmartQuestionAnswers"" PRIMARY KEY AUTOINCREMENT,
                    ""SmartTestAttemptId"" TEXT NOT NULL,
                    ""Number"" INTEGER NOT NULL,
                    ""QuestionText"" TEXT NOT NULL,
                    ""CodeSnippet"" TEXT NULL,
                    ""Type"" INTEGER NOT NULL,
                    ""UserAnswer"" TEXT NOT NULL,
                    ""CorrectAnswer"" TEXT NOT NULL,
                    ""Explanation"" TEXT NULL,
                    ""EarnedPoints"" INTEGER NOT NULL,
                    ""MaxPoints"" INTEGER NOT NULL,
                    CONSTRAINT ""FK_SmartQuestionAnswers_SmartTestAttempts_SmartTestAttemptId"" FOREIGN KEY (""SmartTestAttemptId"") REFERENCES ""SmartTestAttempts"" (""Id"") ON DELETE CASCADE
                );
            ");
        }

        if (this.dbContext.SmartTests.Any())
        {
            return;
        }

        var test1 = new SmartTest
        {
            Title = "SmartTest: Основи на C# и ООП — Входно ниво",
            Subject = "Програмиране (C# / .NET 9)",
            Description = "Комбиниран електронен тест по модела на SmartTest с въпроси с избираем отговор и отворени въпроси за проверка на знанията по типове данни, LINQ и ООП.",
            DurationMinutes = 20,
            Questions = new List<SmartQuestion>
            {
                new()
                {
                    Text = "Кой модификатор за достъп в C# позволява член на клас да бъде достъпен само в самия клас и в неговите наследници?",
                    Type = SmartQuestionType.SingleChoice,
                    Points = 5,
                    OptionA = "private",
                    OptionB = "protected",
                    OptionC = "internal",
                    OptionD = "public",
                    CorrectOptionIndex = 1,
                    Explanation = "Модификаторът protected ограничава достъпа до текущия клас и производните (наследяващите) класове."
                },
                new()
                {
                    Text = "Какъв ще бъде изходът на конзолата след изпълнение на следния C# фрагмент?",
                    CodeSnippet = "var nums = new[] { 2, 4, 6, 8 };\nConsole.WriteLine(nums.Where(x => x > 4).Sum());",
                    Type = SmartQuestionType.SingleChoice,
                    Points = 5,
                    OptionA = "10",
                    OptionB = "14",
                    OptionC = "18",
                    OptionD = "20",
                    CorrectOptionIndex = 1,
                    Explanation = "Филтърът Where(x => x > 4) оставя елементите 6 и 8, чиято сума е 14."
                },
                new()
                {
                    Text = "Коя ключова дума се използва в C#, за да може метод от базов клас да бъде пренаписан (overridden) в наследник?",
                    Type = SmartQuestionType.SingleChoice,
                    Points = 5,
                    OptionA = "static",
                    OptionB = "sealed",
                    OptionC = "virtual",
                    OptionD = "readonly",
                    CorrectOptionIndex = 2,
                    Explanation = "Методът в базовия клас се маркира с virtual (или abstract), за да може да бъде пренаписан с override."
                },
                new()
                {
                    Text = "Въпрос с отворен отговор: Напишете LINQ израз или метод, с който от списък `students` (с property `Score`) се взимат само учениците с успех над 5.50.",
                    Type = SmartQuestionType.OpenAnswer,
                    Points = 10,
                    ExpectedOpenAnswer = "students.Where(s => s.Score > 5.50)",
                    Explanation = "Използва се разширяващият метод .Where(...) с ламбда израз s => s.Score > 5.50."
                },
                new()
                {
                    Text = "Въпрос с отворен отговор: Обяснете накратко каква е основната разлика между референтен тип (class) и стойностен тип (struct) в C#.",
                    Type = SmartQuestionType.OpenAnswer,
                    Points = 10,
                    ExpectedOpenAnswer = "class се съхранява в heap и се подава по референция, докато struct се съхранява в stack и се копира по стойност.",
                    Explanation = "Референтните типове (class) сочат към обект в динамичната памет (Heap), а стойностните (struct) копират самата стойност."
                }
            }
        };

        var test2 = new SmartTest
        {
            Title = "SmartTest: Релационни бази данни и SQL",
            Subject = "Бази данни (SQL)",
            Description = "Теоретичен и практически тест с избираеми и отворени въпроси върху JOIN операции, агрегатни функции и нормализация.",
            DurationMinutes = 15,
            Questions = new List<SmartQuestion>
            {
                new()
                {
                    Text = "Коя клауза в SQL се използва за филтриране на резултатите СЛЕД групиране с GROUP BY?",
                    Type = SmartQuestionType.SingleChoice,
                    Points = 5,
                    OptionA = "WHERE",
                    OptionB = "HAVING",
                    OptionC = "ORDER BY",
                    OptionD = "DISTINCT",
                    CorrectOptionIndex = 1,
                    Explanation = "WHERE филтрира редовете преди групиране, а HAVING филтрира вече групираните записи."
                },
                new()
                {
                    Text = "Какъв тип връзка (JOIN) връща всички записи от лявата таблица и съвпадащите записи от дясната (или NULL при липса на съвпадение)?",
                    Type = SmartQuestionType.SingleChoice,
                    Points = 5,
                    OptionA = "INNER JOIN",
                    OptionB = "LEFT JOIN",
                    OptionC = "CROSS JOIN",
                    OptionD = "SELF JOIN",
                    CorrectOptionIndex = 1,
                    Explanation = "LEFT OUTER JOIN (LEFT JOIN) запазва всички редове от лявата таблица."
                },
                new()
                {
                    Text = "Въпрос с отворен отговор: Напишете SQL заявка, която връща имената (`FirstName`, `LastName`) на всички служители от таблица `Employees`, чиято заплата (`Salary`) е по-голяма от 3000.",
                    Type = SmartQuestionType.OpenAnswer,
                    Points = 10,
                    ExpectedOpenAnswer = "SELECT FirstName, LastName FROM Employees WHERE Salary > 3000",
                    Explanation = "Стандартна SELECT заявка с клауза WHERE Salary > 3000."
                }
            }
        };

        this.dbContext.SmartTests.AddRange(test1, test2);
        this.dbContext.SaveChanges();
    }

    public IEnumerable<SmartTestListItemViewModel> GetAllTests()
    {
        return this.dbContext.SmartTests
            .AsNoTracking()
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
                AttemptsCount = t.Attempts.Count,
                ShuffleQuestions = t.ShuffleQuestions,
                ShuffleOptions = t.ShuffleOptions,
                QuestionTimeLimitSeconds = t.QuestionTimeLimitSeconds,
                OneQuestionPerPage = t.OneQuestionPerPage,
                StrictMode = t.StrictMode
            })
            .ToList();
    }

    public SmartTestTakeViewModel? GetTestForTaking(int testId)
    {
        var test = this.dbContext.SmartTests
            .Include(t => t.Questions)
            .AsNoTracking()
            .FirstOrDefault(t => t.Id == testId);

        if (test == null)
        {
            return null;
        }

        var orderedQuestions = test.Questions.OrderBy(q => q.Id).ToList();
        if (test.ShuffleQuestions)
        {
            orderedQuestions = orderedQuestions.OrderBy(_ => Random.Shared.Next()).ToList();
        }

        return new SmartTestTakeViewModel
        {
            Id = test.Id,
            Title = test.Title,
            Subject = test.Subject,
            Description = test.Description,
            DurationMinutes = test.DurationMinutes,
            ShuffleQuestions = test.ShuffleQuestions,
            ShuffleOptions = test.ShuffleOptions,
            QuestionTimeLimitSeconds = test.QuestionTimeLimitSeconds,
            OneQuestionPerPage = test.OneQuestionPerPage,
            StrictMode = test.StrictMode,
            MaxPoints = orderedQuestions.Sum(q => q.Points),
            Questions = orderedQuestions.Select((q, idx) =>
            {
                var rawOpts = GetOptionsList(q);
                var optItems = rawOpts
                    .Select((text, optIdx) => new SmartOptionItemViewModel { OriginalIndex = optIdx, Text = text })
                    .ToList();
                if (test.ShuffleOptions && q.Type == SmartQuestionType.SingleChoice)
                {
                    optItems = optItems.OrderBy(_ => Random.Shared.Next()).ToList();
                }

                return new SmartQuestionTakeViewModel
                {
                    Id = q.Id,
                    Number = idx + 1,
                    Text = q.Text,
                    CodeSnippet = q.CodeSnippet,
                    Type = q.Type,
                    Points = q.Points,
                    Options = rawOpts,
                    OptionItems = optItems
                };
            }).ToList()
        };
    }

    public SmartTestResultViewModel? EvaluateSubmission(SmartTestSubmissionInputModel input, string studentName)
    {
        var test = this.dbContext.SmartTests
            .Include(t => t.Questions)
            .FirstOrDefault(t => t.Id == input.TestId);

        if (test == null)
        {
            return null;
        }

        var orderedQuestions = test.Questions.OrderBy(q => q.Id).ToList();
        int totalEarned = 0;
        int totalMax = orderedQuestions.Sum(q => q.Points);
        var answers = new List<SmartQuestionAnswer>();

        for (int i = 0; i < orderedQuestions.Count; i++)
        {
            var q = orderedQuestions[i];
            input.Answers.TryGetValue(q.Id, out string? rawAnswer);
            rawAnswer = (rawAnswer ?? string.Empty).Trim();

            int earned = 0;
            string displayUserAnswer = string.IsNullOrWhiteSpace(rawAnswer) ? "(Без отговор)" : rawAnswer;
            string displayCorrectAnswer = string.Empty;

            if (q.Type == SmartQuestionType.SingleChoice)
            {
                var options = GetOptionsList(q);
                displayCorrectAnswer = q.CorrectOptionIndex >= 0 && q.CorrectOptionIndex < options.Count
                    ? options[q.CorrectOptionIndex]
                    : string.Empty;

                if (int.TryParse(rawAnswer, out int chosenIdx) && chosenIdx >= 0 && chosenIdx < options.Count)
                {
                    displayUserAnswer = options[chosenIdx];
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
            answers.Add(new SmartQuestionAnswer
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

        var attempt = new SmartTestAttempt
        {
            Id = Guid.NewGuid().ToString("N")[..10].ToUpperInvariant(),
            SmartTestId = test.Id,
            TestTitle = test.Title,
            StudentName = string.IsNullOrWhiteSpace(studentName) ? "Гост участник" : studentName,
            SubmittedOn = DateTime.Now,
            TimeSpentSeconds = Math.Max(1, input.TimeSpentSeconds),
            ExitAttempts = Math.Max(0, input.ExitAttempts),
            EarnedPoints = totalEarned,
            MaxPoints = totalMax,
            Percentage = percentage,
            BulgarianGrade = bgGrade,
            Answers = answers
        };

        this.dbContext.SmartTestAttempts.Add(attempt);
        this.dbContext.SaveChanges();

        return MapAttemptToViewModel(attempt);
    }

    public SmartTestResultViewModel? GetResultById(string attemptId)
    {
        var attempt = this.dbContext.SmartTestAttempts
            .Include(a => a.Answers)
            .AsNoTracking()
            .FirstOrDefault(a => a.Id == attemptId);

        return attempt == null ? null : MapAttemptToViewModel(attempt);
    }

    public IEnumerable<SmartTestResultViewModel> GetRecentResults(int count = 50)
    {
        return this.dbContext.SmartTestAttempts
            .Include(a => a.Answers)
            .AsNoTracking()
            .OrderByDescending(a => a.SubmittedOn)
            .Take(count)
            .ToList()
            .Select(MapAttemptToViewModel)
            .ToList();
    }

    public bool UpdateAttemptQuestionScore(string attemptId, int questionNumber, int newPoints)
    {
        var attempt = this.dbContext.SmartTestAttempts
            .Include(a => a.Answers)
            .FirstOrDefault(a => a.Id == attemptId);

        if (attempt == null)
        {
            return false;
        }

        var answer = attempt.Answers.FirstOrDefault(a => a.Number == questionNumber);
        if (answer == null)
        {
            return false;
        }

        answer.EarnedPoints = Math.Clamp(newPoints, 0, answer.MaxPoints);
        attempt.EarnedPoints = attempt.Answers.Sum(a => a.EarnedPoints);
        attempt.Percentage = attempt.MaxPoints > 0
            ? Math.Round((double)attempt.EarnedPoints / attempt.MaxPoints * 100.0, 1)
            : 0;
        attempt.BulgarianGrade = ComputeBulgarianGrade(attempt.Percentage);

        this.dbContext.SaveChanges();
        return true;
    }

    public int CreateTest(SmartTestCreateViewModel model)
    {
        var entity = new SmartTest
        {
            Title = model.Title.Trim(),
            Subject = model.Subject.Trim(),
            Description = model.Description?.Trim() ?? string.Empty,
            DurationMinutes = Math.Clamp(model.DurationMinutes, 5, 180),
            ShuffleQuestions = model.ShuffleQuestions,
            ShuffleOptions = model.ShuffleOptions,
            QuestionTimeLimitSeconds = model.QuestionTimeLimitSeconds is > 0
                ? Math.Clamp(model.QuestionTimeLimitSeconds.Value, 10, 600)
                : null,
            OneQuestionPerPage = model.OneQuestionPerPage,
            StrictMode = model.StrictMode
        };

        foreach (var q in model.Questions.Where(x => !string.IsNullOrWhiteSpace(x.Text)))
        {
            if (q.Type == SmartQuestionType.SingleChoice)
            {
                entity.Questions.Add(new SmartQuestion
                {
                    Text = q.Text.Trim(),
                    CodeSnippet = string.IsNullOrWhiteSpace(q.CodeSnippet) ? null : q.CodeSnippet.Trim(),
                    Type = SmartQuestionType.SingleChoice,
                    Points = Math.Clamp(q.Points, 1, 100),
                    OptionA = q.OptionA?.Trim() ?? "Вариант А",
                    OptionB = q.OptionB?.Trim() ?? "Вариант Б",
                    OptionC = q.OptionC?.Trim() ?? "Вариант В",
                    OptionD = q.OptionD?.Trim() ?? "Вариант Г",
                    CorrectOptionIndex = Math.Clamp(q.CorrectOptionIndex, 0, 3),
                    Explanation = q.Explanation?.Trim()
                });
            }
            else
            {
                entity.Questions.Add(new SmartQuestion
                {
                    Text = q.Text.Trim(),
                    CodeSnippet = string.IsNullOrWhiteSpace(q.CodeSnippet) ? null : q.CodeSnippet.Trim(),
                    Type = SmartQuestionType.OpenAnswer,
                    Points = Math.Clamp(q.Points, 1, 100),
                    ExpectedOpenAnswer = q.ExpectedOpenAnswer?.Trim() ?? string.Empty,
                    Explanation = q.Explanation?.Trim()
                });
            }
        }

        this.dbContext.SmartTests.Add(entity);
        this.dbContext.SaveChanges();
        return entity.Id;
    }

    public bool DeleteTest(int testId)
    {
        var test = this.dbContext.SmartTests.FirstOrDefault(t => t.Id == testId);
        if (test == null)
        {
            return false;
        }

        this.dbContext.SmartTests.Remove(test);
        this.dbContext.SaveChanges();
        return true;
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
            mainPart.Document = new DocumentFormat.OpenXml.Wordprocessing.Document();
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

    private static List<string> GetOptionsList(SmartQuestion q)
    {
        return new List<string>
        {
            q.OptionA ?? string.Empty,
            q.OptionB ?? string.Empty,
            q.OptionC ?? string.Empty,
            q.OptionD ?? string.Empty
        };
    }

    private static SmartTestResultViewModel MapAttemptToViewModel(SmartTestAttempt attempt)
    {
        return new SmartTestResultViewModel
        {
            AttemptId = attempt.Id,
            TestId = attempt.SmartTestId,
            TestTitle = attempt.TestTitle,
            StudentName = attempt.StudentName,
            SubmittedOn = attempt.SubmittedOn,
            TimeSpentSeconds = attempt.TimeSpentSeconds,
            ExitAttempts = attempt.ExitAttempts,
            EarnedPoints = attempt.EarnedPoints,
            MaxPoints = attempt.MaxPoints,
            Percentage = attempt.Percentage,
            BulgarianGrade = attempt.BulgarianGrade,
            QuestionResults = attempt.Answers
                .OrderBy(a => a.Number)
                .Select(a => new SmartQuestionResultViewModel
                {
                    Number = a.Number,
                    QuestionText = a.QuestionText,
                    CodeSnippet = a.CodeSnippet,
                    Type = a.Type,
                    UserAnswer = a.UserAnswer,
                    CorrectAnswer = a.CorrectAnswer,
                    Explanation = a.Explanation,
                    EarnedPoints = a.EarnedPoints,
                    MaxPoints = a.MaxPoints
                })
                .ToList()
        };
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
        var rawText = sb.ToString();
        // Премахваме линии с многоточия за писане (. . . . . или .....) и долни черти (_____)
        rawText = System.Text.RegularExpressions.Regex.Replace(rawText, @"(?:\.\s*){4,}", " ");
        rawText = System.Text.RegularExpressions.Regex.Replace(rawText, @"_{3,}", " ");
        // Премахваме колонтули/хедъри тип "Страница 3 ТЕСТ ПО ... ВАРИАНТ 25"
        rawText = System.Text.RegularExpressions.Regex.Replace(
            rawText,
            @"Страница\s+\d+(?:\s+ТЕСТ\s+ПО[^
]*)?",
            string.Empty,
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        // Свиваме множествените интервали
        rawText = System.Text.RegularExpressions.Regex.Replace(rawText, @"[ 	]{2,}", " ");
        // Гарантираме, че секции като "ЧАСТ 2: ..." и номера на въпроси ("23. ", "24. ") започват на нов ред
        rawText = System.Text.RegularExpressions.Regex.Replace(
            rawText,
            @"\s*(ЧАСТ\s+\d+\s*:)",
            "\n$1",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        rawText = System.Text.RegularExpressions.Regex.Replace(
            rawText,
            @"(?<=[\.\?\!])\s+(\d{1,2}\.\s+[А-ЯA-Z])",
            "\n$1");
        return rawText;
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
        normalized = Regex.Replace(normalized, @"(?i)(ПРИЛОЖЕНИЕ ЗА УЧИТЕЛЯ|КЛЮЧ С ВЕРНИТЕ ОТГОВОРИ|ЛИСТ ЗА ОТГОВОРИ НА УЧЕНИКА)", "\n$1");
        normalized = Regex.Replace(normalized, @"(Страница\s+\d+\s+от\s+\d+)", "\n$1\n");
        normalized = Regex.Replace(normalized, @"(Учебна програма по Информатика[^\n]*)", "\n$1\n");
        normalized = Regex.Replace(normalized, @"(ИНФОРМАТИКА\s+\d+\.\s*КЛАС\s+ТЕСТ:[^\n]*)", "\n$1\n");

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

        questionsPart = Regex.Replace(questionsPart, @"(?m)^.*Страница\s+\d+\s+от\s+\d+.*$", "");
        questionsPart = Regex.Replace(questionsPart, @"(?m)^.*Учебна програма по Информатика.*$", "");
        questionsPart = Regex.Replace(questionsPart, @"(?m)^.*ИНФОРМАТИКА\s+\d+\.\s*КЛАС\s+ТЕСТ:.*$", "");
        questionsPart = Regex.Replace(questionsPart, @"(?<=[\.\?\)\];\n])\s+(\d{1,2})\.\s+(?=[А-ЯA-Z„""])", "\n$1. ");

        var answerKey = ParseAnswerKey(answerKeyPart);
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
            var m = Regex.Match(line, @"^(\d{1,2})\s*(?:\|\s*)?([АБВГABCΓ]|[^\s|]+)\s*(?:\|\s*(.*))?$");
            if (m.Success && int.TryParse(m.Groups[1].Value, out int num) && num >= 1 && num <= 100)
            {
                map[num] = (m.Groups[2].Value.Trim(), m.Groups[3].Value.Trim());
                continue;
            }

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

    public SmartTestCreateViewModel? GetTestForEdit(int id)
    {
        var test = this.dbContext.SmartTests
            .Include(t => t.Questions)
            .FirstOrDefault(t => t.Id == id);

        if (test == null)
        {
            return null;
        }

        return new SmartTestCreateViewModel
        {
            Title = test.Title,
            Subject = test.Subject,
            Description = test.Description,
            DurationMinutes = test.DurationMinutes,
            ShuffleQuestions = test.ShuffleQuestions,
            ShuffleOptions = test.ShuffleOptions,
            QuestionTimeLimitSeconds = test.QuestionTimeLimitSeconds,
            OneQuestionPerPage = test.OneQuestionPerPage,
            StrictMode = test.StrictMode,
            Questions = test.Questions
                .OrderBy(q => q.Id)
                .Select(q => new SmartQuestionCreateInputModel
                {
                    Text = q.Text,
                    CodeSnippet = q.CodeSnippet,
                    Type = q.Type,
                    Points = q.Points,
                    OptionA = q.OptionA,
                    OptionB = q.OptionB,
                    OptionC = q.OptionC,
                    OptionD = q.OptionD,
                    CorrectOptionIndex = q.CorrectOptionIndex,
                    ExpectedOpenAnswer = q.ExpectedOpenAnswer,
                    Explanation = q.Explanation
                })
                .ToList()
        };
    }

    public bool UpdateTest(int id, SmartTestCreateViewModel model)
    {
        var test = this.dbContext.SmartTests
            .Include(t => t.Questions)
            .FirstOrDefault(t => t.Id == id);

        if (test == null)
        {
            return false;
        }

        test.Title = model.Title.Trim();
        test.Subject = model.Subject.Trim();
        test.Description = model.Description?.Trim() ?? string.Empty;
        test.DurationMinutes = Math.Clamp(model.DurationMinutes, 5, 180);
        test.ShuffleQuestions = model.ShuffleQuestions;
        test.ShuffleOptions = model.ShuffleOptions;
        test.QuestionTimeLimitSeconds = model.QuestionTimeLimitSeconds is > 0
            ? Math.Clamp(model.QuestionTimeLimitSeconds.Value, 10, 600)
            : null;
        test.OneQuestionPerPage = model.OneQuestionPerPage;
        test.StrictMode = model.StrictMode;

        this.dbContext.SmartQuestions.RemoveRange(test.Questions);

        if (model.Questions != null)
        {
            foreach (var q in model.Questions.Where(x => !string.IsNullOrWhiteSpace(x.Text)))
            {
                test.Questions.Add(new CodeClash.Data.Models.SmartQuestion
                {
                    Text = q.Text.Trim(),
                    CodeSnippet = string.IsNullOrWhiteSpace(q.CodeSnippet) ? null : q.CodeSnippet.Trim(),
                    Type = q.Type,
                    Points = Math.Max(1, q.Points),
                    OptionA = q.OptionA?.Trim(),
                    OptionB = q.OptionB?.Trim(),
                    OptionC = q.OptionC?.Trim(),
                    OptionD = q.OptionD?.Trim(),
                    CorrectOptionIndex = Math.Clamp(q.CorrectOptionIndex, 0, 3),
                    ExpectedOpenAnswer = q.ExpectedOpenAnswer?.Trim() ?? string.Empty,
                    Explanation = string.IsNullOrWhiteSpace(q.Explanation) ? null : q.Explanation.Trim()
                });
            }
        }

        this.dbContext.SaveChanges();
        return true;
    }

    public byte[] ExportResultsCsv()
    {
        var results = this.GetRecentResults(1000).ToList();
        using var ms = new System.IO.MemoryStream();

        using (var spreadsheet = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Create(
            ms, DocumentFormat.OpenXml.SpreadsheetDocumentType.Workbook))
        {
            var workbookPart = spreadsheet.AddWorkbookPart();
            workbookPart.Workbook = new DocumentFormat.OpenXml.Spreadsheet.Workbook();

            var worksheetPart = workbookPart.AddNewPart<DocumentFormat.OpenXml.Packaging.WorksheetPart>();
            var sheetData = new DocumentFormat.OpenXml.Spreadsheet.SheetData();
            worksheetPart.Worksheet = new DocumentFormat.OpenXml.Spreadsheet.Worksheet(sheetData);

            var sheets = workbookPart.Workbook.AppendChild(new DocumentFormat.OpenXml.Spreadsheet.Sheets());
            sheets.Append(new DocumentFormat.OpenXml.Spreadsheet.Sheet
            {
                Id = workbookPart.GetIdOfPart(worksheetPart),
                SheetId = 1,
                Name = "Резултати"
            });

            var headers = new[] { "Ученик", "Тест", "Точки", "Макс. точки", "Процент (%)", "Оценка", "Опити за излизане", "Дата" };
            var headerRow = new DocumentFormat.OpenXml.Spreadsheet.Row();
            foreach (var h in headers)
            {
                var cell = new DocumentFormat.OpenXml.Spreadsheet.Cell
                {
                    DataType = DocumentFormat.OpenXml.Spreadsheet.CellValues.InlineString,
                    InlineString = new DocumentFormat.OpenXml.Spreadsheet.InlineString(
                        new DocumentFormat.OpenXml.Spreadsheet.Text(h))
                };
                headerRow.Append(cell);
            }
            sheetData.Append(headerRow);

            foreach (var r in results)
            {
                var values = new[]
                {
                    r.StudentName ?? string.Empty,
                    r.TestTitle ?? string.Empty,
                    r.EarnedPoints.ToString(),
                    r.MaxPoints.ToString(),
                    r.Percentage.ToString("F1"),
                    r.BulgarianGrade.ToString("F2"),
                    r.ExitAttempts.ToString(),
                    r.SubmittedOn.ToString("dd.MM.yyyy HH:mm")
                };

                var row = new DocumentFormat.OpenXml.Spreadsheet.Row();
                foreach (var val in values)
                {
                    var cell = new DocumentFormat.OpenXml.Spreadsheet.Cell
                    {
                        DataType = DocumentFormat.OpenXml.Spreadsheet.CellValues.InlineString,
                        InlineString = new DocumentFormat.OpenXml.Spreadsheet.InlineString(
                            new DocumentFormat.OpenXml.Spreadsheet.Text(val))
                    };
                    row.Append(cell);
                }
                sheetData.Append(row);
            }

            workbookPart.Workbook.Save();
        }

        return ms.ToArray();
    }

    public byte[] ExportResultsPdf()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var results = this.GetRecentResults(1000).ToList();

        var document = QuestPDF.Fluent.Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(9));

                page.Header().Column(col =>
                {
                    col.Item().Text("CodeClash — Протокол с резултати от SmartTest")
                        .FontSize(15).SemiBold().FontColor(Colors.Blue.Darken3);
                    col.Item().PaddingBottom(8).Text($"Генериран на: {DateTime.Now:dd.MM.yyyy HH:mm}  |  Общо записи: {results.Count}")
                        .FontSize(9).FontColor(Colors.Grey.Darken1);
                });

                page.Content().Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2.4f); // Ученик
                        columns.RelativeColumn(3.2f); // Тест
                        columns.RelativeColumn(1.1f); // Точки
                        columns.RelativeColumn(0.9f); // %
                        columns.RelativeColumn(0.9f); // Оценка
                        columns.RelativeColumn(1.0f); // Излизания
                        columns.RelativeColumn(1.5f); // Дата
                    });

                    static IContainer HeaderCell(IContainer c) =>
                        c.Background(Colors.Blue.Darken2).Padding(5).DefaultTextStyle(x => x.FontColor(Colors.White).SemiBold());

                    table.Header(header =>
                    {
                        header.Cell().Element(HeaderCell).Text("Ученик");
                        header.Cell().Element(HeaderCell).Text("Тест");
                        header.Cell().Element(HeaderCell).AlignCenter().Text("Точки");
                        header.Cell().Element(HeaderCell).AlignCenter().Text("%");
                        header.Cell().Element(HeaderCell).AlignCenter().Text("Оценка");
                        header.Cell().Element(HeaderCell).AlignCenter().Text("Излизания");
                        header.Cell().Element(HeaderCell).AlignCenter().Text("Дата");
                    });

                    bool alt = false;
                    foreach (var r in results)
                    {
                        var bg = alt ? Colors.Grey.Lighten4 : Colors.White;
                        alt = !alt;

                        IContainer DataCell(IContainer c) =>
                            c.Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4);

                        table.Cell().Element(DataCell).Text(r.StudentName);
                        table.Cell().Element(DataCell).Text(r.TestTitle);
                        table.Cell().Element(DataCell).AlignCenter().Text($"{r.EarnedPoints} / {r.MaxPoints}");
                        table.Cell().Element(DataCell).AlignCenter().Text($"{r.Percentage:F1}%");
                        table.Cell().Element(DataCell).AlignCenter().Text($"{r.BulgarianGrade:F2}").SemiBold();
                        table.Cell().Element(DataCell).AlignCenter().Text(r.ExitAttempts.ToString());
                        table.Cell().Element(DataCell).AlignCenter().Text(r.SubmittedOn.ToString("dd.MM.yyyy HH:mm"));
                    }
                });

                page.Footer().AlignRight().Text(x =>
                {
                    x.Span("Страница ");
                    x.CurrentPageNumber();
                    x.Span(" от ");
                    x.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }
}
