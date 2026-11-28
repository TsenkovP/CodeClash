using CodeClash.Data;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Leaderboard;
using Microsoft.EntityFrameworkCore;

namespace CodeClash.Services.Data;

public class LeaderboardService : ILeaderboardService
{
    private readonly ApplicationDbContext dbContext;

    public LeaderboardService(ApplicationDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<IEnumerable<LeaderboardEntryViewModel>> GetLeaderboardAsync(int? competitionId = null)
    {
        var query = this.dbContext.ProjectSubmissions
            .Include(ps => ps.Team)
            .ThenInclude(t => t.Competition)
            .Include(ps => ps.Reviews)
            .AsNoTracking()
            .Where(ps => ps.Score.HasValue);

        if (competitionId.HasValue)
        {
            query = query.Where(ps => ps.Team.CompetitionId == competitionId.Value);
        }

        var entries = await query
            .OrderByDescending(ps => ps.Score)
            .ThenBy(ps => ps.SubmittedOn)
            .Select(ps => new LeaderboardEntryViewModel
            {
                TeamId = ps.TeamId,
                TeamName = ps.Team.Name,
                CompetitionTitle = ps.Team.Competition.Title,
                ProjectTitle = ps.ProjectTitle,
                GitHubUrl = ps.GitHubUrl,
                Score = ps.Score!.Value,
                ReviewsCount = ps.Reviews.Count
            })
            .ToListAsync();

        for (int i = 0; i < entries.Count; i++)
        {
            entries[i].Rank = i + 1;
        }

        return entries;
    }
}