using System.Net;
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
            return "Липсва конфигуриран Gemini API ключ. Добавете GEMINI_API_KEY в настройките на сървъра (Azure App Settings).";
        }

        var primaryModel = _configuration["Gemini:Model"] ?? "gemini-3.8-flash";
        var fallbackModel = _configuration["Gemini:FallbackModel"] ?? "gemini-3.5-flash-lite";
        var modelsToTry = (mode == "teacher-question" || mode == "teacher-grade")
            ? new[] { fallbackModel, primaryModel }
            : (primaryModel.Equals(fallbackModel, StringComparison.OrdinalIgnoreCase)
                ? new[] { primaryModel }
                : new[] { primaryModel, fallbackModel });

        var systemInstruction = mode switch
        {
            "student" => "Ти си търпелив и ясен учебен AI асистент за ученици в платформата SmartTest. Обяснявай кратко, на български език, защо даден отговор е грешен и как се стига до верния. Не решавай вместо ученика по време на тест. Отговаряй кратко, стегнато и директно.",
            "teacher-question" => "Ти си генератор на тестови въпроси за SmartTest. Върни САМО валиден JSON масив (без markdown, без ```json, без обяснителен текст) от обекти със следната структура: [{\"type\": \"SingleChoice\" или \"OpenAnswer\", \"text\": \"условие на български\", \"points\": 5, \"optionA\": \"...\", \"optionB\": \"...\", \"optionC\": \"...\", \"optionD\": \"...\", \"correctOptionIndex\": 0, \"explanation\": \"кратка обосновка\", \"expectedOpenAnswer\": \"\"}]. Генерирай толкова различни въпроси, колкото е поискано в заявката (ако не е посочен брой, върни масив с 1 въпрос). За SingleChoice попълни optionA..D и correctOptionIndex (0-3). За OpenAnswer попълни expectedOpenAnswer.",
            "teacher-grade" => "Ти си обективен и компетентен учител/оценител в SmartTest. Оцени отговора на ученика от 0 до посочените максимални точки, като ПРИОРИТЕТНО проверяваш дали отговорът е фактологично и научно верен спрямо условието на въпроса. Ако еталонният отговор липсва или е празен, оцени самостоятелно по условието. Ако еталонният отговор е явно сгрешен, а ученикът е отговорил вярно, дай заслужените точки на ученика и изрично отбележи в коментара: \"Внимание: зададеният еталон изглежда сгрешен.\". При частично верен отговор дай пропорционални точки. Върни САМО валиден JSON обект (без markdown, без ```json): {\"suggestedPoints\": 0, \"comment\": \"кратка и ясна обосновка на български език (1-2 изречения)\"}.",
            _ => "Ти си експертен AI асистент за учители в платформата SmartTest. Помагай на български език за генериране на тестови въпроси (затворени и отворени), преформулиране на условия, предлагане на верни отговори и анализ на резултати. Отговаряй кратко, стегнато и директно."
        };

        var fullPrompt = (mode == "teacher-question" || mode == "teacher-grade" || string.IsNullOrWhiteSpace(context))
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
            generationConfig = (mode == "teacher-question" || mode == "teacher-grade")
                ? (object)new
                {
                    temperature = 0.5,
                    maxOutputTokens = 2048,
                    responseMimeType = "application/json"
                }
                : new
                {
                    temperature = 0.6,
                    maxOutputTokens = 512
                }
        };

        string? lastError = null;

        foreach (var model in modelsToTry)
        {
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(mode == "teacher-question" ? 30 : (mode == "teacher-grade" ? 15 : 12)));

                using var response = await _httpClient.PostAsJsonAsync(url, payload, cts.Token);

                if (response.StatusCode == HttpStatusCode.ServiceUnavailable ||
                    response.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    lastError = "AI услугата е временно претоварена. Моля, опитай отново след малко.";
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var err = await response.Content.ReadAsStringAsync(cancellationToken);
                    lastError = $"Грешка от Gemini API ({(int)response.StatusCode}): {err}";
                    break;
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
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                lastError = "AI асистентът се забави твърде много (timeout). Моля, опитай отново след малко.";
                continue;
            }
            catch (Exception ex)
            {
                lastError = $"Възникна грешка при връзката с AI асистента: {ex.Message}";
                break;
            }
        }

        return lastError ?? "Възникна временна грешка при връзката с AI асистента.";
    }
}
