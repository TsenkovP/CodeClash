using CodeClash.Services.Data.Contracts;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.SmartTest;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static CodeClash.Common.GeneralApplicationConstants;

namespace CodeClash.Controllers;

public class TestsController : Controller
{
    private readonly ISmartTestService smartTestService;

    public TestsController(ISmartTestService smartTestService)
    {
        this.smartTestService = smartTestService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var allRecent = this.smartTestService.GetRecentResults(15);
        bool isStaff = this.User.IsInRole(AdminRoleName) || this.User.IsInRole(JudgeRoleName);
        if (isStaff)
        {
            ViewBag.RecentResults = allRecent;
        }
        else if (this.User.Identity?.IsAuthenticated == true && !string.IsNullOrEmpty(this.User.Identity.Name))
        {
            ViewBag.RecentResults = allRecent.Where(r => string.Equals(r.StudentName, this.User.Identity.Name, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        else
        {
            ViewBag.RecentResults = new List<SmartTestResultViewModel>();
        }

        var tests = this.smartTestService.GetAllTests();
        return View(tests);
    }

    [HttpGet]
    public IActionResult Take(int id)
    {
        var test = this.smartTestService.GetTestForTaking(id);
        if (test == null)
        {
            return NotFound();
        }

        return View(test);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Submit(SmartTestSubmissionInputModel input)
    {
        string studentName = this.User.Identity?.IsAuthenticated == true
            ? (this.User.Identity.Name ?? "Участник")
            : "Гост ученик";

        var result = this.smartTestService.EvaluateSubmission(input, studentName);
        if (result == null)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Result), new { id = result.AttemptId });
    }

    [HttpGet]
    public IActionResult Result(string id)
    {
        var result = this.smartTestService.GetResultById(id);
        if (result == null)
        {
            return NotFound();
        }

        bool isStaff = this.User.IsInRole(AdminRoleName) || this.User.IsInRole(JudgeRoleName);
        bool isOwner = this.User.Identity?.IsAuthenticated == true &&
                       string.Equals(result.StudentName, this.User.Identity.Name, StringComparison.OrdinalIgnoreCase);

        // За "Гост ученик" оставяме достъпа само ако не е влязъл друг ученик, иначе изискваме собственост или роля
        if (!isStaff && !isOwner && result.StudentName != "Гост ученик")
        {
            return Forbid();
        }

        return View(result);
    }

    [HttpGet]
    [Authorize(Roles = AdminRoleName + "," + JudgeRoleName)]
    public IActionResult Review()
    {
        var results = this.smartTestService.GetRecentResults(100);
        return View(results);
    }

    [HttpPost]
    [Authorize(Roles = AdminRoleName + "," + JudgeRoleName)]
    [ValidateAntiForgeryToken]
    public IActionResult UpdateQuestionScore(string attemptId, int questionNumber, int newPoints)
    {
        bool ok = this.smartTestService.UpdateAttemptQuestionScore(attemptId, questionNumber, newPoints);
        TempData[ok ? "SuccessMessage" : "ErrorMessage"] = ok
            ? $"Точките за въпрос №{questionNumber} бяха обновени успешно."
            : "Неуспешно обновяване на оценката.";
        return RedirectToAction(nameof(Result), new { id = attemptId });
    }

    [HttpGet]
    [Authorize(Roles = AdminRoleName + "," + JudgeRoleName)]
    public IActionResult Import()
    {
        return View();
    }

    [HttpPost]
    [Authorize(Roles = AdminRoleName + "," + JudgeRoleName)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(IFormFile? documentFile)
    {
        if (documentFile == null || documentFile.Length == 0)
        {
            TempData["ErrorMessage"] = "Моля, изберете файл (.docx, .pdf или .txt) с тестови въпроси.";
            return View();
        }

        using var stream = documentFile.OpenReadStream();
        var parsedModel = await this.smartTestService.ParseTestFromDocumentAsync(stream, documentFile.FileName);

        if (!parsedModel.Questions.Any())
        {
            TempData["ErrorMessage"] = "Не бяха разпознати номерирани въпроси (1., 2., ...) в документа.";
            return View();
        }

        TempData["SuccessMessage"] = $"Успешно разпознати {parsedModel.Questions.Count} въпроса от „{documentFile.FileName}“! Прегледайте и публикувайте теста.";
        return View("Create", parsedModel);
    }

    [HttpGet]
    [Authorize(Roles = AdminRoleName + "," + JudgeRoleName)]
    public IActionResult DownloadSampleTemplate()
    {
        byte[] bytes = this.smartTestService.GenerateSampleTestDocxTemplate();
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "CodeClash_SmartTest_Template.docx");
    }

    [HttpGet]
    [Authorize(Roles = AdminRoleName + "," + JudgeRoleName)]
    public IActionResult Create()
    {
        var model = new SmartTestCreateViewModel
        {
            Title = "SmartTest: Контролна работа",
            Subject = "Информатика и ИТ",
            DurationMinutes = 20,
            Questions = new List<SmartQuestionCreateInputModel>
            {
                new() { Type = SmartQuestionType.SingleChoice, Points = 5 },
                new() { Type = SmartQuestionType.OpenAnswer, Points = 10 }
            }
        };
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = AdminRoleName + "," + JudgeRoleName)]
    [ValidateAntiForgeryToken]
    public IActionResult Create(SmartTestCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        int createdId = this.smartTestService.CreateTest(model);
        TempData["SuccessMessage"] = $"Тестът „{model.Title}“ беше създаден успешно!";
        return RedirectToAction(nameof(Take), new { id = createdId });
    }

    [HttpGet]
    [Authorize(Roles = AdminRoleName)]
    public IActionResult Edit(int id)
    {
        var model = this.smartTestService.GetTestForEdit(id);
        if (model == null)
        {
            return NotFound();
        }

        ViewBag.TestId = id;
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = AdminRoleName)]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(int id, SmartTestCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.TestId = id;
            return View(model);
        }

