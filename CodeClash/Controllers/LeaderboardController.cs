using CodeClash.Services.Data.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CodeClash.Controllers;

public class LeaderboardController : Controller
{
    private readonly ILeaderboardService leaderboardService;
    private readonly ICompetitionService competitionService;

    public LeaderboardController(
        ILeaderboardService leaderboardService,
        ICompetitionService competitionService)
    {
        this.leaderboardService = leaderboardService;
        this.competitionService = competitionService;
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
}