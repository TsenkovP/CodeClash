namespace CodeClash.Web.ViewModels.Admin;

public class UserRoleViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Organization { get; set; }
    public bool EmailConfirmed { get; set; }
    public string? TeamName { get; set; }
    public int SubmissionsCount { get; set; }
    public bool IsAdmin { get; set; }
    public bool IsJudge { get; set; }
}
