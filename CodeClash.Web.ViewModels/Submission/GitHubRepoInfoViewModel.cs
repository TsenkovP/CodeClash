namespace CodeClash.Web.ViewModels.Submission;

public class GitHubRepoInfoViewModel
{
    public bool IsAccessible { get; set; }
    public string? ErrorMessage { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? PrimaryLanguage { get; set; }
    public int StarsCount { get; set; }
    public int ForksCount { get; set; }
    public DateTime? LastPushedAt { get; set; }
    public string HtmlUrl { get; set; } = string.Empty;
}
