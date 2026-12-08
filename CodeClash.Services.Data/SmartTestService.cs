using System.Collections.Concurrent;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.SmartTest;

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

    public IEnumerable<SmartTestResultViewModel> GetRecentResults(int count = 20)
    {
        return ResultsStore.Values
            .OrderByDescending(r => r.SubmittedOn)
            .Take(count)
            .ToList();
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
                    q.OptionA?.Trim() ?? "Вариант A",
                    q.OptionB?.Trim() ?? "Вариант B",
                    q.OptionC?.Trim() ?? "Вариант C",
                    q.OptionD?.Trim() ?? "Вариант D"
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

        if (ratio >= 0.70)
        {
            return maxPoints;
        }
        if (ratio >= 0.40)
        {
            return Math.Max(1, maxPoints / 2);
        }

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
