using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ListingMonitor.Infrastructure.Ai;

/// <summary>
/// Google Gemini (generateContent REST API) üzerinden <see cref="IAiService"/> uygulaması.
/// Ücretsiz katmanda çalışan modellerle kullanılabilir (varsayılan: gemini-2.5-flash).
/// </summary>
public class GeminiAiService : IAiService
{
    private const string BaseUrl = "https://generativelanguage.googleapis.com/v1beta/models/";

    private readonly AiSettings _settings;
    private readonly HttpClient _http;

    public GeminiAiService(AiSettings settings, HttpClient? http = null)
    {
        _settings = settings;
        _http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
    }

    public async Task<string> AskAsync(string systemPrompt, string userMessage, CancellationToken cancellationToken = default)
    {
        var apiKey = !string.IsNullOrWhiteSpace(_settings.GeminiApiKey)
            ? _settings.GeminiApiKey
            : Environment.GetEnvironmentVariable("GEMINI_API_KEY");

        if (string.IsNullOrWhiteSpace(apiKey))
            throw new AiServiceException(
                "Gemini API anahtarı bulunamadı. \"E-posta, Takip ve AI Ayarları\" penceresinden anahtarı girin.");

        var model = string.IsNullOrWhiteSpace(_settings.GeminiModel) ? AiSettings.DefaultGeminiModel : _settings.GeminiModel.Trim();

        var body = new JsonObject
        {
            ["systemInstruction"] = new JsonObject
            {
                ["parts"] = new JsonArray(new JsonObject { ["text"] = systemPrompt })
            },
            ["contents"] = new JsonArray(new JsonObject
            {
                ["role"] = "user",
                ["parts"] = new JsonArray(new JsonObject { ["text"] = userMessage })
            }),
            ["generationConfig"] = new JsonObject
            {
                ["maxOutputTokens"] = 8192,
                ["temperature"] = 0.2
            }
        };

        // Anahtar adreste değil başlıkta gönderilir; böylece günlüklere/URL'lere sızmaz.
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}{Uri.EscapeDataString(model)}:generateContent")
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json")
        };
        request.Headers.Add("x-goog-api-key", apiKey);

        try
        {
            using var response = await _http.SendAsync(request, cancellationToken);
            var payload = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                throw MapError(response.StatusCode, payload, model);

            return ExtractText(payload);
        }
        catch (AiServiceException)
        {
            throw;
        }
        catch (HttpRequestException ex)
        {
            throw new AiServiceException("Gemini'ye bağlanılamadı. İnternet bağlantınızı kontrol edin.", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AiServiceException("Gemini yanıt vermedi (zaman aşımı). Tekrar deneyin.", ex);
        }
    }

    private static string ExtractText(string payload)
    {
        JsonNode? root;
        try { root = JsonNode.Parse(payload); }
        catch (JsonException ex) { throw new AiServiceException("Gemini'nin yanıtı okunamadı.", ex); }

        var blockReason = root?["promptFeedback"]?["blockReason"]?.GetValue<string>();
        if (blockReason != null)
            throw new AiServiceException($"Gemini isteği güvenlik nedeniyle engelledi ({blockReason}). İsteği değiştirip tekrar deneyin.");

        var candidate = root?["candidates"]?[0];
        var text = string.Concat(
            candidate?["content"]?["parts"]?.AsArray()
                .Select(p => p?["text"]?.GetValue<string>() ?? "") ?? Enumerable.Empty<string>());

        if (string.IsNullOrWhiteSpace(text))
        {
            var finish = candidate?["finishReason"]?.GetValue<string>();
            throw new AiServiceException(finish is "MAX_TOKENS"
                ? "Gemini yanıtı çok uzun olduğu için kesildi. Daha kısa bir istekle tekrar deneyin."
                : $"Gemini boş yanıt döndürdü{(finish != null ? $" ({finish})" : "")}. Tekrar deneyin.");
        }
        return text;
    }

    private static AiServiceException MapError(HttpStatusCode status, string payload, string model)
    {
        string? detail = null;
        try { detail = JsonNode.Parse(payload)?["error"]?["message"]?.GetValue<string>(); }
        catch (JsonException) { /* gövde JSON değilse ayrıntısız devam */ }

        return status switch
        {
            HttpStatusCode.TooManyRequests => new AiServiceException(
                "Gemini ücretsiz kullanım sınırına ulaşıldı. Bir dakika bekleyip tekrar deneyin (günlük sınır dolduysa yarın yenilenir)."),
            HttpStatusCode.BadRequest when detail?.Contains("API key", StringComparison.OrdinalIgnoreCase) == true =>
                new AiServiceException("Gemini API anahtarı geçersiz. Ayarlardan anahtarı kontrol edin."),
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => new AiServiceException(
                $"Gemini anahtarı reddedildi ya da bu bölgede/model için izin yok. {detail}".Trim()),
            HttpStatusCode.NotFound => new AiServiceException(
                $"Model bulunamadı: {model}. Ayarlardan geçerli bir Gemini model adı girin (ör. gemini-2.5-flash)."),
            _ => new AiServiceException($"Gemini hatası ({(int)status}): {detail ?? "bilinmeyen hata"}")
        };
    }
}
