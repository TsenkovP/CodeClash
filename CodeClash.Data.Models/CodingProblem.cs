using System.ComponentModel.DataAnnotations;
using CodeClash.Common.Enums;

namespace CodeClash.Data.Models;

public class CodingProblem
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = null!;

    [Required]
    public string Description { get; set; } = null!;

    public ProblemLanguage Language { get; set; }

    [Required]
    public string StarterCode { get; set; } = string.Empty;

    /// <summary>
    /// SQL скрипт за създаване на таблици и начални данни (използва се при Language == Sql).
    /// </summary>
    public string? SetupSqlScript { get; set; }

    public int MaxPoints { get; set; } = 100;

    public int TimeLimitMs { get; set; } = 2000;

    public bool IsPublished { get; set; } = true;

    public int? CompetitionId { get; set; }
    public Competition? Competition { get; set; }

    public ICollection<ProblemTestCase> TestCases { get; set; } = new HashSet<ProblemTestCase>();
    public ICollection<CodeSubmission> Submissions { get; set; } = new HashSet<CodeSubmission>();
}
