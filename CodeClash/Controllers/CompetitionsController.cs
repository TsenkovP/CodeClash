using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Competitions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static CodeClash.Common.GeneralApplicationConstants;

namespace CodeClash.Controllers;

public class CompetitionsController : Controller
{
    private readonly ICompetitionService competitionService;

    public CompetitionsController(ICompetitionService competitionService)
    {
        this.competitionService = competitionService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] CompetitionsQueryModel query)
    {
        var result = await this.competitionService.AllAsync(
            query.SearchTerm,
            query.OnlyOpen,
            query.CurrentPage,
            DefaultPageSize);

        return View(result);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var competition = await this.competitionService.GetByIdAsync(id);
        if (competition == null)
        {
            return NotFound();
        }

        return View(competition);
    }

    [HttpGet]
    [Authorize(Roles = AdminRoleName)]
    public IActionResult Create()
    {
        return View(new CompetitionFormModel());
    }

    [HttpPost]
    [Authorize(Roles = AdminRoleName)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CompetitionFormModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        int newId = await this.competitionService.CreateAsync(model);
        TempData["SuccessMessage"] = "Състезанието беше създадено успешно!";
        return RedirectToAction(nameof(Details), new { id = newId });
    }

    [HttpGet]
    [Authorize(Roles = AdminRoleName)]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await this.competitionService.GetForEditAsync(id);
        if (model == null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = AdminRoleName)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CompetitionFormModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        bool updated = await this.competitionService.EditAsync(id, model);
        if (!updated)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Промените по състезанието са запазени.";
        return RedirectToAction(nameof(Details), new { id });
    }
}