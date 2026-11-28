using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using static CodeClash.Common.EntityValidationConstants.JudgeReview;

namespace CodeClash.Data.Models;

public class JudgeReview
{
    [Key]
    public int Id { get; set; }

    [Required]
    [Range(MinPoints, MaxPoints)]
    public double Points { get; set; }

    [Required]
    [MaxLength(CommentMaxLength)]
    public string Comment { get; set; } = null!;

    public DateTime ReviewedOn { get; set; } = DateTime.UtcNow;

    [Required]
    [ForeignKey(nameof(ProjectSubmission))]
    public int ProjectSubmissionId { get; set; }
    public ProjectSubmission ProjectSubmission { get; set; } = null!;

    [Required]
    [ForeignKey(nameof(Judge))]
    public string JudgeId { get; set; } = null!;
    public ApplicationUser Judge { get; set; } = null!;
}