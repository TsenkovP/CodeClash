using System.ComponentModel.DataAnnotations;
using static CodeClash.Common.EntityValidationConstants.ProjectSubmission;
using static CodeClash.Common.EntityValidationConstants.JudgeReview;

namespace CodeClash.Web.ViewModels.Submissions;

public class SubmissionFormModel
{
    [Required(ErrorMessage = "Заглавието на проекта е задължително.")]
    [StringLength(TitleMaxLength, MinimumLength = TitleMinLength)]
    [Display(Name = "Заглавие на проекта")]
    public string ProjectTitle { get; set; } = null!;

    [Required(ErrorMessage = "GitHub адресът е задължителен.")]
    [Url(ErrorMessage = "Моля, въведете валиден URL адрес.")]
    [Display(Name = "GitHub Repository URL")]
    public string GitHubUrl { get; set; } = null!;

    [Url(ErrorMessage = "Моля, въведете валиден URL адрес.")]
    [Display(Name = "Live Demo URL (по избор)")]
    public string? LiveDemoUrl { get; set; }

    [StringLength(1000)]
    [Display(Name = "Кратко описание на решението")]
    public string? Summary { get; set; }

    [Required]
    public int TeamId { get; set; }
}

public class ReviewFormModel
{
    [Required]
    public int ProjectSubmissionId { get; set; }

    [Required(ErrorMessage = "Точките са задължителни.")]
    [Range(MinPoints, MaxPoints, ErrorMessage = "Оценката трябва да е между {1} и {2} точки.")]
    [Display(Name = "Оценка (точки)")]
    public double Points { get; set; }

    [Required(ErrorMessage = "Коментарът от журито е задължителен.")]
    [StringLength(CommentMaxLength, MinimumLength = CommentMinLength)]
    [Display(Name = "Рецензия / Обратна връзка")]
    public string Comment { get; set; } = null!;
}

public class SubmissionDetailsViewModel
{
    public int Id { get; set; }
    public string ProjectTitle { get; set; } = null!;
    public string GitHubUrl { get; set; } = null!;
    public string? LiveDemoUrl { get; set; }
    public string? Summary { get; set; }
    public DateTime SubmittedOn { get; set; }
    public double? Score { get; set; }
    public string TeamName { get; set; } = null!;
    public string CompetitionTitle { get; set; } = null!;
    public IEnumerable<JudgeReviewViewModel> Reviews { get; set; } = new List<JudgeReviewViewModel>();
}

public class JudgeReviewViewModel
{
    public string JudgeName { get; set; } = null!;
    public double Points { get; set; }
    public string Comment { get; set; } = null!;
    public DateTime ReviewedOn { get; set; }
}