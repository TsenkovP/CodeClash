using CodeClash.Data;
using CodeClash.Services.Data;
using CodeClash.Web.ViewModels.SmartTest;
using Microsoft.EntityFrameworkCore;

namespace CodeClash.Services.Tests;

[TestFixture]
public class SmartTestServiceTests
{
    private ApplicationDbContext dbContext = null!;
    private SmartTestService service = null!;

    [SetUp]
    public void Setup()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: $"CodeClash_SmartTest_{Guid.NewGuid()}")
            .Options;

        this.dbContext = new ApplicationDbContext(options);
        this.service = new SmartTestService(this.dbContext);
    }

    [TearDown]
    public void TearDown()
    {
        this.dbContext.Dispose();
    }

    [Test]
    public void GetAllTests_ShouldReturnSeededSmartTests()
    {
        var tests = this.service.GetAllTests().ToList();
        Assert.That(tests.Count, Is.GreaterThanOrEqualTo(2));
        Assert.That(tests.Any(t => t.Title.Contains("SmartTest")), Is.True);
    }

    [Test]
    public void EvaluateSubmission_MixedSingleChoiceAndOpenAnswer_ShouldCalculatePointsAndGrade()
    {
        var sqlTestItem = this.service.GetAllTests().First(t => t.Title.Contains("SQL"));
        var test = this.service.GetTestForTaking(sqlTestItem.Id);
        Assert.That(test, Is.Not.Null);
        Assert.That(test!.Questions.Count, Is.EqualTo(3));

        var input = new SmartTestSubmissionInputModel
        {
            TestId = test.Id,
            TimeSpentSeconds = 120,
            Answers = new Dictionary<int, string>
            {
                { test.Questions[0].Id, "1" },
                { test.Questions[1].Id, "1" },
                { test.Questions[2].Id, "SELECT FirstName, LastName FROM Employees WHERE Salary > 3000" }
            }
        };

        var result = this.service.EvaluateSubmission(input, "Тест Ученик");

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.EarnedPoints, Is.EqualTo(20));
        Assert.That(result.Percentage, Is.EqualTo(100.0));
        Assert.That(result.BulgarianGrade, Is.EqualTo(6.00));
    }

    [Test]
    public void CreateTest_ShouldAddNewTestWithChoiceAndOpenQuestions()
    {
        var model = new SmartTestCreateViewModel
        {
            Title = "SmartTest: Алгоритми",
            Subject = "Информатика",
            DurationMinutes = 15,
            Questions = new List<SmartQuestionCreateInputModel>
            {
                new()
                {
                    Type = SmartQuestionType.SingleChoice,
                    Text = "Каква е сложността на двоичното търсене?",
                    OptionA = "O(n)",
                    OptionB = "O(log n)",
                    OptionC = "O(n^2)",
                    OptionD = "O(1)",
                    CorrectOptionIndex = 1,
                    Points = 5
                },
                new()
                {
                    Type = SmartQuestionType.OpenAnswer,
                    Text = "Какво условие трябва да изпълнява масивът преди двоично търсене?",
                    ExpectedOpenAnswer = "Масивът трябва да бъде сортиран",
                    Points = 5
                }
            }
        };

        int newId = this.service.CreateTest(model);
        var fetched = this.service.GetTestForTaking(newId);

        Assert.That(fetched, Is.Not.Null);
        Assert.That(fetched!.Questions.Count, Is.EqualTo(2));
        Assert.That(fetched.MaxPoints, Is.EqualTo(10));
    }

    [Test]
    public async Task ParseTestFromDocumentAsync_DocxTemplate_ShouldExtractQuestionsAndAnswerKey()
    {
        byte[] docxBytes = this.service.GenerateSampleTestDocxTemplate();
        using var ms = new MemoryStream(docxBytes);

        var parsed = await this.service.ParseTestFromDocumentAsync(ms, "test_oop_csharp_11klas.docx");

        Assert.That(parsed.DurationMinutes, Is.EqualTo(25));
        Assert.That(parsed.Questions.Count, Is.EqualTo(2));
        Assert.That(parsed.Questions[0].Type, Is.EqualTo(SmartQuestionType.SingleChoice));
        Assert.That(parsed.Questions[0].OptionB, Is.EqualTo("int"));
        Assert.That(parsed.Questions[0].CorrectOptionIndex, Is.EqualTo(1));
        Assert.That(parsed.Questions[1].Type, Is.EqualTo(SmartQuestionType.OpenAnswer));
        Assert.That(parsed.Questions[1].ExpectedOpenAnswer, Does.Contain("arr.Sum()"));
    }
}
