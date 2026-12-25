using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraTab;
using ListingMonitor.Application.Services;
using ListingMonitor.WinForms.Models;
using ListingMonitor.WinForms.Ui;

namespace ListingMonitor.WinForms.Pages;

/// <summary>📋 Loglar: sistem günlüğü (konsol çıktısı) ve e-posta bildirim geçmişi.</summary>
public class LogsPage : PageBase
{
    private readonly NotificationService _notifications = AppBootstrapper.Get<NotificationService>();

    private readonly MemoEdit _console = new() { Dock = DockStyle.Fill };
    private readonly GridControl _grid;

    public LogsPage(PageHost host) : base(host)
    {
        var header = UiFactory.PageHeader("Sistem Logları",
            Action("🗑️ Temizle", ButtonKind.Ghost, () => { UiLog.Clear(); _console.Text = ""; return Task.CompletedTask; }),
            Action("🔄 Yenile", ButtonKind.Ghost, Host.RefreshAll));

        _console.Properties.ReadOnly = true;
        _console.Properties.ScrollBars = ScrollBars.Both;
        _console.Properties.WordWrap = false;
        _console.Font = new Font("Consolas", 10f);
        _console.Text = UiLog.Snapshot().ReplaceLineEndings("\r\n");
        UiLog.LineAdded += OnLine;
        Disposed += (_, _) => UiLog.LineAdded -= OnLine;

        _grid = UiFactory.Grid(out _);

        var tabs = new XtraTabControl { Dock = DockStyle.Fill };
        var consolePage = new XtraTabPage { Text = "Sistem Logları" };
        consolePage.Controls.Add(_console);
        var historyPage = new XtraTabPage { Text = "Bildirim Geçmişi" };
        historyPage.Controls.Add(_grid);
        tabs.TabPages.Add(consolePage);
        tabs.TabPages.Add(historyPage);

        var card = UiFactory.Card(12);
        card.Dock = DockStyle.Fill;
        card.Controls.Add(tabs);

        Controls.Add(card);
        Controls.Add(header);
    }

    private void OnLine(string line)
    {
        if (IsDisposed) return;
        void Append()
        {
            _console.Text += line + "\r\n";
            _console.SelectionStart = _console.Text.Length;
            _console.ScrollToCaret();
        }
        if (InvokeRequired) BeginInvoke(Append); else Append();
    }

    public override async Task LoadAsync()
    {
        var rows = (await _notifications.GetRecentNotificationsAsync()).Select(n => new LogRow(n)).ToList();
        UiFactory.Bind(_grid, rows);
    }
}
