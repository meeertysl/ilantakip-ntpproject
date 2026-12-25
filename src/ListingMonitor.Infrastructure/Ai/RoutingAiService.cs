namespace ListingMonitor.Infrastructure.Ai;

/// <summary>Ayarlardaki sağlayıcıya (Gemini/Claude) göre isteği ilgili servise yönlendirir.</summary>
public class RoutingAiService : IAiService
{
    private readonly AiSettings _settings;
    private readonly ClaudeAiService _claude;
    private readonly GeminiAiService _gemini;

    public RoutingAiService(AiSettings settings, ClaudeAiService claude, GeminiAiService gemini)
    {
        _settings = settings;
        _claude = claude;
        _gemini = gemini;
    }

    public Task<string> AskAsync(string systemPrompt, string userMessage, CancellationToken cancellationToken = default) =>
        _settings.Provider == AiSettings.ProviderClaude
            ? _claude.AskAsync(systemPrompt, userMessage, cancellationToken)
            : _gemini.AskAsync(systemPrompt, userMessage, cancellationToken);
}
