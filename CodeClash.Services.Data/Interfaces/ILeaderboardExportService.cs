using CodeClash.Web.ViewModels.Leaderboard;

namespace CodeClash.Services.Data.Interfaces;

public interface ILeaderboardExportService
{
    byte[] ExportToExcel(IEnumerable<LeaderboardEntryViewModel> entries, string competitionTitle);
    byte[] ExportToPdf(IEnumerable<LeaderboardEntryViewModel> entries, string competitionTitle);
}
