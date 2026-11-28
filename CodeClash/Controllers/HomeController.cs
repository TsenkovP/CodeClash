using System.Diagnostics;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Common;
using Microsoft.AspNetCore.Mvc;

namespace CodeClash.Controllers;

public class HomeController : Controller
{
    private readonly ICompetitionService competitionService;
    private readonly ILeaderboardService leaderboardService;

    public HomeController(
        ICompetitionService competitionService,
        ILeaderboardService leaderboardService)
    {
        this.competitionService = competitionService;
        this.leaderboardService = leaderboardService;
    }

    public async Task<IActionResult> Index()
    {
        var competitions = await this.competitionService.AllAsync(onlyOpen: true, currentPage: 1, itemsPerPage: 3);
        ViewBag.TopTeams = (await this.leaderboardService.GetLeaderboardAsync()).Take(5);
        return View(competitions.Competitions);
    }

    [Route("Home/Error/{statusCode?}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error(int? statusCode)
    {
        if (statusCode == 404)
        {
            return View("NotFound");
        }

        var model = new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
            StatusCode = statusCode ?? 500,
            Message = "Възникна неочаквана сървърна грешка. Нашият екип е уведомен."
        };

        return View(model);
    }
}