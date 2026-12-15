using System.Security.Claims;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Teams;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using static CodeClash.Common.GeneralApplicationConstants;

namespace CodeClash.Controllers;

public class TeamController : Controller
{
    private readonly ITeamService teamService;
    private readonly ICompetitionService competitionService;

    public TeamController(
        ITeamService teamService,
        ICompetitionService competitionService)
    {
        this.teamService = teamService;
        this.competitionService = competitionService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? competitionId, string? searchTerm)
    {
        var teams = await this.teamService.AllAsync(competitionId, searchTerm);
        ViewBag.SearchTerm = searchTerm;
        return View(teams);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var team = await this.teamService.GetDetailsAsync(id);
        if (team == null)
        {
            return NotFound();
        }

        return View(team);
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Register(int? competitionId)
    {
        var openCompetitions = await this.competitionService.AllAsync(onlyOpen: true, itemsPerPage: 100);
        ViewBag.Competitions = new SelectList(openCompetitions.Competitions, "Id", "Title", competitionId);

        var model = new TeamFormModel();
        if (competitionId.HasValue)
        {
            model.CompetitionId = competitionId.Value;
        }

        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(TeamFormModel model)
    {
        if (!await this.competitionService.ExistsAsync(model.CompetitionId))
        {
            ModelState.AddModelError(nameof(model.CompetitionId), "Избраното състезание не съществува.");
        }

        if (!ModelState.IsValid)
        {
            var openCompetitions = await this.competitionService.AllAsync(onlyOpen: true, itemsPerPage: 100);
            ViewBag.Competitions = new SelectList(openCompetitions.Competitions, "Id", "Title", model.CompetitionId);
            return View(model);
        }

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        int teamId = await this.teamService.CreateAsync(model, userId);

        TempData["SuccessMessage"] = "Отборът беше регистриран успешно!";
        return RedirectToAction(nameof(Details), new { id = teamId });
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await this.teamService.GetForEditAsync(id);
        if (model == null)
        {
            return NotFound();
        }

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        bool canEdit = User.IsInRole(AdminRoleName) ||
                       (userId != null && await this.teamService.IsUserMentorOfTeamAsync(id, userId));
        if (!canEdit)
        {
            return Forbid();
        }

        var openCompetitions = await this.competitionService.AllAsync(itemsPerPage: 100);
        ViewBag.Competitions = new SelectList(openCompetitions.Competitions, "Id", "Title", model.CompetitionId);
        ViewBag.TeamId = id;
        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TeamFormModel model)
    {
        if (!await this.teamService.ExistsAsync(id))
        {
            return NotFound();
        }

        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        bool canEdit = User.IsInRole(AdminRoleName) ||
                       (userId != null && await this.teamService.IsUserMentorOfTeamAsync(id, userId));
        if (!canEdit)
        {
            return Forbid();
        }

        if (!await this.competitionService.ExistsAsync(model.CompetitionId))
        {
            ModelState.AddModelError(nameof(model.CompetitionId), "Избраното състезание не съществува.");
        }

        if (!ModelState.IsValid)
        {
            var openCompetitions = await this.competitionService.AllAsync(itemsPerPage: 100);
            ViewBag.Competitions = new SelectList(openCompetitions.Competitions, "Id", "Title", model.CompetitionId);
            ViewBag.TeamId = id;
            return View(model);
        }

        await this.teamService.UpdateAsync(id, model);
        TempData["SuccessMessage"] = "Данните за отбора бяха обновени успешно!";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddMember(int teamId, string fullName, string? schoolOrUniversity, int? grade)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            TempData["ErrorMessage"] = "Името на участника е задължително.";
            return RedirectToAction(nameof(Details), new { id = teamId });
        }

        bool added = await this.teamService.AddMemberAsync(teamId, fullName.Trim(), schoolOrUniversity?.Trim(), grade);
        if (!added)
        {
            TempData["ErrorMessage"] = "Неуспешно добавяне (отборът е достигнал максималния капацитет или не съществува).";
        }
        else
        {
            TempData["SuccessMessage"] = $"Участникът {fullName} беше добавен към отбора.";
        }

        return RedirectToAction(nameof(Details), new { id = teamId });
    }
}