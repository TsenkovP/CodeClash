using System.ComponentModel.DataAnnotations;
using CodeClash.Common.Enums;

namespace CodeClash.Web.ViewModels.Arena;

public class CodingProblemFormModel
{
    [Required(ErrorMessage = "Заглавието е задължително.")]
    [MaxLength(150)]
    [Display(Name = "Заглавие на задачата")]
    public string Title { get; set; } = null!;

    [Required(ErrorMessage = "Условието е задължително.")]
    [Display(Name = "Условие на задачата")]
    public string Description { get; set; } = null!;

    [Display(Name = "Език за програмиране")]
    public ProblemLanguage Language { get; set; }

    [Display(Name = "Начален шаблон на кода")]
    public string? StarterCode { get; set; }

    [Display(Name = "SQL инициализиращ скрипт (само за SQL задачи)")]
    public string? SetupSqlScript { get; set; }

    [Range(10, 500)]
    [Display(Name = "Максимален брой точки")]
    public int MaxPoints { get; set; } = 100;

    [Display(Name = "Състезание (по избор)")]
    public int? CompetitionId { get; set; }

    [Display(Name = "Примерен Вход (Test 1 - по избор)")]
    public string? SampleInput { get; set; }

    [Required(ErrorMessage = "Добавете очаквания изход за Тест 1.")]
    [Display(Name = "Очакван Изход (Test 1)")]
    public string? SampleExpectedOutput { get; set; } = null!;

    [Display(Name = "Скрит Тест Вход (Test 2 - по избор)")]
    public string? HiddenInput { get; set; }

    [Display(Name = "Скрит Тест Очакван Изход (Test 2 - по избор)")]
    public string? HiddenExpectedOutput { get; set; }
}
