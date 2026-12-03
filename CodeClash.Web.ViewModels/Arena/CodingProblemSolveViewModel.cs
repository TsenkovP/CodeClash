using System.ComponentModel.DataAnnotations;
using CodeClash.Common.Enums;

namespace CodeClash.Web.ViewModels.Arena;

public class CodingProblemSolveViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = null!;
    public string Description { get; set; } = null!;
    public ProblemLanguage Language { get; set; }
    public int MaxPoints { get; set; }
    public int TimeLimitMs { get; set; }
    public string? SetupSqlScript { get; set; }
    public string? CompetitionTitle { get; set; }
    public DateTime? CompetitionStartUtc { get; set; }
    public DateTime? CompetitionEndUtc { get; set; }

    [Required(ErrorMessage = "Моля, въведете решение.")]
    public string SourceCode { get; set; } = string.Empty;

    public IEnumerable<SampleTestViewModel> SampleTests { get; set; } = new List<SampleTestViewModel>();
    public IEnumerable<CodeSubmissionHistoryViewModel> MySubmissions { get; set; } = new List<CodeSubmissionHistoryViewModel>();
}

public class SampleTestViewModel
{
    public string Input { get; set; } = string.Empty;
    public string ExpectedOutput { get; set; } = string.Empty;
}

public class CodeSubmissionHistoryViewModel
{
    public int Id { get; set; }
    public SubmissionStatus Status { get; set; }
    public int PassedTests { get; set; }
    public int TotalTests { get; set; }
    public int EarnedPoints { get; set; }
    public long ExecutionTimeMs { get; set; }
    public string? FeedbackMessage { get; set; }
    public DateTime SubmittedOn { get; set; }
}
