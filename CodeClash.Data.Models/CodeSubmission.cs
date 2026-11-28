using System.ComponentModel.DataAnnotations;
using CodeClash.Common.Enums;

namespace CodeClash.Data.Models;

public class CodeSubmission
{
    [Key]
    public int Id { get; set; }

    [Required]
    public string SourceCode { get; set; } = null!;

    public SubmissionStatus Status { get; set; }

    public int PassedTests { get; set; }
    public int TotalTests { get; set; }
    public int EarnedPoints { get; set; }
    public long ExecutionTimeMs { get; set; }

    public string? FeedbackMessage { get; set; }

    public DateTime SubmittedOn { get; set; } = DateTime.UtcNow;

    public int CodingProblemId { get; set; }
    public CodingProblem CodingProblem { get; set; } = null!;

    [Required]
    public string UserId { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}
