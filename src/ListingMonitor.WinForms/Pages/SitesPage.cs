using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using ListingMonitor.Application.Services;
using ListingMonitor.Domain.Entities;
using ListingMonitor.Domain.Enums;
using ListingMonitor.WinForms.Forms;
using ListingMonitor.WinForms.Models;
using ListingMonitor.WinForms.Ui;

namespace ListingMonitor.WinForms.Pages;

/// <summary>🌐 Siteler: ekle, düzenle, tara, aktif/pasif yap, sil.</summary>
public class SitesPage : PageBase
{
    private readonly SiteService _sites = AppBootstrapper.Get<SiteService>();
    private readonly MonitoringService _monitoring = AppBootstrapper.Get<MonitoringService>();

    private readonly GridControl _grid;
    private readonly GridView _view;

    public SitesPage(PageHost host) : base(host)
    {
        var header = UiFactory.PageHeader("Site Yönetimi",
            Action("➕ Site Ekle", ButtonKind.Success, AddAsync),
            Action("🔄 Yenile", ButtonKind.Ghost, Host.RefreshAll));

        _grid = UiFactory.Grid(out _view);
        var card = UiFactory.Card(16);
        card.Dock = DockStyle.Fill;
        card.Controls.Add(_grid);

        Controls.Add(card);
        Controls.Add(header);
    }

    public override async Task LoadAsync()
    {
        var rows = (await _sites.GetAllSitesAsync()).Select(s => new SiteRow(s)).ToList();
        _view.Columns.Clear();
        UiFactory.Bind(_grid, rows);
        GridActions.Add(_grid, _view,
            new GridActions.RowAction("✏️", "Düzenle", r => _ = EditAsync((SiteRow)r)),
            new GridActions.RowAction("🔄", "Şimdi tara", r => _ = ScrapeAsync((SiteRow)r)),
            new GridActions.RowAction("🔀", "Aktif / pasif yap", r => _ = ToggleAsync((SiteRow)r)),
            new GridActions.RowAction("🗑️", "Sil", r => _ = DeleteAsync((SiteRow)r)));
    }

    private async Task AddAsync()
    {
        var site = new Site { IsActive = true, SiteType = SiteType.AutoSupported };
        using var form = new SiteEditForm(site, isNew: true);
        if (Host.ShowDialog(form) != DialogResult.OK) return;

        await Host.RunBusy("Site kaydediliyor...", () => _sites.AddSiteAsync(site), "Site eklendi");
        await Host.RefreshAll();
    }

    private async Task EditAsync(SiteRow row)
    {
        using var form = new SiteEditForm(row.Source, isNew: false);
        if (Host.ShowDialog(form) != DialogResult.OK) return;

        await Host.RunBusy("Site güncelleniyor...", () => _sites.UpdateSiteAsync(row.Source), "Site güncellendi");
        await Host.RefreshAll();
    }

    private async Task ToggleAsync(SiteRow row)
    {
        row.Source.IsActive = !row.Source.IsActive;
        await Host.RunBusy("Durum değiştiriliyor...", () => _sites.UpdateSiteAsync(row.Source),
            row.Source.IsActive ? "Site aktif" : "Site pasif");
        await Host.RefreshAll();
    }

    private async Task DeleteAsync(SiteRow row)
    {
        if (!Confirm($"\"{row.Ad}\" sitesi ve ona bağlı tüm ilanlar silinecek. Emin misiniz?")) return;

        await Host.RunBusy("Site siliniyor...", () => _sites.DeleteSiteAsync(row.Source.Id), "Site silindi");
        await Host.RefreshAll();
    }

    private async Task ScrapeAsync(SiteRow row)
    {
        var result = new MonitoringResult();
        await Host.RunBusy($"{row.Ad} taranıyor...",
            async () => result = await _monitoring.RunSiteAsync(row.Source.Id), "Tarama tamamlandı");
        await Host.RefreshAll();
        ScanReport.Show(result);
    }
}

/// <summary>Tarama sonucu özeti penceresi (hata varsa uyarı ikonuyla).</summary>
public static class ScanReport
{
    public static void Show(MonitoringResult result)
    {
        var message = $"{result.SitesChecked} site tarandı, {result.NewListings} yeni ilan bulundu, " +
                      $"{result.NotificationsSent} bildirim gönderildi.";
        if (result.Errors.Count > 0)
            message += "\n\nHatalar:\n• " + string.Join("\n• ", result.Errors);

        XtraMessageBox.Show(message, "Tarama sonucu", MessageBoxButtons.OK,
            result.Errors.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
    }
}
