using ListingMonitor.Domain.Entities;
using ListingMonitor.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ListingMonitor.Application.Services;

public class ListingService
{
    private readonly AppDbContext _context;

    public ListingService(AppDbContext context)
    {
        _context = context;
    }

    /// <param name="take">Verilirse yalnızca en yeni bu kadar ilan döndürülür.</param>
    public async Task<List<Listing>> GetListingsAsync(int? siteId = null, int? take = null)
    {
        var query = _context.Listings
            .AsNoTracking()
            .Include(l => l.Site)
            .AsQueryable();

        if (siteId.HasValue)
            query = query.Where(l => l.SiteId == siteId.Value);

        var ordered = query.OrderByDescending(l => l.FirstSeenAt);
        return take.HasValue
            ? await ordered.Take(take.Value).ToListAsync()
            : await ordered.ToListAsync();
    }

    /// <summary>Verilen UTC zamanından sonra ilk kez görülen ilan sayısı (Dashboard "Bugün Bulunan").</summary>
    public async Task<int> CountSinceAsync(DateTime sinceUtc)
    {
        return await _context.Listings.CountAsync(l => l.FirstSeenAt >= sinceUtc);
    }

    /// <summary>Tüm ilanları ve bildirim kayıtlarını siler (siteler ve kurallar korunur). Geri alınamaz.</summary>
    public async Task DeleteAllListingsAndLogsAsync()
    {
        await _context.NotificationLogs.ExecuteDeleteAsync();
        await _context.Listings.ExecuteDeleteAsync();
        _context.ChangeTracker.Clear();
    }

    public async Task<int> CountAsync(int? siteId = null)
    {
        return siteId.HasValue
            ? await _context.Listings.CountAsync(l => l.SiteId == siteId.Value)
            : await _context.Listings.CountAsync();
    }
}
