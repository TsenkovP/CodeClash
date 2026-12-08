using System.Diagnostics;
using System.Text;
using CodeClash.Common.Enums;
using CodeClash.Data;
using CodeClash.Data.Models;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Services.Data.Security;
using CodeClash.Web.ViewModels.Arena;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CodeClash.Services.Data;

public class ArenaService : IArenaService
{
    private const int MaxOutputCharacters = 65_536;
    private const int MaxSqlRows = 5_000;

    private static readonly Lazy<IReadOnlyList<MetadataReference>> DefaultReferences = new(() =>
    {
        var trustedAssemblies = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES"))?
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            ?? Array.Empty<string>();

        var allowedPrefixes = new[]
        {
            "System.Private.CoreLib",
            "System.Runtime",
            "System.Console",
            "System.Linq",
            "System.Collections",
            "System.Text.RegularExpressions",
            "System.Numerics",
            "netstandard"
        };

        return trustedAssemblies
            .Where(path =>
            {
                string fileName = Path.GetFileNameWithoutExtension(path);
                return allowedPrefixes.Any(prefix =>
                    fileName.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
                    fileName.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase));
            })
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToList();
    });

    private readonly ApplicationDbContext dbContext;

    public ArenaService(ApplicationDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<IEnumerable<CodingProblemListViewModel>> GetAllProblemsAsync(string? userId, bool includeHidden = false)
    {
        var query = this.dbContext.CodingProblems
            .AsNoTracking()
            .Include(p => p.Competition)
            .Include(p => p.Submissions)
            .AsQueryable();

        if (!includeHidden)
        {
            query = query.Where(p => p.IsPublished);
        }

        var problems = await query
            .OrderBy(p => p.Id)
            .ToListAsync();

        return problems.Select(p =>
        {
            var userSubs = userId != null
                ? p.Submissions.Where(s => s.UserId == userId).ToList()
                : new List<CodeSubmission>();

            int bestPoints = userSubs.Any() ? userSubs.Max(s => s.EarnedPoints) : 0;

            return new CodingProblemListViewModel
            {
                Id = p.Id,
                Title = p.Title,
                Language = p.Language,
                MaxPoints = p.MaxPoints,
                CompetitionTitle = p.Competition?.Title,
                BestUserPoints = bestPoints,
                IsSolved = userSubs.Any(s => s.Status == SubmissionStatus.Accepted),
                IsPublished = p.IsPublished
            };
        });
    }

    private static TimeZoneInfo GetSofiaTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Sofia"); }
        catch { return TimeZoneInfo.FindSystemTimeZoneById("FLE Standard Time"); }
    }

    private static DateTime ToSofiaUtc(DateTime localSofiaTime)
    {
        var unspecified = DateTime.SpecifyKind(localSofiaTime, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(unspecified, GetSofiaTimeZone());
    }

    public async Task<CodingProblemSolveViewModel?> GetProblemForSolveAsync(int id, string? userId, bool includeHidden = false)
    {
        var problem = await this.dbContext.CodingProblems
            .AsNoTracking()
            .Include(p => p.Competition)
            .Include(p => p.TestCases)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (problem == null || (!problem.IsPublished && !includeHidden))
        {
            return null;
        }

        var history = new List<CodeSubmissionHistoryViewModel>();
        if (!string.IsNullOrEmpty(userId))
        {
            history = await this.dbContext.CodeSubmissions
                .AsNoTracking()
                .Where(s => s.CodingProblemId == id && s.UserId == userId)
                .OrderByDescending(s => s.SubmittedOn)
                .Take(10)
                .Select(s => new CodeSubmissionHistoryViewModel
                {
                    Id = s.Id,
                    Status = s.Status,
                    PassedTests = s.PassedTests,
                    TotalTests = s.TotalTests,
                    EarnedPoints = s.EarnedPoints,
                    ExecutionTimeMs = s.ExecutionTimeMs,
                    FeedbackMessage = s.FeedbackMessage,
                    SubmittedOn = s.SubmittedOn
                })
                .ToListAsync();
        }

        return new CodingProblemSolveViewModel
        {
            Id = problem.Id,
            Title = problem.Title,
            Description = problem.Description,
            Language = problem.Language,
            MaxPoints = problem.MaxPoints,
            TimeLimitMs = problem.TimeLimitMs,
            SetupSqlScript = problem.SetupSqlScript,
            CompetitionTitle = problem.Competition?.Title,
            CompetitionStartUtc = problem.Competition?.EndDate != null ? ToSofiaUtc(problem.Competition.EventDate) : null,
            CompetitionEndUtc = problem.Competition?.EndDate != null ? ToSofiaUtc(problem.Competition.EndDate.Value) : null,
            SourceCode = problem.StarterCode,
            SampleTests = problem.TestCases
                .Where(t => t.IsSample)
                .Select(t => new SampleTestViewModel
                {
                    Input = t.Input,
                    ExpectedOutput = t.ExpectedOutput
                })
                .ToList(),
            MySubmissions = history
        };
    }

    public async Task<bool> ToggleProblemVisibilityAsync(int id)
    {
        var problem = await this.dbContext.CodingProblems.FirstOrDefaultAsync(p => p.Id == id);
        if (problem == null)
        {
            return false;
        }

        problem.IsPublished = !problem.IsPublished;
        await this.dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteProblemAsync(int id)
    {
        var problem = await this.dbContext.CodingProblems
            .Include(p => p.TestCases)
            .Include(p => p.Submissions)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (problem == null)
        {
            return false;
        }

        this.dbContext.ProblemTestCases.RemoveRange(problem.TestCases);
        this.dbContext.CodeSubmissions.RemoveRange(problem.Submissions);
        this.dbContext.CodingProblems.Remove(problem);
        await this.dbContext.SaveChangesAsync();
        return true;
    }

    public async Task<int> SetProblemsVisibilityBulkAsync(IEnumerable<int> ids, bool isPublished)
    {
        var idList = ids.Distinct().ToList();
        if (!idList.Any())
        {
            return 0;
        }

        var problems = await this.dbContext.CodingProblems
            .Where(p => idList.Contains(p.Id))
            .ToListAsync();

        foreach (var p in problems)
        {
            p.IsPublished = isPublished;
        }

        await this.dbContext.SaveChangesAsync();
        return problems.Count;
    }

    public async Task<int> DeleteProblemsBulkAsync(IEnumerable<int> ids)
    {
        var idList = ids.Distinct().ToList();
        if (!idList.Any())
        {
            return 0;
        }

        var problems = await this.dbContext.CodingProblems
            .Include(p => p.TestCases)
            .Include(p => p.Submissions)
            .Where(p => idList.Contains(p.Id))
            .ToListAsync();

        if (!problems.Any())
        {
            return 0;
        }

        foreach (var p in problems)
        {
            this.dbContext.ProblemTestCases.RemoveRange(p.TestCases);
            this.dbContext.CodeSubmissions.RemoveRange(p.Submissions);
        }

        this.dbContext.CodingProblems.RemoveRange(problems);
        await this.dbContext.SaveChangesAsync();
        return problems.Count;
    }

    public async Task<int> CreateProblemAsync(CodingProblemFormModel model)
    {
        var problem = new CodingProblem
        {
            Title = model.Title,
            Description = model.Description,
            Language = model.Language,
            StarterCode = model.StarterCode ?? string.Empty,
            SetupSqlScript = model.SetupSqlScript,
            MaxPoints = model.MaxPoints,
            CompetitionId = model.CompetitionId
        };

        problem.TestCases.Add(new ProblemTestCase
        {
            Input = model.SampleInput ?? string.Empty,
            ExpectedOutput = model.SampleExpectedOutput ?? string.Empty,
            IsSample = true
        });

        if (!string.IsNullOrWhiteSpace(model.HiddenExpectedOutput))
        {
            problem.TestCases.Add(new ProblemTestCase
            {
                Input = model.HiddenInput ?? string.Empty,
                ExpectedOutput = model.HiddenExpectedOutput,
                IsSample = false
            });
        }

        await this.dbContext.CodingProblems.AddAsync(problem);
        await this.dbContext.SaveChangesAsync();
        return problem.Id;
    }

    public async Task<CodeSubmissionHistoryViewModel> EvaluateSubmissionAsync(int problemId, string sourceCode, string userId)
    {
        var problem = await this.dbContext.CodingProblems
            .Include(p => p.Competition)
            .Include(p => p.TestCases)
            .FirstOrDefaultAsync(p => p.Id == problemId)
            ?? throw new InvalidOperationException("Задачата не е намерена.");

        if (problem.Competition?.EndDate != null)
        {
            DateTime nowUtc = DateTime.UtcNow;
            DateTime startUtc = ToSofiaUtc(problem.Competition.EventDate);
            DateTime endUtc = ToSofiaUtc(problem.Competition.EndDate.Value);

            if (nowUtc < startUtc)
            {
                throw new InvalidOperationException("Състезанието все още не е започнало.");
            }

            if (nowUtc > endUtc)
            {
                throw new InvalidOperationException("Времето за състезанието изтече. Изпращането на решения е заключено.");
            }
        }

        var tests = problem.TestCases.OrderBy(t => t.Id).ToList();
        var submission = new CodeSubmission
        {
            CodingProblemId = problemId,
            UserId = userId,
            SourceCode = sourceCode,
            TotalTests = tests.Count,
            SubmittedOn = DateTime.UtcNow
        };

        if (problem.Language == ProblemLanguage.Sql)
        {
            await EvaluateSqlAsync(problem, tests, sourceCode, submission);
        }
        else
        {
            await EvaluateCSharpAsync(problem, tests, sourceCode, submission);
        }

        await this.dbContext.CodeSubmissions.AddAsync(submission);
        await this.dbContext.SaveChangesAsync();

        return new CodeSubmissionHistoryViewModel
        {
            Id = submission.Id,
            Status = submission.Status,
            PassedTests = submission.PassedTests,
            TotalTests = submission.TotalTests,
            EarnedPoints = submission.EarnedPoints,
            ExecutionTimeMs = submission.ExecutionTimeMs,
            FeedbackMessage = submission.FeedbackMessage,
            SubmittedOn = submission.SubmittedOn
        };
    }

    private static async Task EvaluateSqlAsync(
        CodingProblem problem,
        List<ProblemTestCase> tests,
        string userSql,
        CodeSubmission submission)
    {
        var (isSafe, securityError) = CodeSecurityValidator.ValidateSql(userSql);
        if (!isSafe)
        {
            submission.Status = SubmissionStatus.CompileError;
            submission.FeedbackMessage = $"Нарушение на правилата за сигурност: {securityError}";
            return;
        }

        var sw = Stopwatch.StartNew();
        int passed = 0;

        try
        {
            foreach (var test in tests)
            {
                await using var connection = new SqliteConnection("Data Source=:memory:");
                await connection.OpenAsync();

                string effectiveSetupSql = !string.IsNullOrWhiteSpace(problem.SetupSqlScript)
            ? problem.SetupSqlScript
            : ProblemDocumentImportService.DefaultSoftUniSetupSql;

        if (!string.IsNullOrWhiteSpace(effectiveSetupSql))
                {
                    await using var setupCmd = connection.CreateCommand();
                    setupCmd.CommandText = effectiveSetupSql;
                    setupCmd.CommandTimeout = 3;
                    await setupCmd.ExecuteNonQueryAsync();
                }

                if (!string.IsNullOrWhiteSpace(test.Input))
                {
                    await using var testSetupCmd = connection.CreateCommand();
                    testSetupCmd.CommandText = test.Input;
                    testSetupCmd.CommandTimeout = 3;
                    await testSetupCmd.ExecuteNonQueryAsync();
                }

                await using var userCmd = connection.CreateCommand();
                userCmd.CommandText = ProblemDocumentImportService.TranslateTSqlToSqlite(userSql);
                userCmd.CommandTimeout = 3;

                var sb = new StringBuilder();
                int rowCount = 0;
                await using var reader = await userCmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    if (++rowCount > MaxSqlRows)
                    {
                        throw new InvalidOperationException($"Заявката върна повече от максимално допустимите {MaxSqlRows} реда.");
                    }

                    var rowValues = new string[reader.FieldCount];
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        rowValues[i] = reader.IsDBNull(i) ? "NULL" : reader.GetValue(i).ToString() ?? string.Empty;
                    }
                    sb.AppendLine(string.Join(" | ", rowValues));
                }

                string actual = NormalizeOutput(sb.ToString());
                string expected = NormalizeOutput(test.ExpectedOutput);

                if (actual == expected)
                {
                    passed++;
                }
                else
                {
                    submission.FeedbackMessage = test.IsSample
                        ? $"Грешен резултат на примерен тест.\nОчаквано:\n{expected}\nПолучено:\n{actual}"
                        : $"Грешен резултат на скрит тест #{passed + 1}.";
                    break;
                }
            }

            sw.Stop();
            submission.ExecutionTimeMs = sw.ElapsedMilliseconds;
            submission.PassedTests = passed;
            submission.Status = passed == tests.Count ? SubmissionStatus.Accepted : SubmissionStatus.WrongAnswer;
            submission.EarnedPoints = tests.Count > 0 ? (int)Math.Round((double)passed / tests.Count * problem.MaxPoints) : 0;
            if (submission.Status == SubmissionStatus.Accepted)
            {
                submission.FeedbackMessage = "Всички SQL тестове преминаха успешно!";
            }
        }
        catch (Exception ex)
        {
            sw.Stop();
            submission.ExecutionTimeMs = sw.ElapsedMilliseconds;
            submission.Status = SubmissionStatus.RuntimeError;
            submission.FeedbackMessage = $"SQL Грешка: {ex.Message}";
        }
    }

    private static async Task EvaluateCSharpAsync(
        CodingProblem problem,
        List<ProblemTestCase> tests,
        string sourceCode,
        CodeSubmission submission)
    {
        var (isSafe, securityError) = CodeSecurityValidator.ValidateCSharp(sourceCode);
        if (!isSafe)
        {
            submission.Status = SubmissionStatus.CompileError;
            submission.FeedbackMessage = $"Нарушение на правилата за сигурност: {securityError}";
            return;
        }

        string tempDir = Path.Combine(Path.GetTempPath(), "codeclash_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        var sw = Stopwatch.StartNew();

        try
        {
            string dllPath = Path.Combine(tempDir, "Runner.dll");
            string runtimeConfigPath = Path.Combine(tempDir, "Runner.runtimeconfig.json");

            string globalUsings = """
                global using System;
                global using System.Collections.Generic;
                global using System.Linq;
                global using System.Text;
                global using System.Text.RegularExpressions;
                global using System.Threading.Tasks;
                """;

            var syntaxTrees = new[]
            {
                CSharpSyntaxTree.ParseText(globalUsings, path: "GlobalUsings.g.cs"),
                CSharpSyntaxTree.ParseText(sourceCode, path: "Program.cs")
            };

            var compilation = CSharpCompilation.Create(
                assemblyName: "Runner",
                syntaxTrees: syntaxTrees,
                references: DefaultReferences.Value,
                options: new CSharpCompilationOptions(
                    OutputKind.ConsoleApplication,
                    optimizationLevel: OptimizationLevel.Release,
                    allowUnsafe: false));

            var emitResult = compilation.Emit(dllPath);
            if (!emitResult.Success)
            {
                sw.Stop();
                var errors = emitResult.Diagnostics
                    .Where(d => d.Severity == DiagnosticSeverity.Error)
                    .Take(10)
                    .Select(d => d.ToString());

                submission.ExecutionTimeMs = sw.ElapsedMilliseconds;
                submission.Status = SubmissionStatus.CompileError;
                submission.FeedbackMessage = $"Грешка при компилация:\n{string.Join("\n", errors)}";
                return;
            }

            string runtimeConfigJson = """
                {
                  "runtimeOptions": {
                    "tfm": "net9.0",
                    "rollForward": "Major",
                    "framework": {
                      "name": "Microsoft.NETCore.App",
                      "version": "9.0.0"
                    }
                  }
                }
                """;
            await File.WriteAllTextAsync(runtimeConfigPath, runtimeConfigJson);

            int timeLimit = problem.TimeLimitMs > 0 ? problem.TimeLimitMs : 2000;
            int passed = 0;

            foreach (var test in tests)
            {
                using var cts = new CancellationTokenSource(timeLimit);
                using var runProcess = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "dotnet",
                        Arguments = $"\"{dllPath}\"",
                        WorkingDirectory = tempDir,
                        RedirectStandardInput = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                runProcess.Start();

                var stdoutTask = ReadBoundedAsync(runProcess.StandardOutput, MaxOutputCharacters, cts.Token);
                var stderrTask = ReadBoundedAsync(runProcess.StandardError, 16_384, cts.Token);

                try
                {
                    await runProcess.StandardInput.WriteAsync(test.Input.AsMemory(), cts.Token);
                    runProcess.StandardInput.Close();
                    await runProcess.WaitForExitAsync(cts.Token);
                }
                catch (OperationCanceledException)
                {
                    try { runProcess.Kill(entireProcessTree: true); } catch { }
                    sw.Stop();
                    submission.ExecutionTimeMs = sw.ElapsedMilliseconds;
                    submission.PassedTests = passed;
                    submission.Status = SubmissionStatus.TimeLimitExceeded;
                    submission.EarnedPoints = tests.Count > 0 ? (int)Math.Round((double)passed / tests.Count * problem.MaxPoints) : 0;
                    submission.FeedbackMessage = $"Превишено време за изпълнение ({timeLimit} ms) на тест #{passed + 1}.";
                    return;
                }

                var (stdout, stdoutOverflow) = await stdoutTask;
                var (stderr, _) = await stderrTask;

                if (stdoutOverflow)
                {
                    sw.Stop();
                    submission.ExecutionTimeMs = sw.ElapsedMilliseconds;
                    submission.PassedTests = passed;
                    submission.Status = SubmissionStatus.RuntimeError;
                    submission.EarnedPoints = tests.Count > 0 ? (int)Math.Round((double)passed / tests.Count * problem.MaxPoints) : 0;
                    submission.FeedbackMessage = $"Превишен максимален размер на изхода ({MaxOutputCharacters} символа) на тест #{passed + 1}.";
                    return;
                }

                if (runProcess.ExitCode != 0)
                {
                    sw.Stop();
                    submission.ExecutionTimeMs = sw.ElapsedMilliseconds;
                    submission.PassedTests = passed;
                    submission.Status = SubmissionStatus.RuntimeError;
                    submission.FeedbackMessage = $"Грешка по време на изпълнение (Runtime Error):\n{stderr}";
                    return;
                }

                string actual = NormalizeOutput(stdout);
                string expected = NormalizeOutput(test.ExpectedOutput);

                if (actual == expected)
                {
                    passed++;
                }
                else
                {
                    submission.FeedbackMessage = test.IsSample
                        ? $"Грешен отговор на примерен тест.\nОчаквано:\n{expected}\nПолучено:\n{actual}"
                        : $"Грешен отговор на скрит тест #{passed + 1}.";
                    break;
                }
            }

            sw.Stop();
            submission.ExecutionTimeMs = sw.ElapsedMilliseconds;
            submission.PassedTests = passed;
            submission.Status = passed == tests.Count ? SubmissionStatus.Accepted : SubmissionStatus.WrongAnswer;
            submission.EarnedPoints = tests.Count > 0 ? (int)Math.Round((double)passed / tests.Count * problem.MaxPoints) : 0;
            if (submission.Status == SubmissionStatus.Accepted)
            {
                submission.FeedbackMessage = "Браво! Всички тестове преминаха успешно!";
            }
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, recursive: true); } catch { }
            }
        }
    }

    private static async Task<(string Content, bool Overflow)> ReadBoundedAsync(
        StreamReader reader,
        int maxChars,
        CancellationToken ct)
    {
        var sb = new StringBuilder();
        char[] buffer = new char[4096];
        bool overflow = false;

        try
        {
            while (!ct.IsCancellationRequested)
            {
                int read = await reader.ReadAsync(buffer.AsMemory(0, buffer.Length), ct);
                if (read == 0)
                {
                    break;
                }

                if (sb.Length + read > maxChars)
                {
                    int remaining = maxChars - sb.Length;
                    if (remaining > 0)
                    {
                        sb.Append(buffer, 0, remaining);
                    }
                    overflow = true;
                    break;
                }

                sb.Append(buffer, 0, read);
            }
        }
        catch (OperationCanceledException)
        {
        }

        return (sb.ToString(), overflow);
    }

    private static string NormalizeOutput(string text)
        => string.Join("\n", text.Replace("\r\n", "\n").Trim().Split('\n').Select(line => line.TrimEnd()));
}
