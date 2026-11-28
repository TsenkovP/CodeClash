namespace CodeClash.Web.ViewModels.Leaderboard;

public class LeaderboardEntryViewModel
{
    public int Rank { get; set; }
    public int TeamId { get; set; }
    public string TeamName { get; set; } = null!;
    public string CompetitionTitle { get; set; } = null!;
    public string ProjectTitle { get; set; } = null!;
    public string GitHubUrl { get; set; } = null!;
    public double Score { get; set; }
    public int ReviewsCount { get; set; }
}