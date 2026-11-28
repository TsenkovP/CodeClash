using System.Diagnostics;
using System.Text;
using CodeClash.Data;
using CodeClash.Data.Models;
using CodeClash.Common.Enums;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Arena;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CodeClash.Services.Data;

public class ArenaService : IArenaService
{
    private readonly ApplicationDbContext dbContext;

    public ArenaService(ApplicationDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<IEnumerable<CodingProblemListViewModel>> GetAllProblemsAsync(string? userId)
    {
        var problems = await this.dbContext.CodingProblems
            .AsNoTracking()
            .Include(p => p.Competition)
            .Include(p => p.Submissions)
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
                IsSolved = userSubs.Any(s => s.Status == SubmissionStatus.Accepted)
            };
        });
    }

    public async Task<CodingProblemSolveViewModel?> GetProblemForSolveAsync(int id, string? userId)
    {
        var problem = await this.dbContext.CodingProblems
            .AsNoTracking()
            .Include(p => p.TestCases)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (problem == null)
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
            ExpectedOutput = model.SampleExpectedOutput,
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
            .Include(p => p.TestCases)
            .FirstOrDefaultAsync(p => p.Id == problemId)
            ?? throw new InvalidOperationException("Задачата не е намерена.");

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
        var sw = Stopwatch.StartNew();
        int passed = 0;

        try
        {
            foreach (var test in tests)
            {
                await using var connection = new SqliteConnection("Data Source=:memory:");
                await connection.OpenAsync();

                if (!string.IsNullOrWhiteSpace(problem.SetupSqlScript))
                {
                    await using var setupCmd = connection.CreateCommand();
                    setupCmd.CommandText = problem.SetupSqlScript;
                    await setupCmd.ExecuteNonQueryAsync();
                }

                if (!string.IsNullOrWhiteSpace(test.Input))
                {
                    await using var testSetupCmd = connection.CreateCommand();
                    testSetupCmd.CommandText = test.Input;
                    await testSetupCmd.ExecuteNonQueryAsync();
                }

                await using var userCmd = connection.CreateCommand();
                userCmd.CommandText = userSql;

                var sb = new StringBuilder();
                await using var reader = await userCmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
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
        string tempDir = Path.Combine(Path.GetTempPath(), "codeclash_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        var sw = Stopwatch.StartNew();

        try
        {
            string csprojContent = """
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <OutputType>Exe</OutputType>
                    <TargetFramework>net9.0</TargetFramework>
                    <ImplicitUsings>enable</ImplicitUsings>
                    <Nullable>enable</Nullable>
                  </PropertyGroup>
                </Project>
                """;

            await File.WriteAllTextAsync(Path.Combine(tempDir, "Runner.csproj"), csprojContent);
            await File.WriteAllTextAsync(Path.Combine(tempDir, "Program.cs"), sourceCode);

            var buildProcess = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "dotnet",
                    Arguments = "build -c Release --nologo -v q",
                    WorkingDirectory = tempDir,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            buildProcess.Start();
            string buildOut = await buildProcess.StandardOutput.ReadToEndAsync();
            string buildErr = await buildProcess.StandardError.ReadToEndAsync();
            await buildProcess.WaitForExitAsync();

            if (buildProcess.ExitCode != 0)
            {
                sw.Stop();
                submission.ExecutionTimeMs = sw.ElapsedMilliseconds;
                submission.Status = SubmissionStatus.CompileError;
                submission.FeedbackMessage = $"Грешка при компилация:\n{buildOut}\n{buildErr}".Trim();
                return;
            }

            string dllPath = Path.Combine(tempDir, "bin", "Release", "net9.0", "Runner.dll");
            int passed = 0;

            foreach (var test in tests)
            {
                using var cts = new CancellationTokenSource(problem.TimeLimitMs);
                var runProcess = new Process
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
                await runProcess.StandardInput.WriteAsync(test.Input);
                runProcess.StandardInput.Close();

                try
                {
                    await runProcess.WaitForExitAsync(cts.Token);
                }
                catch (OperationCanceledException)
                {
                    runProcess.Kill(entireProcessTree: true);
                    sw.Stop();
                    submission.ExecutionTimeMs = sw.ElapsedMilliseconds;
                    submission.PassedTests = passed;
                    submission.Status = SubmissionStatus.TimeLimitExceeded;
                    submission.EarnedPoints = (int)Math.Round((double)passed / tests.Count * problem.MaxPoints);
                    submission.FeedbackMessage = $"Превишено време за изпълнение ({problem.TimeLimitMs} ms) на тест #{passed + 1}.";
                    return;
                }

                if (runProcess.ExitCode != 0)
                {
                    string err = await runProcess.StandardError.ReadToEndAsync();
                    sw.Stop();
                    submission.ExecutionTimeMs = sw.ElapsedMilliseconds;
                    submission.PassedTests = passed;
                    submission.Status = SubmissionStatus.RuntimeError;
                    submission.FeedbackMessage = $"Грешка по време на изпълнение (Runtime Error):\n{err}";
                    return;
                }

                string actual = NormalizeOutput(await runProcess.StandardOutput.ReadToEndAsync());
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
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    private static string NormalizeOutput(string text)
        => string.Join("\n", text.Replace("\r\n", "\n").Trim().Split('\n').Select(line => line.TrimEnd()));
}
