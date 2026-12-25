namespace ListingMonitor.Infrastructure.Ai;

/// <summary>Yapay zeka sağlayıcısından metin yanıtı alan soyutlama (şu an Claude).</summary>
public interface IAiService
{
    /// <summary>Sistem talimatı ve kullanıcı mesajıyla tek bir istek gönderir, metin yanıtı döndürür.</summary>
    Task<string> AskAsync(string systemPrompt, string userMessage, CancellationToken cancellationToken = default);
}

/// <summary>Yapay zeka çağrısı başarısız olduğunda kullanıcıya gösterilebilir mesajla fırlatılır.</summary>
public class AiServiceException : Exception
{
    public AiServiceException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>Çalışma zamanında paylaşılan yapay zeka ayarları (SmtpSettings ile aynı yaklaşım).</summary>
public class AiSettings
{
    public const string ProviderGemini = "Gemini";
    public const string ProviderClaude = "Claude";

    public const string DefaultModel = "claude-opus-5-5";
    public const string DefaultGeminiModel = "gemini-2.5-flash";

    /// <summary>Kullanılacak sağlayıcı: <see cref="ProviderGemini"/> (ücretsiz katman var) ya da <see cref="ProviderClaude"/>.</summary>
    public string Provider { get; set; } = ProviderGemini;

    // Claude
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = DefaultModel;

    // Gemini
    public string GeminiApiKey { get; set; } = string.Empty;
    public string GeminiModel { get; set; } = DefaultGeminiModel;
}
