using ListingMonitor.Domain.Entities;

namespace ListingMonitor.Application.Services;

/// <summary>Bir tarama turunun özeti.</summary>
public class MonitoringResult
{
    public int SitesChecked { get; set; }
    public int NewListings { get; set; }
    public int NotificationsSent { get; set; }
    public List<string> Errors { get; } = new();

    public void Add(MonitoringResult other)
    {
        SitesChecked += other.SitesChecked;
        NewListings += other.NewListings;
        NotificationsSent += other.NotificationsSent;
        Errors.AddRange(other.Errors);
    }
}

/// <summary>
/// Tarama → yeni ilan tespiti → uyarı kuralı eşleştirme → e-posta bildirimi akışını yönetir.
/// Servisler paylaşılan tek bir DbContext kullandığı için çağıran taraf aynı anda yalnızca
/// bir işlem başlatmalıdır (arayüz bunu "meşgul" bayrağıyla sağlar).
/// </summary>
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public class MonitoringService
{
    private readonly SiteService _siteService;
    private readonly AlertRuleService _ruleService;
    private readonly NotificationService _notificationService;
    private readonly SettingsService _settings;
    private readonly Dictionary<int, DateTime> _lastRun = new();

    public MonitoringService(
        SiteService siteService,
        AlertRuleService ruleService,
        NotificationService notificationService,
        SettingsService settings)
    {
        _siteService = siteService;
        _ruleService = ruleService;
        _notificationService = notificationService;
        _settings = settings;
    }

    /// <summary>Tek bir siteyi tarar, eşleşen kurallar için bildirim gönderir.</summary>
    public async Task<MonitoringResult> RunSiteAsync(int siteId)
    {
        var result = new MonitoringResult();
        var site = await _siteService.GetSiteByIdAsync(siteId)
                   ?? throw new InvalidOperationException($"Site bulunamadı (Id={siteId}).");
        try
        {
            result.SitesChecked = 1;
            var newListings = await _siteService.ScrapeSiteAsync(siteId);
            result.NewListings = newListings.Count;
            result.NotificationsSent = await NotifyAsync(newListings, result);
        }
        catch (Exception ex)
        {
            result.Errors.Add($"{site.Name}: {ex.Message}");
        }
        finally
        {
            _lastRun[siteId] = DateTime.UtcNow;
        }
        return result;
    }

    /// <summary>Tüm aktif siteleri, kontrol aralığına bakmadan hemen tarar.</summary>
    public async Task<MonitoringResult> RunAllAsync()
    {
        var total = new MonitoringResult();
        foreach (var site in await _siteService.GetActiveSitesAsync())
            total.Add(await RunSiteAsync(site.Id));
        return total;
    }

    /// <summary>Kontrol aralığı dolan aktif siteleri tarar. Aralığı olmayan siteler genel aralığı kullanır.</summary>
    public async Task<MonitoringResult> RunDueSitesAsync()
    {
        var defaultInterval = await _settings.GetCheckIntervalMinutesAsync();
        var total = new MonitoringResult();

        foreach (var site in await _siteService.GetActiveSitesAsync())
        {
            var interval = site.CheckIntervalMinutes is > 0 ? site.CheckIntervalMinutes.Value : defaultInterval;
            if (_lastRun.TryGetValue(site.Id, out var last) && DateTime.UtcNow - last < TimeSpan.FromMinutes(interval))
                continue;

            total.Add(await RunSiteAsync(site.Id));
        }
        return total;
    }

    private async Task<int> NotifyAsync(List<Listing> newListings, MonitoringResult result)
    {
        if (newListings.Count == 0) return 0;

        var rules = await _ruleService.GetActiveRulesAsync();
        var sent = 0;
        foreach (var listing in newListings)
        {
            foreach (var rule in rules.Where(r => _ruleService.DoesListingMatchRule(listing, r)))
            {
                try
                {
                    await _notificationService.SendListingNotificationAsync(rule, listing);
                    sent++;
                }
                catch (Exception ex)
                {
                    result.Errors.Add($"Bildirim ({rule.Name}): {ex.Message}");
                }
            }
        }
        return sent;
    }
}
