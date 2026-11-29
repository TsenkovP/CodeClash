using CodeClash.Services.Data.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CodeClash.Controllers;

public class LeaderboardController : Controller
{
    private readonly ILeaderboardService leaderboardService;
    private readonly ICompetitionService competitionService;
    private readonly ILeaderboardExportService exportService;

    public LeaderboardController(
        ILeaderboardService leaderboardService,
        ICompetitionService competitionService,
        ILeaderboardExportService exportService)
    {
        this.leaderboardService = leaderboardService;
        this.competitionService = competitionService;
        this.exportService = exportService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? competitionId)
    {
        var entries = await this.leaderboardService.GetLeaderboardAsync(competitionId);
        var competitions = await this.competitionService.AllAsync(itemsPerPage: 100);

        ViewBag.Competitions = competitions.Competitions;
        ViewBag.SelectedCompetitionId = competitionId;

        return View(entries);
    }

    [HttpGet]
    public async Task<IActionResult> ExportExcel(int? competitionId)
    {
        var entries = await this.leaderboardService.GetLeaderboardAsync(competitionId);
        string title = await this.ResolveCompetitionTitleAsync(competitionId);

        byte[] content = this.exportService.ExportToExcel(entries, title);
        string fileName = $"CodeClash_Klasirane_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";

        return File(content,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }

    [HttpGet]
    public async Task<IActionResult> ExportPdf(int? competitionId)
    {
        var entries = await this.leaderboardService.GetLeaderboardAsync(competitionId);
        string title = await this.ResolveCompetitionTitleAsync(competitionId);

        byte[] content = this.exportService.ExportToPdf(entries, title);
        string fileName = $"CodeClash_Protokol_{DateTime.Now:yyyyMMdd_HHmm}.pdf";

        return File(content, "application/pdf", fileName);
    }

    private async Task<string> ResolveCompetitionTitleAsync(int? competitionId)
    {
        if (!competitionId.HasValue)
        {
            return "Всички състезания";
        }

        var competitions = await this.competitionService.AllAsync(itemsPerPage: 100);
        return competitions.Competitions
            .FirstOrDefault(c => c.Id == competitionId.Value)?.Title ?? $"Състезание #{competitionId.Value}";
    }
}
