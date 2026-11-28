using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using static CodeClash.Common.EntityValidationConstants.TeamMember;

namespace CodeClash.Data.Models;

public class TeamMember
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(FullNameMaxLength)]
    public string FullName { get; set; } = null!;

    [MaxLength(SchoolOrUniversityMaxLength)]
    public string? SchoolOrUniversity { get; set; }

    [Range(1, 12)]
    public int? Grade { get; set; }

    [Required]
    [ForeignKey(nameof(Team))]
    public int TeamId { get; set; }
    public Team Team { get; set; } = null!;
}