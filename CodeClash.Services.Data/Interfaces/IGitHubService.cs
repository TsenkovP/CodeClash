using CodeClash.Web.ViewModels.Submission;

namespace CodeClash.Services.Data.Interfaces;

public interface IGitHubService
{
    Task<GitHubRepoInfoViewModel> GetRepositoryInfoAsync(string gitHubUrl);
}
