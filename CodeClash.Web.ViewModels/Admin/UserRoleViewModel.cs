namespace CodeClash.Web.ViewModels.Admin;

public class UserRoleViewModel
{
    public string UserId { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string FullName { get; set; } = null!;
    public string? Organization { get; set; }
    public bool IsAdmin { get; set; }
    public bool IsJudge { get; set; }
}
