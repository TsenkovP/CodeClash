using CodeClash.Common.Enums;
using CodeClash.Data;
using CodeClash.Data.Models;
using CodeClash.Hubs;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using static CodeClash.Common.GeneralApplicationConstants;

namespace CodeClash.Areas.Admin.Controllers;

[Area(AdminAreaName)]
[Authorize(Roles = AdminRoleName + "," + JudgeRoleName)]
public class HomeController : Controller
{
    private readonly UserManager<ApplicationUser> userManager;
    private readonly ICompetitionService competitionService;
    private readonly ITeamService teamService;
    private readonly ApplicationDbContext dbContext;
    private readonly IHubContext<LeaderboardHub> leaderboardHub;

    public HomeController(
        UserManager<ApplicationUser> userManager,
        ICompetitionService competitionService,
        ITeamService teamService,
        ApplicationDbContext dbContext,
        IHubContext<LeaderboardHub> leaderboardHub)
    {
        this.userManager = userManager;
        this.competitionService = competitionService;
        this.teamService = teamService;
        this.dbContext = dbContext;
        this.leaderboardHub = leaderboardHub;
    }

    [HttpGet]
    [Authorize(Roles = AdminRoleName)]
    public async Task<IActionResult> Index()
    {
        var users = await this.userManager.Users
            .OrderBy(u => u.Email)
            .ToListAsync();

        var teamsList = await this.dbContext.Teams
            .AsNoTracking()
            .Select(t => new { t.Name, t.MentorUserId, t.ContactEmail })
            .ToListAsync();

        var submissionCounts = await this.dbContext.CodeSubmissions
            .AsNoTracking()
            .GroupBy(s => s.UserId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserId, x => x.Count);

        var model = new List<UserRoleViewModel>();

        foreach (var user in users)
        {
            var team = teamsList.FirstOrDefault(t =>
                t.MentorUserId == user.Id ||
                (!string.IsNullOrEmpty(user.Email) && string.Equals(t.ContactEmail, user.Email, StringComparison.OrdinalIgnoreCase)));

            model.Add(new UserRoleViewModel
            {
                UserId = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = $"{user.FirstName} {user.LastName}".Trim(),
                Organization = user.Organization,
                EmailConfirmed = user.EmailConfirmed,
                TeamName = team?.Name,
                SubmissionsCount = submissionCounts.TryGetValue(user.Id, out int cnt) ? cnt : 0,
                IsAdmin = await this.userManager.IsInRoleAsync(user, AdminRoleName),
                IsJudge = await this.userManager.IsInRoleAsync(user, JudgeRoleName)
            });
        }

        var competitions = await this.competitionService.AllAsync(itemsPerPage: 100);
        var teams = await this.teamService.AllAsync();

        ViewBag.Competitions = competitions.Competitions;
        ViewBag.TeamsCount = teams.Count();
        ViewBag.SubmissionsCount = await this.dbContext.CodeSubmissions.CountAsync();

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = AdminRoleName)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(string userId)
    {
        var user = await this.userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return NotFound();
        }

        if (await this.userManager.IsInRoleAsync(user, AdminRoleName))
        {
            TempData["ErrorMessage"] = "Не можете да изтриете администраторски акаунт.";
            return RedirectToAction(nameof(Index));
        }

        var userSubmissions = await this.dbContext.CodeSubmissions
            .Where(s => s.UserId == userId)
            .ToListAsync();
        if (userSubmissions.Any())
        {
            this.dbContext.CodeSubmissions.RemoveRange(userSubmissions);
            await this.dbContext.SaveChangesAsync();
        }

        var result = await this.userManager.DeleteAsync(user);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded
            ? $"Потребителят {user.Email} беше изтрит успешно."
            : "Възникна грешка при изтриването на потребителя.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = AdminRoleName)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeUserRole(string userId, string selectedRole)
    {
        if (!this.User.IsInRole(AdminRoleName))
        {
            return Forbid();
        }

        var user = await this.userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return NotFound();
        }

        string? currentUserId = this.userManager.GetUserId(this.User);
        if (user.Id == currentUserId && selectedRole != AdminRoleName)
        {
            TempData["ErrorMessage"] = "Не можете да премахнете собствената си администраторска роля.";
            return RedirectToAction(nameof(Index));
        }

        bool isCurrentlyAdmin = await this.userManager.IsInRoleAsync(user, AdminRoleName);
        if (isCurrentlyAdmin && selectedRole != AdminRoleName)
        {
            var allAdmins = await this.userManager.GetUsersInRoleAsync(AdminRoleName);
            if (allAdmins.Count <= 1)
            {
                TempData["ErrorMessage"] = "В системата трябва да остане поне един администратор.";
                return RedirectToAction(nameof(Index));
            }
        }

        var existingRoles = await this.userManager.GetRolesAsync(user);
        if (existingRoles.Any())
        {
            await this.userManager.RemoveFromRolesAsync(user, existingRoles);
        }

