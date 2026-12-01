using CodeClash.Data;
using CodeClash.Data.Models;
using CodeClash.Services.Data;
using Microsoft.EntityFrameworkCore;

namespace CodeClash.Services.Tests;

[TestFixture]
public class CertificateServiceTests
{
    private ApplicationDbContext dbContext = null!;
    private CertificateService certificateService = null!;

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        this.dbContext = new ApplicationDbContext(options);
        var leaderboardService = new LeaderboardService(this.dbContext);
        this.certificateService = new CertificateService(this.dbContext, leaderboardService);
    }

    [TearDown]
    public void TearDown()
    {
        this.dbContext.Dispose();
    }

    [Test]
    public async Task GenerateTeamCertificatesPdfAsync_ValidTeamWithMembers_ReturnsValidPdf()
    {
        string projectFontPath = Path.Combine(
            TestContext.CurrentContext.TestDirectory,
            "..", "..", "..", "..", "CodeClash", "Fonts", "Arial.ttf");

        if (File.Exists(projectFontPath))
        {
            using var fontStream = File.OpenRead(projectFontPath);
            QuestPDF.Drawing.FontManager.RegisterFontFromStream(fontStream);
        }

        var competition = new Competition
        {
            Title = "CodeClash Есен 2026",
            Description = "Училищно състезание",
            EventDate = DateTime.UtcNow.AddDays(5)
        };
        await this.dbContext.Competitions.AddAsync(competition);
        await this.dbContext.SaveChangesAsync();

        var team = new Team
        {
            Name = "BurgasDevs",
            MentorName = "Панайот Ценков",
            ContactEmail = "mentor@pmgbs.com",
            CompetitionId = competition.Id,
            Members = new List<TeamMember>
            {
                new() { FullName = "Петър Костов", SchoolOrUniversity = "ППМГ „Акад. Никола Обрешков“", Grade = 11 },
                new() { FullName = "Виктор Тенев", SchoolOrUniversity = "ППМГ „Акад. Никола Обрешков“", Grade = 11 }
            }
        };
        await this.dbContext.Teams.AddAsync(team);
        await this.dbContext.SaveChangesAsync();

        var submission = new ProjectSubmission
        {
            TeamId = team.Id,
            ProjectTitle = "Smart Eco House",
            Summary = "Автоматизирана система",
            GitHubUrl = "https://github.com/TsenkovP/SmartEco",
            Score = 98.5
        };
        await this.dbContext.ProjectSubmissions.AddAsync(submission);
        await this.dbContext.SaveChangesAsync();

        var result = await this.certificateService.GenerateTeamCertificatesPdfAsync(team.Id);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.Value.FileName, Does.Contain("BurgasDevs"));
        Assert.That(result.Value.Content.Length, Is.GreaterThan(1500));

        string header = System.Text.Encoding.ASCII.GetString(result.Value.Content, 0, 5);
        Assert.That(header, Is.EqualTo("%PDF-"));
    }

    [Test]
    public async Task GenerateTeamCertificatesPdfAsync_NonExistingTeam_ReturnsNull()
    {
        var result = await this.certificateService.GenerateTeamCertificatesPdfAsync(99999);
        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task VerifyCertificateAsync_ValidTeamAndMemberCodes_ReturnsExpectedDetails()
    {
        var competition = new Competition
        {
            Title = "НОИТ 2026",
            EventDate = DateTime.UtcNow
        };
        await this.dbContext.Competitions.AddAsync(competition);
        await this.dbContext.SaveChangesAsync();

        var member = new TeamMember { FullName = "Петър Костов", Grade = 11 };
        var team = new Team
        {
            Name = "BurgasDevs",
            MentorName = "Панайот Ценков",
            ContactEmail = "mentor@pmgbs.com",
            CompetitionId = competition.Id,
            Members = new List<TeamMember> { member }
        };
        await this.dbContext.Teams.AddAsync(team);
        await this.dbContext.SaveChangesAsync();

        await this.dbContext.ProjectSubmissions.AddAsync(new ProjectSubmission
        {
            TeamId = team.Id,
            ProjectTitle = "CodeClash",
            GitHubUrl = "https://github.com/TsenkovP/CodeClash",
            Score = 96.0
        });
        await this.dbContext.SaveChangesAsync();

        string teamCode = $"CC-{competition.Id:D2}-{team.Id:D4}";
        var teamResult = await this.certificateService.VerifyCertificateAsync(teamCode);

        Assert.That(teamResult, Is.Not.Null);
        Assert.That(teamResult!.IsValid, Is.True);
        Assert.That(teamResult.RecipientName, Does.Contain("BurgasDevs"));
        Assert.That(teamResult.Rank, Is.EqualTo(1));

        string memberCode = $"{teamCode}-M{member.Id}";
        var memberResult = await this.certificateService.VerifyCertificateAsync(memberCode);

        Assert.That(memberResult, Is.Not.Null);
        Assert.That(memberResult!.RecipientName, Is.EqualTo("Петър Костов"));
    }

    [Test]
    public async Task VerifyCertificateAsync_InvalidCode_ReturnsNull()
    {
        var result = await this.certificateService.VerifyCertificateAsync("INVALID-123");
        Assert.That(result, Is.Null);
    }
}