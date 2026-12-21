using System.Diagnostics;
using CodeClash.Data;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CodeClash.Controllers;

public class HomeController : Controller
{
    private readonly ICompetitionService competitionService;
    private readonly ILeaderboardService leaderboardService;
    private readonly ISmartTestService smartTestService;
    private readonly ApplicationDbContext dbContext;

    public HomeController(
        ICompetitionService competitionService,
        ILeaderboardService leaderboardService,
        ISmartTestService smartTestService,
        ApplicationDbContext dbContext)
    {
        this.competitionService = competitionService;
        this.leaderboardService = leaderboardService;
        this.smartTestService = smartTestService;
        this.dbContext = dbContext;
    }

    public async Task<IActionResult> Index()
    {
        var competitions = await this.competitionService.AllAsync(onlyOpen: true, currentPage: 1, itemsPerPage: 4);
        ViewBag.TopTeams = (await this.leaderboardService.GetLeaderboardAsync()).Take(5);

        ViewBag.TotalCompetitions = await this.dbContext.Competitions.CountAsync();
        ViewBag.TotalTeams = await this.dbContext.Teams.CountAsync();
        ViewBag.TotalProblems = await this.dbContext.CodingProblems.CountAsync();
        ViewBag.TotalSmartTests = this.smartTestService.GetAllTests().Count();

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
