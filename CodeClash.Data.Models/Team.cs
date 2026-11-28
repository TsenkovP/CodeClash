using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using static CodeClash.Common.EntityValidationConstants.Team;

namespace CodeClash.Data.Models;

public class Team
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(NameMaxLength)]
    public string Name { get; set; } = null!;

    [Required]
    [MaxLength(MentorNameMaxLength)]
    public string MentorName { get; set; } = null!;

    [Required]
    [EmailAddress]
    [MaxLength(EmailMaxLength)]
    public string ContactEmail { get; set; } = null!;

    public DateTime RegisteredOn { get; set; } = DateTime.UtcNow;

    [Required]
    [ForeignKey(nameof(Competition))]
    public int CompetitionId { get; set; }
    public Competition Competition { get; set; } = null!;

    [ForeignKey(nameof(MentorUser))]
    public string? MentorUserId { get; set; }
    public ApplicationUser? MentorUser { get; set; }

    public ProjectSubmission? ProjectSubmission { get; set; }

    public ICollection<TeamMember> Members { get; set; } = new HashSet<TeamMember>();
}