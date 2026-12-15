using CodeClash.Data;
using CodeClash.Data.Models;
using CodeClash.Services.Data;
using CodeClash.Web.ViewModels.Competitions;
using CodeClash.Web.ViewModels.Submissions;
using CodeClash.Web.ViewModels.Teams;
using Microsoft.EntityFrameworkCore;

namespace CodeClash.Services.Tests;

[TestFixture]
public class ServicesTests
{
    private ApplicationDbContext dbContext = null!;

    [SetUp]
    public void Setup()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        this.dbContext = new ApplicationDbContext(options);
    }

    [TearDown]
    public void TearDown()
    {
        this.dbContext.Dispose();
    }

    [Test]
    public async Task CompetitionService_CreateAndFilter_ShouldWorkCorrectly()
    {
        var service = new CompetitionService(this.dbContext);

        int id = await service.CreateAsync(new CompetitionFormModel
        {
            Title = "NOIT Burgas 2026",
            Description = "Regional round",
            EventDate = DateTime.UtcNow.AddDays(10),
            MaxTeamMembers = 2,
            IsOpenForRegistration = true
        });

        await service.CreateAsync(new CompetitionFormModel
        {
            Title = "Closed Hackathon",
            EventDate = DateTime.UtcNow.AddDays(-5),
            MaxTeamMembers = 4,
            IsOpenForRegistration = false
        });

        var allOpen = await service.AllAsync(onlyOpen: true);

        Assert.That(id, Is.GreaterThan(0));
        Assert.That(allOpen.TotalCompetitions, Is.EqualTo(1));
        Assert.That(allOpen.Competitions.First().Title, Is.EqualTo("NOIT Burgas 2026"));
    }

    [Test]
    public async Task TeamService_AddMember_ShouldRespectMaxTeamMembersLimit()
    {
        var comp = new Competition { Title = "Test Comp", MaxTeamMembers = 1, IsOpenForRegistration = true };
        await this.dbContext.Competitions.AddAsync(comp);
        await this.dbContext.SaveChangesAsync();

        var teamService = new TeamService(this.dbContext);
        int teamId = await teamService.CreateAsync(new TeamFormModel
        {
            Name = "ByteBuilders",
            MentorName = "P. Tsenkov",
            ContactEmail = "team@test.bg",
            CompetitionId = comp.Id
        }, null);

        bool firstAdded = await teamService.AddMemberAsync(teamId, "Student One", "PPMGBurgas", 11);
        bool secondAdded = await teamService.AddMemberAsync(teamId, "Student Two", "PPMGBurgas", 11);

        Assert.That(firstAdded, Is.True);
        Assert.That(secondAdded, Is.False);
    }

    [Test]
    public async Task SubmissionAndLeaderboard_ShouldCalculateAverageScoreAndRankCorrectly()
    {
        var judge1 = new ApplicationUser { Id = "judge-1", UserName = "j1@test.bg", FirstName = "Ivan", LastName = "Ivanov" };
        var judge2 = new ApplicationUser { Id = "judge-2", UserName = "j2@test.bg", FirstName = "Maria", LastName = "Petrova" };
        var comp = new Competition { Title = "CodeClash Final", MaxTeamMembers = 3, IsOpenForRegistration = true };
        var team1 = new Team { Name = "Alpha", MentorName = "Mentor A", ContactEmail = "a@test.bg", Competition = comp };
        var team2 = new Team { Name = "Beta", MentorName = "Mentor B", ContactEmail = "b@test.bg", Competition = comp };

        await this.dbContext.Users.AddRangeAsync(judge1, judge2);
        await this.dbContext.Teams.AddRangeAsync(team1, team2);
        await this.dbContext.SaveChangesAsync();

        var submissionService = new SubmissionService(this.dbContext);
        var leaderboardService = new LeaderboardService(this.dbContext);

        int sub1Id = await submissionService.SubmitProjectAsync(new SubmissionFormModel
        {
            ProjectTitle = "Smart Garden",
            GitHubUrl = "https://github.com/test/garden",
            TeamId = team1.Id
        });

        int sub2Id = await submissionService.SubmitProjectAsync(new SubmissionFormModel
        {
            ProjectTitle = "School Newspaper",
            GitHubUrl = "https://github.com/test/news",
            TeamId = team2.Id
        });

        await submissionService.AddJudgeReviewAsync(new ReviewFormModel { ProjectSubmissionId = sub1Id, Points = 80, Comment = "Good work" }, judge1.Id);
        await submissionService.AddJudgeReviewAsync(new ReviewFormModel { ProjectSubmissionId = sub1Id, Points = 90, Comment = "Great architecture" }, judge2.Id);
        await submissionService.AddJudgeReviewAsync(new ReviewFormModel { ProjectSubmissionId = sub2Id, Points = 95, Comment = "Excellent UI" }, judge1.Id);

        var leaderboard = (await leaderboardService.GetLeaderboardAsync()).ToList();

        Assert.That(leaderboard.Count, Is.EqualTo(2));
        Assert.That(leaderboard[0].TeamName, Is.EqualTo("Beta"));
        Assert.That(leaderboard[0].Score, Is.EqualTo(95.0));
        Assert.That(leaderboard[1].TeamName, Is.EqualTo("Alpha"));
        Assert.That(leaderboard[1].Score, Is.EqualTo(85.0));
    }

    [Test]
    public async Task UpdateAsync_ShouldModifyTeamDetails()
    {
        var comp = new CodeClash.Data.Models.Competition
        {
            Title = "Тест Състезание",
            Description = "Описание",
            EventDate = DateTime.UtcNow.AddDays(5),
            MaxTeamMembers = 4,
            IsOpenForRegistration = true
        };
        await this.dbContext.Competitions.AddAsync(comp);
        await this.dbContext.SaveChangesAsync();

        var service = new CodeClash.Services.Data.TeamService(this.dbContext);
        int createdId = await service.CreateAsync(new CodeClash.Web.ViewModels.Teams.TeamFormModel
        {
            Name = "Начален Отбор",
            MentorName = "Георги Димитров",
            ContactEmail = "initial@pmgbs.com",
            CompetitionId = comp.Id
        }, "mentor-1");

        bool updated = await service.UpdateAsync(createdId, new CodeClash.Web.ViewModels.Teams.TeamFormModel
        {
            Name = "Обновен Отбор Бургас",
            MentorName = "Иван Петров",
            ContactEmail = "updated@pmgbs.com",
            CompetitionId = comp.Id
        });

        var details = await service.GetDetailsAsync(createdId);
        Assert.That(updated, Is.True);
        Assert.That(details, Is.Not.Null);
        Assert.That(details!.Name, Is.EqualTo("Обновен Отбор Бургас"));
        Assert.That(details.MentorName, Is.EqualTo("Иван Петров"));
        Assert.That(details.ContactEmail, Is.EqualTo("updated@pmgbs.com"));
    }
}
