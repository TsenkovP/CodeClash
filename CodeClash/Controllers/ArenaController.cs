using CodeClash.Hubs;
using Microsoft.AspNetCore.SignalR;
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
    private readonly IProblemDocumentImportService documentImportService;
    private readonly IHubContext<LeaderboardHub> leaderboardHub;
    private readonly ICompetitionService competitionService;
    private readonly UserManager<ApplicationUser> userManager;
    private readonly SignInManager<ApplicationUser> signInManager;

    public ArenaController(IArenaService arenaService, IProblemDocumentImportService documentImportService, ICompetitionService competitionService, UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IHubContext<LeaderboardHub> leaderboardHub)
    {
        this.arenaService = arenaService;
        this.documentImportService = documentImportService;
        this.leaderboardHub = leaderboardHub;
        this.competitionService = competitionService;
        this.userManager = userManager;
        this.signInManager = signInManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        bool isAdmin = User.IsInRole(AdminRoleName);
        var problems = await this.arenaService.GetAllProblemsAsync(userId, includeHidden: isAdmin);
        return View(problems);
    }

    [HttpGet]
    public async Task<IActionResult> Solve(int id)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        bool isAdmin = User.IsInRole(AdminRoleName);
        var model = await this.arenaService.GetProblemForSolveAsync(id, userId, includeHidden: isAdmin);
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

    [HttpPost]
    [Authorize(Roles = AdminRoleName)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleVisibility(int id)
    {
        bool ok = await this.arenaService.ToggleProblemVisibilityAsync(id);
        TempData[ok ? "SuccessMessage" : "ErrorMessage"] = ok
            ? "Видимостта на задачата беше променена."
            : "Задачата не беше намерена.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = AdminRoleName)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        bool deleted = await this.arenaService.DeleteProblemAsync(id);
        TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = deleted
            ? "Задачата и свързаните с нея тестове/решения бяха изтрити."
            : "Задачата не беше намерена.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = AdminRoleName)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BulkAction(int[]? selectedIds, string bulkOperation)
    {
        if (selectedIds == null || selectedIds.Length == 0)
        {
            TempData["ErrorMessage"] = "Моля, изберете поне една задача.";
            return RedirectToAction(nameof(Index));
        }

        switch (bulkOperation)
        {
            case "delete":
                int deletedCount = await this.arenaService.DeleteProblemsBulkAsync(selectedIds);
                TempData["SuccessMessage"] = $"Успешно изтрити задачи: {deletedCount}.";
                break;
            case "hide":
                int hiddenCount = await this.arenaService.SetProblemsVisibilityBulkAsync(selectedIds, isPublished: false);
                TempData["SuccessMessage"] = $"Скрити задачи: {hiddenCount}.";
                break;
            case "show":
                int shownCount = await this.arenaService.SetProblemsVisibilityBulkAsync(selectedIds, isPublished: true);
                TempData["SuccessMessage"] = $"Публикувани задачи: {shownCount}.";
                break;
            default:
                TempData["ErrorMessage"] = "Невалидна масова операция.";
                break;
        }

        return RedirectToAction(nameof(Index));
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

    [HttpGet]
    [Authorize(Roles = AdminRoleName)]
    public async Task<IActionResult> Import(int? competitionId = null)
    {
        var comps = await this.competitionService.AllAsync(itemsPerPage: 100);
        ViewBag.Competitions = new SelectList(comps.Competitions, "Id", "Title", competitionId);
        return View(new ProblemImportViewModel { CompetitionId = competitionId });
    }

    [HttpPost]
    [Authorize(Roles = AdminRoleName)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ParseDocument(IFormFile? documentFile, IFormFile? databaseFile, int? competitionId)
    {
        var comps = await this.competitionService.AllAsync(itemsPerPage: 100);
        ViewBag.Competitions = new SelectList(comps.Competitions, "Id", "Title", competitionId);

        if (documentFile == null || documentFile.Length == 0)
        {
            TempData["ErrorMessage"] = "Моля, изберете PDF (.pdf), Word (.docx) или текстов (.txt/.md) файл.";
            return View("Import", new ProblemImportViewModel { CompetitionId = competitionId });
        }

        try
        {
            using var stream = documentFile.OpenReadStream();
            using var dbStream = databaseFile != null && databaseFile.Length > 0 ? databaseFile.OpenReadStream() : null;
            var parsed = await this.documentImportService.ParseDocumentAsync(stream, documentFile.FileName, dbStream, databaseFile?.FileName);
            var model = new ProblemImportViewModel
            {
                CompetitionId = competitionId,
                SourceFileName = documentFile.FileName,
                Problems = parsed
            };
            TempData["SuccessMessage"] = $"Разчетени са {parsed.Count} задачи от „{documentFile.FileName}“. Прегледайте ги и натиснете „Запази в Арената“.";
            return View("Import", model);
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return View("Import", new ProblemImportViewModel { CompetitionId = competitionId });
        }
    }

    [HttpPost]
    [Authorize(Roles = AdminRoleName)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmImport(ProblemImportViewModel model)
    {
        var comps = await this.competitionService.AllAsync(itemsPerPage: 100);
        ViewBag.Competitions = new SelectList(comps.Competitions, "Id", "Title", model.CompetitionId);

        var selected = model.Problems.Where(p => p.Include).ToList();
        if (!selected.Any())
        {
            ModelState.AddModelError(string.Empty, "Изберете поне една задача за импортиране.");
            return View("Import", model);
        }

        if (!ModelState.IsValid)
        {
            return View("Import", model);
        }

        int createdCount = 0;
        foreach (var item in selected)
        {
            await this.arenaService.CreateProblemAsync(new CodingProblemFormModel
            {
                Title = item.Title,
                Description = item.Description,
                Language = item.Language,
                MaxPoints = item.MaxPoints,
                CompetitionId = model.CompetitionId,
                StarterCode = item.StarterCode,
                SetupSqlScript = item.SetupSqlScript,
                SampleInput = item.SampleInput,
                SampleExpectedOutput = item.SampleExpectedOutput,
                HiddenInput = item.HiddenInput,
                HiddenExpectedOutput = item.HiddenExpectedOutput
            });
            createdCount++;
        }

        TempData["SuccessMessage"] = $"Успешно добавихте {createdCount} задачи в Арената!";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = AdminRoleName)]
    public IActionResult DownloadDocxTemplate()
    {
        byte[] bytes = this.documentImportService.GenerateSampleDocxTemplate();
        return File(
            bytes,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "CodeClash_Shablon_Zadachi.docx");
    }

    [HttpGet]
    public IActionResult DownloadTextTemplate(string type = "csharp")
    {
        string content = type.Equals("sql", StringComparison.OrdinalIgnoreCase)
            ? "### Задача: <Заглавие на SQL задачата>\n\n" +
              "Описание:\n<Кратко условие и цел на заявката>\n\n" +
              "Таблици / Схема:\n<ИмеНаТаблица1(Колона1, Колона2, ...)>\n<ИмеНаТаблица2(Колона1, Колона2, ...)>\n\n" +
              "Вход:\n<Описание на наличните данни / условия>\n\n" +
              "Изход:\n<Очаквани колони и начин на подредба>\n\n" +
              "Примерен вход:\n<SQL заявка или входни данни>\n\n" +
              "Примерен изход:\n<Колона1 | Колона2>\n"
            : "### Задача: <Заглавие на C# задачата>\n\n" +
              "Описание:\n<Кратко и ясно условие на задачата>\n\n" +
              "Вход:\n<Описание на входните данни от конзолата>\n\n" +
              "Изход:\n<Описание на очаквания изход>\n\n" +
              "Ограничения:\nВреме: <напр. 1000 ms>\nПамет: <напр. 16 MB>\n\n" +
              "Примерен вход:\n<Ред 1>\n<Ред 2>\n\n" +
              "Примерен изход:\n<Очакван резултат>\n";

        string fileName = type.Equals("sql", StringComparison.OrdinalIgnoreCase)
            ? "CodeClash_Shablon_SQL.txt"
            : "CodeClash_Shablon_CSharp.txt";

        return File(System.Text.Encoding.UTF8.GetBytes(content), "text/plain; charset=utf-8", fileName);
    }
}