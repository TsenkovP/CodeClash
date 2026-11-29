using System.Net;
using System.Text;
using CodeClash.Services.Data;
using Microsoft.Extensions.Configuration;

namespace CodeClash.Services.Tests;

[TestFixture]
public class GitHubServiceTests
{
    private static IConfiguration EmptyConfig =>
        new ConfigurationBuilder().Build();

    [Test]
    public async Task GetRepositoryInfoAsync_WithValidPublicRepo_ReturnsParsedMetadata()
    {
        string jsonPayload = """
        {
          "full_name": "TsenkovP/CodeClash",
          "description": "ASP.NET Core 9.0 Competition Platform",
          "language": "C#",
          "stargazers_count": 12,
          "forks_count": 3,
          "pushed_at": "2026-11-29T16:30:00Z",
          "html_url": "https://github.com/TsenkovP/CodeClash"
        }
        """;

        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, jsonPayload);
        var httpClient = new HttpClient(handler);
        var service = new GitHubService(httpClient, EmptyConfig);

        var result = await service.GetRepositoryInfoAsync("https://github.com/TsenkovP/CodeClash.git");

        Assert.That(result.IsAccessible, Is.True);
        Assert.That(result.FullName, Is.EqualTo("TsenkovP/CodeClash"));
        Assert.That(result.PrimaryLanguage, Is.EqualTo("C#"));
        Assert.That(result.StarsCount, Is.EqualTo(12));
        Assert.That(result.ForksCount, Is.EqualTo(3));
        Assert.That(result.Description, Is.EqualTo("ASP.NET Core 9.0 Competition Platform"));
        Assert.That(result.LastPushedAt, Is.Not.Null);
    }

    [Test]
    public async Task GetRepositoryInfoAsync_WithNotFoundRepo_ReturnsNotAccessibleWithMessage()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.NotFound, """{"message":"Not Found"}""");
        var httpClient = new HttpClient(handler);
        var service = new GitHubService(httpClient, EmptyConfig);

        var result = await service.GetRepositoryInfoAsync("https://github.com/TsenkovP/MissingRepo");

        Assert.That(result.IsAccessible, Is.False);
        Assert.That(result.ErrorMessage, Does.Contain("не е намерено"));
    }

    [TestCase("")]
    [TestCase("not-a-valid-url")]
    [TestCase("https://gitlab.com/user/repo")]
    [TestCase("https://github.com/only-owner")]
    public async Task GetRepositoryInfoAsync_WithInvalidUrl_ReturnsValidationError(string invalidUrl)
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, "{}");
        var httpClient = new HttpClient(handler);
        var service = new GitHubService(httpClient, EmptyConfig);

        var result = await service.GetRepositoryInfoAsync(invalidUrl);

        Assert.That(result.IsAccessible, Is.False);
        Assert.That(result.ErrorMessage, Is.EqualTo("Невалиден GitHub URL адрес."));
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode statusCode;
        private readonly string responseBody;

        public StubHttpMessageHandler(HttpStatusCode statusCode, string responseBody)
        {
            this.statusCode = statusCode;
            this.responseBody = responseBody;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(this.statusCode)
            {
                Content = new StringContent(this.responseBody, Encoding.UTF8, "application/json")
            };
            return Task.FromResult(response);
        }
    }
}
