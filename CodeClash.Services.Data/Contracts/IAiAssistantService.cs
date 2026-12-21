namespace CodeClash.Services.Data.Contracts;

public interface IAiAssistantService
{
    Task<string> AskAsync(string prompt, string mode, string? context = null, CancellationToken cancellationToken = default);
}
