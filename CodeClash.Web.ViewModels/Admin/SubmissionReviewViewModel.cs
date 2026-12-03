using System.ComponentModel.DataAnnotations;
using CodeClash.Common.Enums;

namespace CodeClash.Web.ViewModels.Admin;

public class SubmissionListItemViewModel
{
    public int Id { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string StudentEmail { get; set; } = string.Empty;
    public string? TeamName { get; set; }
    public int ProblemId { get; set; }
    public string ProblemTitle { get; set; } = string.Empty;
    public ProblemLanguage Language { get; set; }
    public string? CompetitionTitle { get; set; }
    public SubmissionStatus Status { get; set; }
    public int PassedTests { get; set; }
    public int TotalTests { get; set; }
    public int EarnedPoints { get; set; }
    public int MaxPoints { get; set; }
    public long ExecutionTimeMs { get; set; }
    public DateTime SubmittedOn { get; set; }
}

public class SubmissionDetailReviewViewModel : SubmissionListItemViewModel
{
    public string SourceCode { get; set; } = string.Empty;

    [Display(Name = "Обратна връзка от журито / системата")]
    public string? FeedbackMessage { get; set; }
}
