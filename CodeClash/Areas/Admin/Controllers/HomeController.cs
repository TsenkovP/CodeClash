using CodeClash.Data.Models;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static CodeClash.Common.GeneralApplicationConstants;

namespace CodeClash.Areas.Admin.Controllers;

[Area(AdminAreaName)]
[Authorize(Roles = AdminRoleName)]
public class HomeController : Controller
{
    private readonly UserManager<ApplicationUser> userManager;
    private readonly ICompetitionService competitionService;
    private readonly ITeamService teamService;

    public HomeController(
        UserManager<ApplicationUser> userManager,
        ICompetitionService competitionService,
        ITeamService teamService)
    {
        this.userManager = userManager;
        this.competitionService = competitionService;
        this.teamService = teamService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var users = await this.userManager.Users.ToListAsync();
        var model = new List<UserRoleViewModel>();

        foreach (var user in users)
        {
            model.Add(new UserRoleViewModel
            {
                UserId = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = $"{user.FirstName} {user.LastName}".Trim(),
                Organization = user.Organization,
                IsAdmin = await this.userManager.IsInRoleAsync(user, AdminRoleName),
                IsJudge = await this.userManager.IsInRoleAsync(user, JudgeRoleName)
            });
        }

        var competitions = await this.competitionService.AllAsync(itemsPerPage: 100);
        var teams = await this.teamService.AllAsync();

        ViewBag.Competitions = competitions.Competitions;
        ViewBag.TeamsCount = teams.Count();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleJudgeRole(string userId)
    {
        var user = await this.userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return NotFound();
        }

        if (await this.userManager.IsInRoleAsync(user, JudgeRoleName))
        {
            await this.userManager.RemoveFromRoleAsync(user, JudgeRoleName);
            TempData["SuccessMessage"] = $"Ролята 'Жури' беше премахната от {user.Email}.";
        }
        else
        {
            await this.userManager.AddToRoleAsync(user, JudgeRoleName);
            TempData["SuccessMessage"] = $"Потребителят {user.Email} вече е член на журито.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCompetition(int id)
    {
        bool deleted = await this.competitionService.DeleteAsync(id);
        TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = deleted
            ? "Състезанието беше изтрито успешно."
            : "Състезанието не беше намерено.";

        return RedirectToAction(nameof(Index));
    }
}
