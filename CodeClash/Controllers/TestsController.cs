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
        ViewBag.RecentResults = this.smartTestService.GetRecentResults(15);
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

        return View(result);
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
}
