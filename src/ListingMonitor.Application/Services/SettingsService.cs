using System.Security.Cryptography;
using System.Text;
using ListingMonitor.Domain.Entities;
using ListingMonitor.Infrastructure.Ai;
using ListingMonitor.Infrastructure.Data;
using ListingMonitor.Infrastructure.Email;
using Microsoft.EntityFrameworkCore;

namespace ListingMonitor.Application.Services;

/// <summary>
/// Uygulama ayarlarını (SMTP, kontrol aralığı) veritabanında saklar.
/// SMTP parolası Windows DPAPI ile şifrelenerek yazılır, düz metin olarak tutulmaz.
/// </summary>
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public class SettingsService
{
    public const int DefaultCheckIntervalMinutes = 10;

    private const string PasswordKey = "SmtpPassword";
    private const string ProtectedPrefix = "dpapi:";

    private readonly AppDbContext _context;

    public SettingsService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<SmtpSettings> LoadSmtpAsync()
    {
        var all = await _context.AppSettings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value);
        string Get(string key, string fallback) => all.TryGetValue(key, out var v) ? v : fallback;

        return new SmtpSettings
        {
            SmtpHost = Get("SmtpHost", ""),
            SmtpPort = int.TryParse(Get("SmtpPort", "587"), out var port) ? port : 587,
            UseSsl = bool.TryParse(Get("UseSsl", "false"), out var ssl) && ssl,
            UseStartTls = !bool.TryParse(Get("UseStartTls", "true"), out var tls) || tls,
            Username = Get("SmtpUsername", ""),
            Password = Unprotect(Get(PasswordKey, "")),
            FromEmail = Get("FromEmail", ""),
            FromName = Get("FromName", "")
        };
    }

    /// <summary>Kayıtlı SMTP ayarlarını, uygulama genelinde paylaşılan nesneye kopyalar.</summary>
    public async Task ApplySmtpAsync(SmtpSettings target)
    {
        CopySmtp(await LoadSmtpAsync(), target);
    }

    public static void CopySmtp(SmtpSettings source, SmtpSettings target)
    {
        target.SmtpHost = source.SmtpHost;
        target.SmtpPort = source.SmtpPort;
        target.UseSsl = source.UseSsl;
        target.UseStartTls = source.UseStartTls;
        target.Username = source.Username;
        target.Password = source.Password;
        target.FromEmail = source.FromEmail;
        target.FromName = source.FromName;
    }

    public async Task SaveSmtpAsync(SmtpSettings smtp)
    {
        await SetAsync("SmtpHost", smtp.SmtpHost);
        await SetAsync("SmtpPort", smtp.SmtpPort.ToString());
        await SetAsync("UseSsl", smtp.UseSsl.ToString());
        await SetAsync("UseStartTls", smtp.UseStartTls.ToString());
        await SetAsync("SmtpUsername", smtp.Username);
        await SetAsync(PasswordKey, Protect(smtp.Password));
        await SetAsync("FromEmail", smtp.FromEmail);
        await SetAsync("FromName", smtp.FromName);
        await _context.SaveChangesAsync();
    }

    /// <summary>Kayıtlı yapay zeka ayarlarını paylaşılan nesneye yükler. API anahtarları DPAPI ile şifreli saklanır.</summary>
    public async Task ApplyAiAsync(AiSettings target)
    {
        var all = await _context.AppSettings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value);
        string Get(string key) => all.TryGetValue(key, out var v) ? v : "";

        target.Provider = Get("AiProvider") == AiSettings.ProviderClaude ? AiSettings.ProviderClaude : AiSettings.ProviderGemini;
        target.ApiKey = Unprotect(Get("ClaudeApiKey"));
        target.Model = string.IsNullOrWhiteSpace(Get("ClaudeModel")) ? AiSettings.DefaultModel : Get("ClaudeModel");
        target.GeminiApiKey = Unprotect(Get("GeminiApiKey"));
        target.GeminiModel = string.IsNullOrWhiteSpace(Get("GeminiModel")) ? AiSettings.DefaultGeminiModel : Get("GeminiModel");
    }

    public async Task SaveAiAsync(AiSettings settings)
    {
        await SetAsync("AiProvider", settings.Provider == AiSettings.ProviderClaude ? AiSettings.ProviderClaude : AiSettings.ProviderGemini);
        await SetAsync("ClaudeApiKey", Protect(settings.ApiKey));
        await SetAsync("ClaudeModel", string.IsNullOrWhiteSpace(settings.Model) ? AiSettings.DefaultModel : settings.Model.Trim());
        await SetAsync("GeminiApiKey", Protect(settings.GeminiApiKey));
        await SetAsync("GeminiModel", string.IsNullOrWhiteSpace(settings.GeminiModel) ? AiSettings.DefaultGeminiModel : settings.GeminiModel.Trim());
        await _context.SaveChangesAsync();
    }
    public async Task<int> GetCheckIntervalMinutesAsync()
    {
        var setting = await _context.AppSettings.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Key == "CheckIntervalMinutes");
        return int.TryParse(setting?.Value, out var minutes) && minutes > 0
            ? minutes
            : DefaultCheckIntervalMinutes;
    }

    public async Task SaveCheckIntervalMinutesAsync(int minutes)
    {
        if (minutes < 1) throw new ArgumentOutOfRangeException(nameof(minutes), "Aralık en az 1 dakika olmalı.");
        await SetAsync("CheckIntervalMinutes", minutes.ToString());
        await _context.SaveChangesAsync();
    }

    private async Task SetAsync(string key, string value)
    {
        var setting = await _context.AppSettings.FirstOrDefaultAsync(s => s.Key == key);
        if (setting == null)
        {
            _context.AppSettings.Add(new AppSetting { Key = key, Value = value });
        }
        else
        {
            setting.Value = value;
            setting.UpdatedAt = DateTime.UtcNow;
        }
    }

    private static string Protect(string plain)
    {
        if (string.IsNullOrEmpty(plain)) return "";
        var bytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(plain), null, DataProtectionScope.CurrentUser);
        return ProtectedPrefix + Convert.ToBase64String(bytes);
    }

    private static string Unprotect(string stored)
    {
        if (string.IsNullOrEmpty(stored)) return "";
        if (!stored.StartsWith(ProtectedPrefix)) return stored; // eski, şifrelenmemiş kayıt
        try
        {
            var bytes = ProtectedData.Unprotect(
                Convert.FromBase64String(stored[ProtectedPrefix.Length..]), null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch (CryptographicException)
        {
            return ""; // başka bir Windows kullanıcısıyla şifrelenmiş
        }
    }
}
