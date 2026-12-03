using System.ComponentModel.DataAnnotations;
using CodeClash.Common.Enums;

namespace CodeClash.Web.ViewModels.Arena;

public class ProblemImportViewModel
{
    [Display(Name = "Състезание (по избор, прилага се за всички импортирани задачи)")]
    public int? CompetitionId { get; set; }

    public string? SourceFileName { get; set; }

    public List<ImportedProblemItemViewModel> Problems { get; set; } = new();
}

public class ImportedProblemItemViewModel
{
    public bool Include { get; set; } = true;

    [Required(ErrorMessage = "Заглавието е задължително.")]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Условието е задължително.")]
    public string Description { get; set; } = string.Empty;

    public ProblemLanguage Language { get; set; } = ProblemLanguage.CSharp;

    [Range(10, 500)]
    public int MaxPoints { get; set; } = 100;

    public string? StarterCode { get; set; }

    public string? SetupSqlScript { get; set; }

    public string? SampleInput { get; set; }

    [Required(ErrorMessage = "Добавете очакван изход за примерен тест.")]
    public string SampleExpectedOutput { get; set; } = string.Empty;

    public string? HiddenInput { get; set; }

    public string? HiddenExpectedOutput { get; set; }
}
