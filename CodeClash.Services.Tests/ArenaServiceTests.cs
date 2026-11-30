using CodeClash.Common.Enums;
using CodeClash.Data;
using CodeClash.Data.Models;
using CodeClash.Services.Data;
using CodeClash.Services.Data.Security;
using Microsoft.EntityFrameworkCore;

namespace CodeClash.Services.Tests;

[TestFixture]
public class ArenaServiceTests
{
    private ApplicationDbContext dbContext = null!;
    private ArenaService arenaService = null!;

    [SetUp]
    public void Setup()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        this.dbContext = new ApplicationDbContext(options);
        this.arenaService = new ArenaService(this.dbContext);
    }

    [TearDown]
    public void TearDown()
    {
        this.dbContext.Dispose();
    }

    [Test]
    public void CodeSecurityValidator_ShouldBlockFileSystemAndProcessAccess()
    {
        var ioResult = CodeSecurityValidator.ValidateCSharp("using System; class P { static void Main() { Console.WriteLine(System.IO.File.ReadAllText(\"appsettings.json\")); } }");
        Assert.That(ioResult.IsSafe, Is.False);

        var procResult = CodeSecurityValidator.ValidateCSharp("using System.Diagnostics; class P { static void Main() { Process.Start(\"bash\"); } }");
        Assert.That(procResult.IsSafe, Is.False);

        var unsafeResult = CodeSecurityValidator.ValidateCSharp("class P { static unsafe void Main() { int x = 1; int* p = &x; } }");
        Assert.That(unsafeResult.IsSafe, Is.False);
    }

    [Test]
    public async Task EvaluateSubmissionAsync_ValidCSharpSumSolution_ShouldReturnAccepted()
    {
        var problem = new CodingProblem
        {
            Title = "Сума на две числа",
            Description = "Прочетете две цели числа и изведете сумата им.",
            Language = ProblemLanguage.CSharp,
            MaxPoints = 100,
            TimeLimitMs = 3000,
            TestCases = new List<ProblemTestCase>
            {
                new() { Input = "3 5", ExpectedOutput = "8", IsSample = true },
                new() { Input = "-10 25", ExpectedOutput = "15", IsSample = false }
            }
        };

        await this.dbContext.CodingProblems.AddAsync(problem);
        await this.dbContext.SaveChangesAsync();

        string validCode = """
            using System;
            var parts = Console.ReadLine()!.Split(' ');
            Console.WriteLine(int.Parse(parts[0]) + int.Parse(parts[1]));
            """;

        var result = await this.arenaService.EvaluateSubmissionAsync(problem.Id, validCode, "user-1");

        Assert.That(result.Status, Is.EqualTo(SubmissionStatus.Accepted));
        Assert.That(result.PassedTests, Is.EqualTo(2));
        Assert.That(result.EarnedPoints, Is.EqualTo(100));
    }

    [Test]
    public async Task EvaluateSubmissionAsync_InfiniteLoopCSharp_ShouldReturnTimeLimitExceeded()
    {
        var problem = new CodingProblem
        {
            Title = "Безкраен цикъл тест",
            Description = "Тест за таймаут",
            Language = ProblemLanguage.CSharp,
            MaxPoints = 100,
            TimeLimitMs = 500,
            TestCases = new List<ProblemTestCase>
            {
                new() { Input = "", ExpectedOutput = "OK", IsSample = true }
            }
        };

        await this.dbContext.CodingProblems.AddAsync(problem);
        await this.dbContext.SaveChangesAsync();

        string infiniteLoopCode = "while (true) { }";

        var result = await this.arenaService.EvaluateSubmissionAsync(problem.Id, infiniteLoopCode, "user-1");

        Assert.That(result.Status, Is.EqualTo(SubmissionStatus.TimeLimitExceeded));
        Assert.That(result.EarnedPoints, Is.EqualTo(0));
    }

    [Test]
    public async Task EvaluateSubmissionAsync_MaliciousCSharpCode_ShouldBlockBeforeExecution()
    {
        var problem = new CodingProblem
        {
            Title = "Сигурност тест",
            Description = "Тест за блокиране на опасен код",
            Language = ProblemLanguage.CSharp,
            MaxPoints = 100,
            TimeLimitMs = 2000,
            TestCases = new List<ProblemTestCase>
            {
                new() { Input = "", ExpectedOutput = "OK", IsSample = true }
            }
        };

        await this.dbContext.CodingProblems.AddAsync(problem);
        await this.dbContext.SaveChangesAsync();

        string maliciousCode = "Console.WriteLine(Environment.MachineName);";

        var result = await this.arenaService.EvaluateSubmissionAsync(problem.Id, maliciousCode, "user-1");

        Assert.That(result.Status, Is.EqualTo(SubmissionStatus.CompileError));
        Assert.That(result.FeedbackMessage, Does.Contain("сигурност"));
    }

    [Test]
    public async Task EvaluateSubmissionAsync_ValidAndBlockedSql_ShouldEvaluateCorrectly()
    {
        var problem = new CodingProblem
        {
            Title = "SQL Филтрация",
            Description = "Изберете имената на учениците с оценка 6.",
            Language = ProblemLanguage.Sql,
            SetupSqlScript = "CREATE TABLE Students (Name TEXT, Grade INT); INSERT INTO Students VALUES ('Иван', 6), ('Петър', 5);",
            MaxPoints = 100,
            TestCases = new List<ProblemTestCase>
            {
                new() { Input = "", ExpectedOutput = "Иван", IsSample = true }
            }
        };

        await this.dbContext.CodingProblems.AddAsync(problem);
        await this.dbContext.SaveChangesAsync();

        var validResult = await this.arenaService.EvaluateSubmissionAsync(
            problem.Id,
            "SELECT Name FROM Students WHERE Grade = 6;",
            "user-1");

        Assert.That(validResult.Status, Is.EqualTo(SubmissionStatus.Accepted));
        Assert.That(validResult.EarnedPoints, Is.EqualTo(100));

        var blockedResult = await this.arenaService.EvaluateSubmissionAsync(
            problem.Id,
            "PRAGMA table_info(Students);",
            "user-1");

        Assert.That(blockedResult.Status, Is.EqualTo(SubmissionStatus.CompileError));
    }
}