        bool updated = this.smartTestService.UpdateTest(id, model);
        if (!updated)
        {
            return NotFound();
        }

        TempData["SuccessMessage"] = $"Тестът „{model.Title}“ беше обновен успешно!";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Authorize(Roles = AdminRoleName)]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        bool deleted = this.smartTestService.DeleteTest(id);
        TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = deleted
            ? "Тестът беше изтрит."
            : "Тестът не беше намерен.";
        return RedirectToAction(nameof(Index));
    }
    [HttpGet]
    [Authorize(Roles = AdminRoleName + "," + JudgeRoleName)]
    public IActionResult ExportCsv()
    {
        byte[] bytes = this.smartTestService.ExportResultsCsv();
        string fileName = $"SmartTest_Results_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    [HttpGet]
    [Authorize(Roles = AdminRoleName + "," + JudgeRoleName)]
    public IActionResult ExportPdf()
    {
        byte[] bytes = this.smartTestService.ExportResultsPdf();
        string fileName = $"SmartTest_Results_{DateTime.Now:yyyyMMdd_HHmm}.pdf";
        return File(bytes, "application/pdf", fileName);
    
        }


        [HttpPost]
        public async Task<IActionResult> AskAi(
            [FromBody] AiAskRequest request,
            [FromServices] IAiAssistantService aiService,
            CancellationToken cancellationToken)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Prompt))
            {
                return BadRequest(new { answer = "Моля, въведете въпрос." });
            }

            var mode = request.Mode?.ToLowerInvariant() switch
            {
                "student" => "student",
                "teacher-question" => "teacher-question",
                "teacher-grade" => "teacher-grade",
                _ => "teacher"
            };

            var answer = await aiService.AskAsync(request.Prompt, mode, request.Context, cancellationToken);
            return Ok(new { answer });
        }

        public class AiAskRequest
        {
            public string Prompt { get; set; } = string.Empty;
            public string Mode { get; set; } = "teacher";
            public string? Context { get; set; }
        }

}
