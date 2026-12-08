using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace CodeClash.Data.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(50)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(120)]
    public string? Organization { get; set; }

    public ICollection<Team> ManagedTeams { get; set; } = new HashSet<Team>();
    public ICollection<JudgeReview> Reviews { get; set; } = new HashSet<JudgeReview>();
}
