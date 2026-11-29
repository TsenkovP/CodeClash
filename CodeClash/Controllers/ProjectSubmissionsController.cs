using System.Security.Claims;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Submissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static CodeClash.Common.GeneralApplicationConstants;

namespace CodeClash.Controllers;

public class ProjectSubmissionsController : Controller
{
    private readonly ISubmissionService submissionService;
    private readonly ITeamService teamService;
    private readonly IGitHubService gitHubService;

    public ProjectSubmissionsController(
        ISubmissionService submissionService,
        ITeamService teamService,
        IGitHubService gitHubService)
    {
        this.submissionService = submissionService;
        this.teamService = teamService;
        this.gitHubService = gitHubService;
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var submission = await this.submissionService.GetDetailsAsync(id);
        if (submission == null)
        {
            return NotFound();
        }

        return View(submission);
    }

    [HttpGet]
    public async Task<IActionResult> VerifyGitHubRepo(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return BadRequest(new { isAccessible = false, errorMessage = "Въведете GitHub URL." });
        }

        var info = await this.gitHubService.GetRepositoryInfoAsync(url);
        return Json(info);
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Submit(int teamId)
    {
        if (!await this.teamService.ExistsAsync(teamId))
        {
            return NotFound();
        }

        return View(new SubmissionFormModel { TeamId = teamId });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(SubmissionFormModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        int submissionId = await this.submissionService.SubmitProjectAsync(model);
        TempData["SuccessMessage"] = "Проектът беше успешно качен за оценяване!";
        return RedirectToAction(nameof(Details), new { id = submissionId });
    }

    [HttpPost]
    [Authorize(Roles = $"{AdminRoleName},{JudgeRoleName}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(ReviewFormModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Моля, попълнете валидни точки и коментар.";
            return RedirectToAction(nameof(Details), new { id = model.ProjectSubmissionId });
        }

        string judgeId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        bool reviewed = await this.submissionService.AddJudgeReviewAsync(model, judgeId);

        if (!reviewed)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = "Оценката и рецензията бяха записани!";
        return RedirectToAction(nameof(Details), new { id = model.ProjectSubmissionId });
    }
}
