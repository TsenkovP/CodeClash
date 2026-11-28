using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace CodeClash.Data.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(50)]
    public string FirstName { get; set; } = null!;

    [Required]
    [MaxLength(50)]
    public string LastName { get; set; } = null!;

    [MaxLength(120)]
    public string? Organization { get; set; }

    public ICollection<Team> ManagedTeams { get; set; } = new HashSet<Team>();
    public ICollection<JudgeReview> Reviews { get; set; } = new HashSet<JudgeReview>();
}