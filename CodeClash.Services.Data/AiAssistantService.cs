using System.Net.Http.Json;
using System.Text.Json;
using CodeClash.Services.Data.Contracts;
using Microsoft.Extensions.Configuration;

namespace CodeClash.Services.Data;

public class AiAssistantService : IAiAssistantService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public AiAssistantService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task<string> AskAsync(string prompt, string mode, string? context = null, CancellationToken cancellationToken = default)
    {
        var apiKey = _configuration["Gemini:ApiKey"]
                     ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY");

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return "Липсва конфигуриран Gemini API ключ. Добавете GEMINI_API_KEY в настройките на сървъра (Azure App Settings) или Gemini:ApiKey в appsettings.json.";
        }

        var model = _configuration["Gemini:Model"] ?? "gemini-3.8-flash";
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

        var systemInstruction = mode == "student"
            ? "Ти си търпелив и ясен учебен AI асистент за ученици в платформата SmartTest. Обяснявай кратко, на български език, защо даден отговор е грешен и как се стига до верния. Не решавай вместо ученика по време на тест."
            : "Ти си експертен AI асистент за учители в платформата SmartTest. Помагай на български език за генериране на тестови въпроси (затворени и отворени), преформулиране на условия, предлагане на верни отговори и анализ на резултати. Отговаряй кратко, стегнато и директно.";

        var fullPrompt = string.IsNullOrWhiteSpace(context)
            ? prompt
            : $"Контекст:\n{context}\n\nВъпрос / Задача:\n{prompt}";

        var payload = new
        {
            system_instruction = new
            {
                parts = new[] { new { text = systemInstruction } }
            },
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new[] { new { text = fullPrompt } }
                }
            },
            generationConfig = new
            {
                temperature = 0.6,
                maxOutputTokens = 512
            }
        };

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(30));
            using var response = await _httpClient.PostAsJsonAsync(url, payload, cts.Token);
            if (!response.IsSuccessStatusCode)
            {
                var err = await response.Content.ReadAsStringAsync(cancellationToken);
                return $"Грешка от Gemini API ({(int)response.StatusCode}): {err}";
            }

            using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            if (doc.RootElement.TryGetProperty("candidates", out var candidates) &&
                candidates.GetArrayLength() > 0 &&
                candidates[0].TryGetProperty("content", out var content) &&
                content.TryGetProperty("parts", out var parts) &&
                parts.GetArrayLength() > 0 &&
                parts[0].TryGetProperty("text", out var text))
            {
                return text.GetString() ?? "Празен отговор от AI.";
            }

            return "Не успях да прочета отговора от Gemini API.";
        }
        catch (Exception ex)
        {
            return $"Възникна грешка при връзката с AI асистента: {ex.Message}";
        }
    }
}
