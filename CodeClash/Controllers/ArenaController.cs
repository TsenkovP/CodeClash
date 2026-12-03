using System.Security.Claims;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Arena;
using CodeClash.Data.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using static CodeClash.Common.GeneralApplicationConstants;

namespace CodeClash.Controllers;

public class ArenaController : Controller
{
    private readonly IArenaService arenaService;
    private readonly ICompetitionService competitionService;
    private readonly UserManager<ApplicationUser> userManager;
    private readonly SignInManager<ApplicationUser> signInManager;

    public ArenaController(IArenaService arenaService, ICompetitionService competitionService, UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
    {
        this.arenaService = arenaService;
        this.competitionService = competitionService;
        this.userManager = userManager;
        this.signInManager = signInManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var problems = await this.arenaService.GetAllProblemsAsync(userId);
        return View(problems);
    }

    [HttpGet]
    public async Task<IActionResult> Solve(int id)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var model = await this.arenaService.GetProblemForSolveAsync(id, userId);
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(int id, string sourceCode)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        if (await this.userManager.FindByIdAsync(userId) == null)
        {
            await this.signInManager.SignOutAsync();
            TempData["ErrorMessage"] = "Сесията Ви е изтекла след обновяване на сървъра. Моля, влезте отново.";
            return RedirectToPage("/Account/Login", new { area = "Identity" });
        }

        if (string.IsNullOrWhiteSpace(sourceCode))
        {
            TempData["ErrorMessage"] = "Моля, въведете решение преди изпращане.";
            return RedirectToAction(nameof(Solve), new { id });
        }

        try
        {
            var result = await this.arenaService.EvaluateSubmissionAsync(id, sourceCode, userId);
            TempData[result.Status == CodeClash.Common.Enums.SubmissionStatus.Accepted ? "SuccessMessage" : "ErrorMessage"] =
                $"Резултат: {result.Status} ({result.PassedTests}/{result.TotalTests} теста, {result.EarnedPoints} т., {result.ExecutionTimeMs} ms)";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Solve), new { id });
    }

    [HttpGet]
    [Authorize(Roles = AdminRoleName)]
    public async Task<IActionResult> Create(int? competitionId = null)
    {
        var comps = await this.competitionService.AllAsync(itemsPerPage: 100);
        ViewBag.Competitions = new SelectList(comps.Competitions, "Id", "Title", competitionId);
        return View(new CodingProblemFormModel { CompetitionId = competitionId });
    }

    [HttpPost]
    [Authorize(Roles = AdminRoleName)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CodingProblemFormModel model)
    {
        if (!ModelState.IsValid)
        {
            var comps = await this.competitionService.AllAsync(itemsPerPage: 100);
            ViewBag.Competitions = new SelectList(comps.Competitions, "Id", "Title");
            return View(model);
        }

        int id = await this.arenaService.CreateProblemAsync(model);
        TempData["SuccessMessage"] = "Задачата беше създадена успешно!";
        return RedirectToAction(nameof(Solve), new { id });
    }
}
