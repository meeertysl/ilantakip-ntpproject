using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using ListingMonitor.Application.Services;
using ListingMonitor.WinForms.Models;
using ListingMonitor.WinForms.Ui;

namespace ListingMonitor.WinForms.Pages;

/// <summary>📊 Dashboard: dört sayaç kartı ve son ilanlar.</summary>
public class DashboardPage : PageBase
{
    private readonly SiteService _sites = AppBootstrapper.Get<SiteService>();
    private readonly AlertRuleService _rules = AppBootstrapper.Get<AlertRuleService>();
    private readonly ListingService _listings = AppBootstrapper.Get<ListingService>();
    private readonly NotificationService _notifications = AppBootstrapper.Get<NotificationService>();

    private readonly Label _siteCount;
    private readonly Label _ruleCount;
    private readonly Label _todayListings;
    private readonly Label _todayEmails;
    private readonly GridControl _grid;

    public DashboardPage(PageHost host) : base(host)
    {
        var stats = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 176,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        for (var i = 0; i < 4; i++) stats.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        stats.Controls.Add(StatCard("🌐", "Aktif Site", Theme.Accent, out _siteCount), 0, 0);
        stats.Controls.Add(StatCard("🔔", "Alarm Kuralı", Theme.Success, out _ruleCount), 1, 0);
        stats.Controls.Add(StatCard("📋", "Bugün Bulunan", Theme.Warning, out _todayListings), 2, 0);
        stats.Controls.Add(StatCard("📧", "E-posta Gönderildi", Theme.Purple, out _todayEmails), 3, 0);

        var refresh = Action("🔄 Yenile", ButtonKind.Ghost, Host.RefreshAll);
        var header = UiFactory.PageHeader("📋 Son İlanlar", refresh);

        _grid = UiFactory.Grid(out var view);
        view.OptionsView.ShowAutoFilterRow = false;
        view.DoubleClick += (_, _) => OpenSelected(view);

        var card = UiFactory.Card(16);
        card.Dock = DockStyle.Fill;
        card.Controls.Add(_grid);

        Controls.Add(card);
        Controls.Add(header);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent });
        Controls.Add(stats);
    }

    private static Panel StatCard(string icon, string caption, Color accent, out Label value)
    {
        var card = UiFactory.Card();
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, 14, 0);

        var iconLabel = UiFactory.Text(icon, 22f);
        iconLabel.Location = new Point(0, 0);
        iconLabel.Dock = DockStyle.Top;

        value = UiFactory.Text("0", 30f, bold: true);
        value.ForeColor = accent;
        value.Dock = DockStyle.Top;

        var captionLabel = UiFactory.Text(caption, 10f, role: Role.Muted);
        captionLabel.Dock = DockStyle.Top;

        card.Controls.Add(captionLabel);
        card.Controls.Add(value);
        card.Controls.Add(iconLabel);
        return card;
    }

    public override async Task LoadAsync()
    {
        var todayUtc = DateTime.Now.Date.ToUniversalTime();

        _siteCount.Text = (await _sites.GetActiveSitesAsync()).Count.ToString();
        _ruleCount.Text = (await _rules.GetAllRulesAsync()).Count.ToString();
        _todayListings.Text = (await _listings.CountSinceAsync(todayUtc)).ToString();
        _todayEmails.Text = (await _notifications.CountSuccessfulSinceAsync(todayUtc)).ToString();

        var recent = (await _listings.GetListingsAsync(take: 30)).Select(l => new RecentRow(l)).ToList();
        UiFactory.Bind(_grid, recent);
    }

    private static void OpenSelected(GridView view)
    {
        if (view.GetFocusedRow() is RecentRow row) ListingLinks.Open(row.Baglanti);
    }
}
