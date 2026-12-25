using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using ListingMonitor.Application.Services;
using ListingMonitor.Domain.Entities;
using ListingMonitor.WinForms.Forms;
using ListingMonitor.WinForms.Models;
using ListingMonitor.WinForms.Ui;

namespace ListingMonitor.WinForms.Pages;

/// <summary>🔔 Kurallar: ekle, düzenle, eşleşen ilanları gör, test mail, aktif/pasif, sil.</summary>
public class RulesPage : PageBase
{
    private readonly SiteService _sites = AppBootstrapper.Get<SiteService>();
    private readonly AlertRuleService _rules = AppBootstrapper.Get<AlertRuleService>();
    private readonly ListingService _listings = AppBootstrapper.Get<ListingService>();
    private readonly NotificationService _notifications = AppBootstrapper.Get<NotificationService>();

    private readonly GridControl _grid;
    private readonly GridView _view;

    public RulesPage(PageHost host) : base(host)
    {
        var header = UiFactory.PageHeader("Alarm Kuralları",
            Action("➕ Kural Ekle", ButtonKind.Warning, AddAsync),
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
        var rows = (await _rules.GetAllRulesAsync()).Select(r => new RuleRow(r)).ToList();
        _view.Columns.Clear();
        UiFactory.Bind(_grid, rows);
        GridActions.Add(_grid, _view,
            new GridActions.RowAction("✏️", "Düzenle", r => _ = EditAsync((RuleRow)r)),
            new GridActions.RowAction("🎯", "Eşleşen ilanları göster", r => _ = ShowMatchesAsync((RuleRow)r)),
            new GridActions.RowAction("📧", "Test maili gönder", r => _ = SendTestMailAsync((RuleRow)r)),
            new GridActions.RowAction("🔄", "Aktif / pasif yap", r => _ = ToggleAsync((RuleRow)r)),
            new GridActions.RowAction("🗑️", "Sil", r => _ = DeleteAsync((RuleRow)r)));
    }

    private async Task AddAsync()
    {
        var rule = new AlertRule();
        var sites = await _sites.GetAllSitesAsync();
        using var form = new RuleEditForm(rule, sites, isNew: true);
        if (Host.ShowDialog(form) != DialogResult.OK) return;

        await Host.RunBusy("Kural kaydediliyor...", () => _rules.AddRuleAsync(rule), "Kural eklendi");
        await Host.RefreshAll();
    }

    private async Task EditAsync(RuleRow row)
    {
        var sites = await _sites.GetAllSitesAsync();
        using var form = new RuleEditForm(row.Source, sites, isNew: false);
        if (Host.ShowDialog(form) != DialogResult.OK) return;

        await Host.RunBusy("Kural güncelleniyor...", () => _rules.UpdateRuleAsync(row.Source), "Kural güncellendi");
        await Host.RefreshAll();
    }

    private async Task ToggleAsync(RuleRow row)
    {
        row.Source.IsActive = !row.Source.IsActive;
        await Host.RunBusy("Durum değiştiriliyor...", () => _rules.UpdateRuleAsync(row.Source),
            row.Source.IsActive ? "Kural aktif" : "Kural pasif");
        await Host.RefreshAll();
    }

    private async Task DeleteAsync(RuleRow row)
    {
        if (!Confirm($"\"{row.Ad}\" kuralı silinecek. Emin misiniz?")) return;

        await Host.RunBusy("Kural siliniyor...", () => _rules.DeleteRuleAsync(row.Source.Id), "Kural silindi");
        await Host.RefreshAll();
    }

    /// <summary>Kuralın mevcut ilanlarla ne kadar eşleştiğini gösterir ("yalnızca yeni ilanlar" şartı yok sayılır).</summary>
    private async Task ShowMatchesAsync(RuleRow row)
    {
        List<Listing> matches = new();
        await Host.RunBusy("Eşleşmeler hesaplanıyor...", async () =>
        {
            var preview = new AlertRule
            {
                SiteId = row.Source.SiteId,
                Keywords = row.Source.Keywords,
                MinPrice = row.Source.MinPrice,
                MaxPrice = row.Source.MaxPrice,
                City = row.Source.City,
                OnlyNewListings = false // geçmiş ilanlarda "yeni" şartı anlamsız
            };
            matches = (await _listings.GetListingsAsync())
                .Where(l => _rules.DoesListingMatchRule(l, preview))
                .ToList();
        }, "Analiz tamamlandı");

        using var form = new MatchedListingsForm(row.Ad, matches);
        Host.ShowDialog(form);
    }

    private async Task SendTestMailAsync(RuleRow row)
    {
        var to = row.Source.EmailsToNotify.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault();
        if (to == null) { Info("Bu kuralda e-posta adresi yok."); return; }

        var ok = false;
        await Host.RunBusy("Test maili gönderiliyor...", async () =>
        {
            try
            {
                await _notifications.SendEmailAsync(
                    $"Test: {row.Ad}",
                    $"<p>Bu, <b>{System.Net.WebUtility.HtmlEncode(row.Ad)}</b> kuralı için gönderilen bir test mailidir.</p>",
                    to);
                ok = true;
            }
            catch (Exception ex)
            {
                DevExpress.XtraEditors.XtraMessageBox.Show(
                    $"Mail gönderilemedi: {ex.Message}\nAyarlardan SMTP bilgilerini kontrol edin.",
                    "Test maili", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }, "Test maili işlemi bitti");

        if (ok) Info($"Test maili {to} adresine gönderildi.");
    }
}
