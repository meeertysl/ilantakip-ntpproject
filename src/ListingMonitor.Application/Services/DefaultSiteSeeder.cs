using ListingMonitor.Domain.Entities;
using ListingMonitor.Domain.Enums;
using ListingMonitor.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ListingMonitor.Application.Services;

/// <summary>
/// Hazır adapter'ı olan siteleri (Youthall, Microfon, Bursverenler, İlanburda) bir kereliğine ekler.
/// Aynı siteden zaten varsa dokunmaz. Kullanıcı sonradan sildiği siteyi geri getirmemek için
/// işlem "DefaultSitesSeeded" ayarıyla işaretlenir.
/// </summary>
public static class DefaultSiteSeeder
{
    private const string SeededKey = "DefaultSitesSeeded";

    private static readonly (string Name, string Url, string Host)[] Defaults =
    {
        ("Youthall", "https://www.youthall.com/tr/talent-programs/", "youthall.com"),
        ("Microfon Burslar", "https://microfon.co/scholarship", "microfon.co"),
        ("Bursverenler", "https://bursverenler.org/?lang=tr", "bursverenler.org"),
        ("İlanburda İş İlanları", "https://www.ilanburda.net/8/is-ilanlari", "ilanburda.net"),
    };

    /// <summary>Eklenen site sayısını döndürür.</summary>
    public static async Task<int> SeedAsync(AppDbContext context)
    {
        if (await context.AppSettings.AnyAsync(s => s.Key == SeededKey))
            return 0;

        var urls = (await context.Sites.Select(s => s.BaseUrl).ToListAsync())
            .Select(u => u.ToLowerInvariant()).ToList();

        var added = 0;
        foreach (var (name, url, host) in Defaults)
        {
            if (urls.Any(u => u.Contains(host))) continue;
            context.Sites.Add(new Site
            {
                Name = name,
                BaseUrl = url,
                SiteType = SiteType.AutoSupported,
                IsActive = true
            });
            added++;
        }

        context.AppSettings.Add(new AppSetting { Key = SeededKey, Value = "1", UpdatedAt = DateTime.UtcNow });
        await context.SaveChangesAsync();
        return added;
    }
}
