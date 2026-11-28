using CodeClash.Web.ViewModels.Leaderboard;

namespace CodeClash.Services.Data.Interfaces;

public interface ILeaderboardService
{
    Task<IEnumerable<LeaderboardEntryViewModel>> GetLeaderboardAsync(int? competitionId = null);
}