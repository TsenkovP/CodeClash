using ClosedXML.Excel;
using CodeClash.Services.Data;
using CodeClash.Web.ViewModels.Leaderboard;

namespace CodeClash.Services.Tests;

[TestFixture]
public class LeaderboardExportServiceTests
{
    private LeaderboardExportService exportService = null!;
    private List<LeaderboardEntryViewModel> sampleEntries = null!;

    [SetUp]
    public void SetUp()
    {
        this.exportService = new LeaderboardExportService();
        this.sampleEntries =
        [
            new LeaderboardEntryViewModel
            {
                Rank = 1,
                TeamId = 10,
                TeamName = "ByteBuilders",
                ProjectTitle = "SmartSchool Hub",
                GitHubUrl = "https://github.com/TsenkovP/CodeClash",
                CompetitionTitle = "НОИТ – Регионален кръг",
                ReviewsCount = 3,
                Score = 95.50
            },
            new LeaderboardEntryViewModel
            {
                Rank = 2,
                TeamId = 11,
                TeamName = "AlgoMasters",
                ProjectTitle = "CodeArena",
                GitHubUrl = "https://github.com/TsenkovP/AlgoMasters",
                CompetitionTitle = "НОИТ – Регионален кръг",
                ReviewsCount = 2,
                Score = 88.25
            }
        ];
    }

    [Test]
    public void ExportToExcel_CreatesValidWorkbookWithExpectedRowsAndScores()
    {
        byte[] bytes = this.exportService.ExportToExcel(this.sampleEntries, "НОИТ – Регионален кръг");

        Assert.That(bytes, Is.Not.Null.And.Not.Empty);

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheet("Класиране");

        Assert.That(sheet.Cell(1, 1).GetString(), Does.Contain("НОИТ – Регионален кръг"));
        Assert.That(sheet.Cell(5, 2).GetString(), Is.EqualTo("ByteBuilders"));
        Assert.That(sheet.Cell(5, 7).GetDouble(), Is.EqualTo(95.50).Within(0.001));
        Assert.That(sheet.Cell(6, 2).GetString(), Is.EqualTo("AlgoMasters"));
    }

    [Test]
    public void ExportToPdf_GeneratesValidNonEmptyPdfDocument()
    {
        // Зареждаме шрифт от системата или проекта, ако е наличен в тестовата директория
        string projectFontPath = Path.Combine(
            TestContext.CurrentContext.TestDirectory,
            "..", "..", "..", "..", "CodeClash", "Fonts", "Arial.ttf");

        if (File.Exists(projectFontPath))
        {
            using var fontStream = File.OpenRead(projectFontPath);
            QuestPDF.Drawing.FontManager.RegisterFontFromStream(fontStream);
        }

        byte[] pdfBytes = this.exportService.ExportToPdf(this.sampleEntries, "НОИТ – Регионален кръг");

        Assert.That(pdfBytes, Is.Not.Null);
        Assert.That(pdfBytes.Length, Is.GreaterThan(1000));

        // Всеки валиден PDF файл започва с сигнатурата "%PDF-"
        string header = System.Text.Encoding.ASCII.GetString(pdfBytes, 0, 5);
        Assert.That(header, Is.EqualTo("%PDF-"));
    }
}
