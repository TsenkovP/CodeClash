using System.ComponentModel.DataAnnotations;
using static CodeClash.Common.EntityValidationConstants.Competition;

namespace CodeClash.Data.Models;

public class Competition
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(TitleMaxLength)]
    public string Title { get; set; } = null!;

    [MaxLength(DescriptionMaxLength)]
    public string? Description { get; set; }

    [Required]
    public DateTime EventDate { get; set; }

    public DateTime? EndDate { get; set; }

    [Range(MinTeamMembersCount, MaxTeamMembersCount)]
    public int MaxTeamMembers { get; set; } = 4;

    public bool IsOpenForRegistration { get; set; } = true;

    public ICollection<Team> Teams { get; set; } = new HashSet<Team>();
}