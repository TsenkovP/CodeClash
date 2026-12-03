using System.ComponentModel.DataAnnotations;
using static CodeClash.Common.EntityValidationConstants.Competition;

namespace CodeClash.Web.ViewModels.Competitions;

public class CompetitionFormModel
{
    [Required(ErrorMessage = "Заглавието е задължително.")]
    [StringLength(TitleMaxLength, MinimumLength = TitleMinLength, ErrorMessage = "Заглавието трябва да е между {2} и {1} символа.")]
    [Display(Name = "Заглавие на състезанието")]
    public string Title { get; set; } = null!;

    [StringLength(DescriptionMaxLength, ErrorMessage = "Описанието не може да надвишава {1} символа.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Датата на провеждане е задължителна.")]
    [Display(Name = "Начало на състезанието")]
    public DateTime EventDate { get; set; } = DateTime.Now.AddDays(1);

    [Display(Name = "Край на състезанието (по избор, за таймер в Арената)")]
    public DateTime? EndDate { get; set; }

    [Range(MinTeamMembersCount, MaxTeamMembersCount, ErrorMessage = "Броят участници трябва да е между {1} и {2}.")]
    [Display(Name = "Макс. участници в отбор")]
    public int MaxTeamMembers { get; set; } = 4;

    [Display(Name = "Отворено за регистрация")]
    public bool IsOpenForRegistration { get; set; } = true;
}