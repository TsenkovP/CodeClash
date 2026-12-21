using System.Security.Claims;
using CodeClash.Data;
using CodeClash.Data.Models;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CodeClash.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly ApplicationDbContext dbContext;
    private readonly UserManager<ApplicationUser> userManager;
    private readonly ISmartTestService smartTestService;

    public ProfileController(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        ISmartTestService smartTestService)
    {
        this.dbContext = dbContext;
        this.userManager = userManager;
        this.smartTestService = smartTestService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = userId != null ? await this.userManager.FindByIdAsync(userId) : null;
        if (user == null)
        {
            return Challenge();
        }

        string fullName = $"{user.FirstName} {user.LastName}".Trim();
        if (string.IsNullOrWhiteSpace(fullName))
        {
            fullName = user.Email ?? "Потребител";
        }

        var submissions = await this.dbContext.CodeSubmissions
            .Include(s => s.CodingProblem)
            .AsNoTracking()
            .Where(s => s.UserId == user.Id)
            .OrderByDescending(s => s.SubmittedOn)
            .Take(50)
            .Select(s => new MyArenaSubmissionItem
            {
                Id = s.Id,
                ProblemId = s.CodingProblemId,
                ProblemTitle = s.CodingProblem.Title,
                Language = s.CodingProblem.Language.ToString(),
                Status = s.Status,
                EarnedPoints = s.EarnedPoints,
                MaxPoints = s.CodingProblem.MaxPoints,
                PassedTests = s.PassedTests,
                TotalTests = s.TotalTests,
                SubmittedOn = s.SubmittedOn
            })
            .ToListAsync();

        var teams = await this.dbContext.Teams
            .Include(t => t.Competition)
            .Include(t => t.ProjectSubmission)
            .AsNoTracking()
            .Where(t => t.MentorUserId == user.Id ||
                        (!string.IsNullOrEmpty(user.Email) && t.ContactEmail == user.Email))
            .OrderByDescending(t => t.RegisteredOn)
            .Select(t => new MyTeamItem
            {
                Id = t.Id,
                Name = t.Name,
                CompetitionTitle = t.Competition.Title,
                Score = t.ProjectSubmission != null ? t.ProjectSubmission.Score : null
            })
            .ToListAsync();

        var testResults = this.smartTestService
            .GetRecentResults(100)
            .Where(r =>
                string.Equals(r.StudentName, user.Email, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(r.StudentName, user.UserName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(r.StudentName, fullName, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var model = new MyResultsViewModel
        {
            FullName = fullName,
            Email = user.Email ?? string.Empty,
            Organization = user.Organization,
            TotalArenaSubmissions = submissions.Count,
            AcceptedArenaSubmissions = submissions
                .Where(s => s.EarnedPoints == s.MaxPoints && s.MaxPoints > 0)
                .Select(s => s.ProblemId)
                .Distinct()
                .Count(),
            TotalArenaPoints = submissions
                .GroupBy(s => s.ProblemId)
                .Sum(g => g.Max(x => x.EarnedPoints)),
            ArenaSubmissions = submissions,
            TestResults = testResults,
            Teams = teams
        };

        return View(model);
    }
}
