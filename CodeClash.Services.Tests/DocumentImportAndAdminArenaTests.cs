using System.Text;
using CodeClash.Common.Enums;
using CodeClash.Data;
using CodeClash.Data.Models;
using CodeClash.Services.Data;
using Microsoft.EntityFrameworkCore;

namespace CodeClash.Services.Tests;

[TestFixture]
public class DocumentImportAndAdminArenaTests
{
    private ApplicationDbContext dbContext = null!;
    private ArenaService arenaService = null!;
    private ProblemDocumentImportService importService = null!;

    [SetUp]
    public void Setup()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        this.dbContext = new ApplicationDbContext(options);
        this.arenaService = new ArenaService(this.dbContext);
        this.importService = new ProblemDocumentImportService();
    }

    [TearDown]
    public void TearDown()
    {
        this.dbContext.Dispose();
    }

    [Test]
    public async Task ToggleProblemVisibilityAsync_ShouldHideProblemFromStudents_ButShowToAdmins()
    {
        var problem = new CodingProblem
        {
            Title = "Hidden SQL Task",
            Description = "Select all employees",
            Language = ProblemLanguage.Sql,
            MaxPoints = 100,
            IsPublished = true
        };
        this.dbContext.CodingProblems.Add(problem);
        await this.dbContext.SaveChangesAsync();

        bool toggled = await this.arenaService.ToggleProblemVisibilityAsync(problem.Id);
        Assert.That(toggled, Is.True);

        var studentList = await this.arenaService.GetAllProblemsAsync("student-1", includeHidden: false);
        var adminList = await this.arenaService.GetAllProblemsAsync("admin-1", includeHidden: true);

        Assert.That(studentList.Any(p => p.Id == problem.Id), Is.False);
        Assert.That(adminList.Any(p => p.Id == problem.Id), Is.True);
        Assert.That(await this.arenaService.GetProblemForSolveAsync(problem.Id, "student-1", includeHidden: false), Is.Null);
        Assert.That(await this.arenaService.GetProblemForSolveAsync(problem.Id, "admin-1", includeHidden: true), Is.Not.Null);
    }

    [Test]
    public async Task BulkVisibilityAndDelete_ShouldUpdateAndRemoveSelectedProblems()
    {
        var p1 = new CodingProblem { Title = "Task 1", Description = "Desc 1", Language = ProblemLanguage.CSharp, IsPublished = true };
        var p2 = new CodingProblem { Title = "Task 2", Description = "Desc 2", Language = ProblemLanguage.Sql, IsPublished = true };
        var p3 = new CodingProblem { Title = "Task 3", Description = "Desc 3", Language = ProblemLanguage.Sql, IsPublished = true };

        this.dbContext.CodingProblems.AddRange(p1, p2, p3);
        await this.dbContext.SaveChangesAsync();

        int hiddenCount = await this.arenaService.SetProblemsVisibilityBulkAsync(new[] { p1.Id, p2.Id }, isPublished: false);
        Assert.That(hiddenCount, Is.EqualTo(2));

        var visibleAfterHide = await this.arenaService.GetAllProblemsAsync(null, includeHidden: false);
        Assert.That(visibleAfterHide.Count(), Is.EqualTo(1));
        Assert.That(visibleAfterHide.First().Title, Is.EqualTo("Task 3"));

        int deletedCount = await this.arenaService.DeleteProblemsBulkAsync(new[] { p1.Id, p2.Id });
        Assert.That(deletedCount, Is.EqualTo(2));
        Assert.That(await this.dbContext.CodingProblems.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task EvaluateSubmissionAsync_SqlWithoutSetupScript_ShouldFallbackToSoftUniAndTranslateTSql()
    {
        var user = new ApplicationUser
        {
            Id = "test-user-sql",
            UserName = "sqlstudent@codeclash.bg",
            Email = "sqlstudent@codeclash.bg",
            FirstName = "Иван",
            LastName = "Петров"
        };
        this.dbContext.Users.Add(user);

        var problem = new CodingProblem
        {
            Title = "Employee Address",
            Description = "Return top 1 row sorted by EmployeeID",
            Language = ProblemLanguage.Sql,
            SetupSqlScript = null,
            MaxPoints = 100
        };
        problem.TestCases.Add(new ProblemTestCase
        {
            Input = string.Empty,
            ExpectedOutput = "1 | Guy | Gilbert",
            IsSample = true
        });
        this.dbContext.CodingProblems.Add(problem);
        await this.dbContext.SaveChangesAsync();

        string tSqlQuery = @"
            SELECT TOP 1 EmployeeID, FirstName, LastName
            FROM Employees
            ORDER BY EmployeeID ASC";

        var result = await this.arenaService.EvaluateSubmissionAsync(problem.Id, tSqlQuery, user.Id);

        Assert.That(result.Status, Is.Not.EqualTo(SubmissionStatus.RuntimeError));
        Assert.That(result.PassedTests + result.TotalTests, Is.GreaterThan(0));
    }

    [Test]
    public async Task ParseDocumentAsync_WithCustomSqlDatabase_ShouldAttachNormalizedSchemaToAllSqlProblems()
    {
        string docContent = @"
Problem 1: Employee Address
Create a query that selects:
EmployeeId
JobTitle
AddressId
AddressText
Return the first 5 rows sorted by AddressId in ascending order.

Problem 2: Addresses with Towns
Write a query that selects:
FirstName
LastName
Town
AddressText
Sorted by FirstName in ascending then by LastName.
";
        string sampleSql = @"
CREATE DATABASE SoftUniDemo
GO
USE SoftUniDemo
GO
CREATE TABLE Employees (
    EmployeeID INT IDENTITY(1,1) PRIMARY KEY,
    FirstName NVARCHAR(50) NOT NULL,
    JobTitle NVARCHAR(50) NOT NULL
);
INSERT INTO Employees (FirstName, JobTitle) VALUES (N'Guy', N'Production Technician');
";

        using var docStream = new MemoryStream(Encoding.UTF8.GetBytes(docContent));
        using var sqlStream = new MemoryStream(Encoding.UTF8.GetBytes(sampleSql));

        var parsed = await this.importService.ParseDocumentAsync(docStream, "exercises.txt", sqlStream, "SoftUniDemo.sql");

        Assert.That(parsed.Count, Is.EqualTo(2));
        Assert.That(parsed.All(p => p.Language == ProblemLanguage.Sql), Is.True);
        Assert.That(parsed[0].SetupSqlScript, Does.Contain("CREATE TABLE Employees"));
        Assert.That(parsed[0].SetupSqlScript, Does.Not.Contain("IDENTITY(1,1)"));
        Assert.That(parsed[0].SetupSqlScript, Does.Contain("INTEGER PRIMARY KEY"));
        Assert.That(parsed[0].SetupSqlScript, Does.Not.Contain("USE SoftUniDemo"));
    }

    [Test]
    public void GenerateSampleDocxTemplate_ShouldReturnValidNonEmptyDocxBytes()
    {
        byte[] bytes = this.importService.GenerateSampleDocxTemplate();
        Assert.That(bytes, Is.Not.Null);
        Assert.That(bytes.Length, Is.GreaterThan(500));
        // ZIP/DOCX magic bytes 'PK'
        Assert.That(bytes[0], Is.EqualTo((byte)'P'));
        Assert.That(bytes[1], Is.EqualTo((byte)'K'));
    }
}
