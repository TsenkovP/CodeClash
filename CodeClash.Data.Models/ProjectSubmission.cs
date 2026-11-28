using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using static CodeClash.Common.EntityValidationConstants.ProjectSubmission;

namespace CodeClash.Data.Models;

public class ProjectSubmission
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(TitleMaxLength)]
    public string ProjectTitle { get; set; } = null!;

    [Required]
    [Url]
    [MaxLength(UrlMaxLength)]
    public string GitHubUrl { get; set; } = null!;

    [Url]
    [MaxLength(UrlMaxLength)]
    public string? LiveDemoUrl { get; set; }

    [MaxLength(1000)]
    public string? Summary { get; set; }

    public DateTime SubmittedOn { get; set; } = DateTime.UtcNow;

    [Range(MinScore, MaxScore)]
    public double? Score { get; set; }

    [Required]
    [ForeignKey(nameof(Team))]
    public int TeamId { get; set; }
    public Team Team { get; set; } = null!;

    public ICollection<JudgeReview> Reviews { get; set; } = new HashSet<JudgeReview>();
}