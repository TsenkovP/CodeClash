using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using CodeClash.Services.Data.Interfaces;
using CodeClash.Web.ViewModels.Submission;
using Microsoft.Extensions.Configuration;

namespace CodeClash.Services.Data;

public class GitHubService : IGitHubService
{
    private readonly HttpClient httpClient;

    public GitHubService(HttpClient httpClient, IConfiguration configuration)
    {
        this.httpClient = httpClient;
        this.httpClient.BaseAddress = new Uri("https://api.github.com/");
        this.httpClient.DefaultRequestHeaders.UserAgent.Add(
            new ProductInfoHeaderValue("CodeClash-Platform", "1.0"));
        this.httpClient.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

        string? token = configuration["GitHub:Token"];
        if (!string.IsNullOrWhiteSpace(token))
        {
            this.httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }
    }

    public async Task<GitHubRepoInfoViewModel> GetRepositoryInfoAsync(string gitHubUrl)
    {
        if (!TryParseOwnerAndRepo(gitHubUrl, out string owner, out string repo))
        {
            return new GitHubRepoInfoViewModel
            {
                IsAccessible = false,
                ErrorMessage = "Невалиден GitHub URL адрес."
            };
        }

        try
        {
            var response = await this.httpClient.GetAsync($"repos/{owner}/{repo}");
            if (!response.IsSuccessStatusCode)
            {
                return new GitHubRepoInfoViewModel
                {
                    IsAccessible = false,
                    ErrorMessage = response.StatusCode == System.Net.HttpStatusCode.NotFound
                        ? "Хранилището не е намерено или е частно (Private)."
                        : $"GitHub API върна статус {(int)response.StatusCode}."
                };
            }

            string json = await response.Content.ReadAsStringAsync();
            var dto = JsonSerializer.Deserialize<GitHubApiRepoDto>(json);

            if (dto == null)
            {
                return new GitHubRepoInfoViewModel
                {
                    IsAccessible = false,
                    ErrorMessage = "Празен отговор от GitHub API."
                };
            }

            return new GitHubRepoInfoViewModel
            {
                IsAccessible = true,
                FullName = dto.FullName ?? $"{owner}/{repo}",
                Description = dto.Description,
                PrimaryLanguage = dto.Language ?? "Неопределен",
                StarsCount = dto.StargazersCount,
                ForksCount = dto.ForksCount,
                LastPushedAt = dto.PushedAt,
                HtmlUrl = dto.HtmlUrl ?? gitHubUrl
            };
        }
        catch (Exception ex)
        {
            return new GitHubRepoInfoViewModel
            {
                IsAccessible = false,
                ErrorMessage = $"Грешка при връзка с GitHub: {ex.Message}"
            };
        }
    }

    private static bool TryParseOwnerAndRepo(string url, out string owner, out string repo)
    {
        owner = string.Empty;
        repo = string.Empty;

        if (!Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (!uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) &&
            !uri.Host.Equals("www.github.com", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var segments = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 2)
        {
            return false;
        }

        owner = segments[0];
        repo = segments[1].EndsWith(".git", StringComparison.OrdinalIgnoreCase)
            ? segments[1][..^4]
            : segments[1];

        return !string.IsNullOrWhiteSpace(owner) && !string.IsNullOrWhiteSpace(repo);
    }

    private sealed class GitHubApiRepoDto
    {
        [JsonPropertyName("full_name")]
        public string? FullName { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("language")]
        public string? Language { get; set; }

        [JsonPropertyName("stargazers_count")]
        public int StargazersCount { get; set; }

        [JsonPropertyName("forks_count")]
        public int ForksCount { get; set; }

        [JsonPropertyName("pushed_at")]
        public DateTime? PushedAt { get; set; }

        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }
    }
}
