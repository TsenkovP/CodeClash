using System.ComponentModel.DataAnnotations;
using static CodeClash.Common.EntityValidationConstants.Team;

namespace CodeClash.Web.ViewModels.Teams;

public class TeamAllViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string MentorName { get; set; } = null!;
    public string CompetitionTitle { get; set; } = null!;
    public int MembersCount { get; set; }
    public bool HasSubmission { get; set; }
    public double? Score { get; set; }
}

public class TeamFormModel
{
    [Required(ErrorMessage = "Името на отбора е задължително.")]
    [StringLength(NameMaxLength, MinimumLength = NameMinLength)]
    [Display(Name = "Име на отбора")]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "Името на ментора е задължително.")]
    [StringLength(MentorNameMaxLength, MinimumLength = MentorNameMinLength)]
    [Display(Name = "Ментор / Ръководител")]
    public string MentorName { get; set; } = null!;

    [Required(ErrorMessage = "Имейлът за контакт е задължителен.")]
    [EmailAddress(ErrorMessage = "Невалиден имейл адрес.")]
    [Display(Name = "Имейл за контакт")]
    public string ContactEmail { get; set; } = null!;

    [Required]
    [Display(Name = "Състезание")]
    public int CompetitionId { get; set; }
}