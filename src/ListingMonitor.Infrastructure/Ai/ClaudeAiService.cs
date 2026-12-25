using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;

namespace ListingMonitor.Infrastructure.Ai;

/// <summary>Anthropic Claude Messages API üzerinden <see cref="IAiService"/> uygulaması.</summary>
public class ClaudeAiService : IAiService
{
    private readonly AiSettings _settings;

    public ClaudeAiService(AiSettings settings)
    {
        _settings = settings;
    }

    public async Task<string> AskAsync(string systemPrompt, string userMessage, CancellationToken cancellationToken = default)
    {
        // Önce ayarlardaki anahtar, yoksa ANTHROPIC_API_KEY ortam değişkeni kullanılır.
        var apiKey = !string.IsNullOrWhiteSpace(_settings.ApiKey)
            ? _settings.ApiKey
            : Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");

        if (string.IsNullOrWhiteSpace(apiKey))
            throw new AiServiceException(
                "Claude API anahtarı bulunamadı. \"E-posta, Takip ve AI Ayarları\" penceresinden anahtarı girin.");

        var model = string.IsNullOrWhiteSpace(_settings.Model) ? AiSettings.DefaultModel : _settings.Model.Trim();

        try
        {
            var client = new AnthropicClient { ApiKey = apiKey };
            var response = await client.Messages.Create(new MessageCreateParams
            {
                Model = model,
                MaxTokens = 4096,
                System = systemPrompt,
                // Bu görevler (eşleştirme, kısa özet) için düşük düşünme eforu yeterli ve ucuzdur.
                OutputConfig = new OutputConfig { Effort = Effort.Low },
                Messages = [new() { Role = Role.User, Content = userMessage }]
            }, cancellationToken: cancellationToken);

            if (response.StopReason == "refusal")
                throw new AiServiceException("Claude bu isteği güvenlik nedeniyle yanıtlamadı. İsteği değiştirip tekrar deneyin.");

            var text = string.Concat(response.Content
                .Select(b => b.Value)
                .OfType<TextBlock>()
                .Select(t => t.Text));

            if (string.IsNullOrWhiteSpace(text))
                throw new AiServiceException("Claude boş yanıt döndürdü (yanıt kesilmiş olabilir). Tekrar deneyin.");

            return text;
        }
        catch (AiServiceException)
        {
            throw;
        }
        catch (AnthropicRateLimitException ex)
        {
            throw new AiServiceException("Claude istek sınırına ulaşıldı. Biraz bekleyip tekrar deneyin.", ex);
        }
        catch (AnthropicUnauthorizedException ex)
        {
            throw new AiServiceException("Claude API anahtarı geçersiz. Ayarlardan anahtarı kontrol edin.", ex);
        }
        catch (AnthropicNotFoundException ex)
        {
            throw new AiServiceException($"Model bulunamadı: {model}. Ayarlardan geçerli bir model adı girin.", ex);
        }
        catch (AnthropicApiException ex)
        {
            throw new AiServiceException($"Claude API hatası: {ex.Message}", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new AiServiceException("Claude'a bağlanılamadı. İnternet bağlantınızı kontrol edin.", ex);
        }
    }
}
