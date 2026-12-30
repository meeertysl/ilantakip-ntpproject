using ListingMonitor.Application.Services;
using ListingMonitor.Domain.Entities;
using ListingMonitor.Domain.Enums;
using ListingMonitor.Infrastructure.Ai;
using ListingMonitor.Infrastructure.Data;
using ListingMonitor.Infrastructure.Email;
using ListingMonitor.Infrastructure.Scraping;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ListingMonitor.WinForms;

/// <summary>
/// Uygulamanın bağımlılıklarını (veritabanı, servisler) kuran ve ilk verileri hazırlayan sınıf.
/// </summary>
public static class AppBootstrapper
{
    public static IServiceProvider Services { get; private set; } = null!;

    public static async Task<IServiceProvider> BuildAsync()
    {
        var services = new ServiceCollection();

        var appDataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ListingMonitor");
        Directory.CreateDirectory(appDataDir);
        var dbPath = Path.Combine(appDataDir, "listingmonitor.db");

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={dbPath}")
            .Options;
        var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        await DefaultSiteSeeder.SeedAsync(context);
        services.AddSingleton(context);

        var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.Add("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
        services.AddSingleton(httpClient);

        services.AddSingleton<ISiteScraper, ModernScrapingService>();
        services.AddSingleton<ListingDiffService>();

        var smtpSettings = new SmtpSettings();
        services.AddSingleton(smtpSettings);
        services.AddSingleton<IEmailService>(sp => new SmtpEmailService(sp.GetRequiredService<SmtpSettings>()));

        services.AddSingleton<SiteService>(sp => new SiteService(
            sp.GetRequiredService<AppDbContext>(),
            sp.GetRequiredService<ISiteScraper>(),
            sp.GetRequiredService<HttpClient>()));
        services.AddSingleton<AlertRuleService>();
        services.AddSingleton<ListingService>();
        services.AddSingleton<NotificationService>();
        var aiSettings = new AiSettings();
        services.AddSingleton(aiSettings);
        services.AddSingleton<ClaudeAiService>();
        services.AddSingleton<GeminiAiService>(sp => new GeminiAiService(sp.GetRequiredService<AiSettings>(), sp.GetRequiredService<HttpClient>()));
        services.AddSingleton<IAiService, RoutingAiService>();
        services.AddSingleton<AiAssistantService>();
        services.AddSingleton<SettingsService>();
        services.AddSingleton<MonitoringService>();
        services.AddSingleton<InitialRunEmailService>();
        services.AddSingleton<DatabaseBackupService>();

        Services = services.BuildServiceProvider();

        await LoadSmtpSettingsAsync(Services.GetRequiredService<SettingsService>(), smtpSettings);
        try { await Services.GetRequiredService<SettingsService>().ApplyAiAsync(aiSettings); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"AI ayarları yüklenemedi: {ex.Message}"); }
        await EnsureDefaultSitesAsync(context, Services.GetRequiredService<SiteService>());

        return Services;
    }

    public static T Get<T>() where T : notnull => Services.GetRequiredService<T>();

    private static async Task LoadSmtpSettingsAsync(SettingsService settings, SmtpSettings smtp)
    {
        try
        {
            await settings.ApplySmtpAsync(smtp);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"SMTP ayarları yüklenemedi: {ex.Message}");
        }
    }

    private static async Task EnsureDefaultSitesAsync(AppDbContext context, SiteService siteService)
    {
        var defaults = new[]
        {
            // İlanburda (ilanburda.net) artık erişilebilir olmadığı için varsayılan listeden çıkarıldı.
            (Name: "Youthall", Url: "https://www.youthall.com/tr/talent-programs/")
        };

        var existing = await context.Sites.Select(s => s.Name).ToListAsync();
        foreach (var (name, url) in defaults)
        {
            if (existing.Contains(name)) continue;
            await siteService.AddSiteAsync(new Site
            {
                Name = name,
                BaseUrl = url,
                SiteType = SiteType.AutoSupported,
                IsActive = true
            });
        }
    }
}