        if (selectedRole == AdminRoleName)
        {
            await this.userManager.AddToRoleAsync(user, AdminRoleName);
            TempData["SuccessMessage"] = $"Потребителят {user.Email} вече има роля Administrator.";
        }
        else if (selectedRole == JudgeRoleName)
        {
            await this.userManager.AddToRoleAsync(user, JudgeRoleName);
            TempData["SuccessMessage"] = $"Потребителят {user.Email} вече има роля Judge (Жури).";
        }
        else
        {
            await this.userManager.AddToRoleAsync(user, UserRoleName);
            TempData["SuccessMessage"] = $"Ролята на {user.Email} беше променена на User.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = AdminRoleName)]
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
    [Authorize(Roles = AdminRoleName)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCompetition(int id)
    {
        bool deleted = await this.competitionService.DeleteAsync(id);
        TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = deleted
            ? "Състезанието беше изтрито успешно."
            : "Състезанието не беше намерено.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Submissions(int? competitionId = null, int? problemId = null, SubmissionStatus? status = null)
    {
        var query = this.dbContext.CodeSubmissions
            .Include(s => s.User)
            .Include(s => s.CodingProblem)
                .ThenInclude(p => p.Competition)
            .AsNoTracking()
            .AsQueryable();

        if (competitionId.HasValue)
        {
            query = query.Where(s => s.CodingProblem.CompetitionId == competitionId.Value);
        }

        if (problemId.HasValue)
        {
            query = query.Where(s => s.CodingProblemId == problemId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(s => s.Status == status.Value);
        }

        var submissions = await query
            .OrderByDescending(s => s.SubmittedOn)
            .Take(200)
            .ToListAsync();

        var userIds = submissions.Select(s => s.UserId).Distinct().ToList();
        var userEmails = submissions.Select(s => s.User.Email).Where(e => e != null).Distinct().ToList();
        var userTeams = await this.dbContext.Teams
            .Where(t => (t.MentorUserId != null && userIds.Contains(t.MentorUserId)) || userEmails.Contains(t.ContactEmail))
            .Select(t => new { t.Name, t.MentorUserId, t.ContactEmail })
            .ToListAsync();

        var list = submissions.Select(s =>
        {
            var team = userTeams.FirstOrDefault(t => t.MentorUserId == s.UserId || string.Equals(t.ContactEmail, s.User.Email, StringComparison.OrdinalIgnoreCase));
            return new SubmissionListItemViewModel
            {
                Id = s.Id,
                StudentName = $"{s.User.FirstName} {s.User.LastName}".Trim(),
                StudentEmail = s.User.Email ?? string.Empty,
                TeamName = team?.Name,
                ProblemId = s.CodingProblemId,
                ProblemTitle = s.CodingProblem.Title,
                Language = s.CodingProblem.Language,
                CompetitionTitle = s.CodingProblem.Competition?.Title,
                Status = s.Status,
                PassedTests = s.PassedTests,
                TotalTests = s.TotalTests,
                EarnedPoints = s.EarnedPoints,
                MaxPoints = s.CodingProblem.MaxPoints,
                ExecutionTimeMs = s.ExecutionTimeMs,
                SubmittedOn = s.SubmittedOn
            };
        }).ToList();

        var comps = await this.competitionService.AllAsync(itemsPerPage: 100);
        var problems = await this.dbContext.CodingProblems
            .AsNoTracking()
            .OrderBy(p => p.Title)
            .Select(p => new { p.Id, p.Title })
            .ToListAsync();

        ViewBag.Competitions = new SelectList(comps.Competitions, "Id", "Title", competitionId);
        ViewBag.Problems = new SelectList(problems, "Id", "Title", problemId);
        ViewBag.SelectedStatus = status;

        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> SubmissionDetails(int id)
    {
        var s = await this.dbContext.CodeSubmissions
            .Include(x => x.User)
            .Include(x => x.CodingProblem)
                .ThenInclude(p => p.Competition)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (s == null)
        {
            return NotFound();
        }

        var team = await this.dbContext.Teams
            .Where(t => t.MentorUserId == s.UserId || t.ContactEmail == s.User.Email)
            .Select(t => t.Name)
            .FirstOrDefaultAsync();

        var model = new SubmissionDetailReviewViewModel
        {
            Id = s.Id,
            StudentName = $"{s.User.FirstName} {s.User.LastName}".Trim(),
            StudentEmail = s.User.Email ?? string.Empty,
            TeamName = team,
            ProblemId = s.CodingProblemId,
            ProblemTitle = s.CodingProblem.Title,
            Language = s.CodingProblem.Language,
            CompetitionTitle = s.CodingProblem.Competition?.Title,
            Status = s.Status,
            PassedTests = s.PassedTests,
            TotalTests = s.TotalTests,
            EarnedPoints = s.EarnedPoints,
            MaxPoints = s.CodingProblem.MaxPoints,
            ExecutionTimeMs = s.ExecutionTimeMs,
            SubmittedOn = s.SubmittedOn,
            SourceCode = s.SourceCode,
            FeedbackMessage = s.FeedbackMessage
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSubmissionScore(int id, int earnedPoints, SubmissionStatus status, string? feedbackMessage)
    {
        var s = await this.dbContext.CodeSubmissions
            .Include(x => x.CodingProblem)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (s == null)
        {
            return NotFound();
        }

        s.EarnedPoints = Math.Clamp(earnedPoints, 0, s.CodingProblem.MaxPoints);
        s.Status = status;
        s.FeedbackMessage = feedbackMessage;

        await this.dbContext.SaveChangesAsync();
        await this.leaderboardHub.Clients.All.SendAsync("LeaderboardUpdated", new { submissionId = s.Id });

        TempData["SuccessMessage"] = $"Оценката за решение #{s.Id} беше обновена ({s.EarnedPoints} / {s.CodingProblem.MaxPoints} т.).";
        return RedirectToAction(nameof(SubmissionDetails), new { id = s.Id });
    }
}
