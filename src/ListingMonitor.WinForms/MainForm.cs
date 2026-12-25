using DevExpress.XtraEditors;
using DevExpress.XtraTab;
using ListingMonitor.Application.Services;
using ListingMonitor.WinForms.Forms;
using ListingMonitor.WinForms.Pages;
using ListingMonitor.WinForms.Ui;

namespace ListingMonitor.WinForms;

/// <summary>
/// Ana pencere. Eski uygulamanın tasarımını izler: üstte başlık bandı (başlık, durum, zamanlayıcı düğmesi),
/// altında emojili sekmeler. Her sekme ayrı bir sayfa sınıfıdır (Pages klasörü).
/// </summary>
public class MainForm : XtraForm
{
    private readonly MonitoringService _monitoring = AppBootstrapper.Get<MonitoringService>();

    private readonly Label _status = UiFactory.Text("Scheduler durduruldu", 10f, role: Role.Muted);
    private readonly DevExpress.XtraEditors.SimpleButton _schedulerButton;
    private readonly System.Windows.Forms.Timer _autoTimer = new() { Interval = 60_000 };
    private readonly XtraTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly List<PageBase> _pages = new();
    private readonly List<Control> _actions = new();

    private bool _busy;
    private bool _dialogOpen;

    public MainForm()
    {
        Text = "İlan Takip Sistemi";
        Width = 1320;
        Height = 820;
        MinimumSize = new Size(1000, 640);
        StartPosition = FormStartPosition.CenterScreen;
        Theme.Bind(this, Role.Background);

        _schedulerButton = UiFactory.Button("▶️ Başlat", ButtonKind.Success, (_, _) => ToggleScheduler(), 130);
        Controls.Add(_tabs);
        Controls.Add(BuildHeader());

        var host = new PageHost
        {
            RunBusy = RunBusyAsync,
            RefreshAll = RefreshAllAsync,
            ShowDialog = ShowGuarded,
            SetStatus = text => _status.Text = text,
            RegisterAction = control => _actions.Add(control)
        };

        AddPage("📊 Dashboard", new DashboardPage(host));
        AddPage("🌐 Siteler", new SitesPage(host));
        AddPage("🔔 Kurallar", new RulesPage(host));
        AddPage("📋 İlanlar", new ListingsPage(host));
        AddPage("🤖 AI Asistan", new AiAssistantPanel(host));
        AddPage("⚙️ Ayarlar", new SettingsPage(host));
        AddPage("📋 Loglar", new LogsPage(host));

        _tabs.AppearancePage.Header.Font = new Font("Segoe UI", 11f);
        _tabs.AppearancePage.HeaderActive.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        _tabs.HeaderLocation = DevExpress.XtraTab.TabHeaderLocation.Top;

        _autoTimer.Tick += async (_, _) => await AutoTickAsync();
        FormClosed += (_, _) => _autoTimer.Dispose();
        Load += async (_, _) =>
        {
            FitToScreen();
            await RefreshAllAsync();
        };
    }

    /// <summary>Yüksek DPI/ölçekli ekranlarda pencerenin ekran dışına taşmasını önler.</summary>
    private void FitToScreen()
    {
        var area = Screen.FromControl(this).WorkingArea;
        var width = Math.Min(Width, (int)(area.Width * 0.96));
        var height = Math.Min(Height, (int)(area.Height * 0.96));
        Size = new Size(width, height);
        Location = new Point(area.Left + (area.Width - width) / 2, area.Top + (area.Height - height) / 2);
    }

    // ---------------------------------------------------------------- Kurulum

    private Panel BuildHeader()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 88, Padding = new Padding(24, 14, 24, 14) };
        Theme.Bind(header, Role.Card);

        var icon = new Label
        {
            Text = "🎯",
            Font = new Font("Segoe UI Emoji", 20f),
            ForeColor = Color.White,
            BackColor = Theme.Accent,
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(58, 58),
            Dock = DockStyle.Left
        };

        var title = UiFactory.Text("İlan Takip Sistemi", 18f, bold: true);
        title.Location = new Point(0, 0);
        var subtitle = UiFactory.Text("Otomatik ilan izleme ve bildirim", 10f, role: Role.Muted);
        subtitle.Location = new Point(2, 36);
        var titles = new Panel { Dock = DockStyle.Left, Width = 360, Padding = new Padding(16, 4, 0, 0), BackColor = Color.Transparent };
        var titleBox = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        titleBox.Controls.Add(title);
        titleBox.Controls.Add(subtitle);
        titles.Controls.Add(titleBox);

        // Sağ taraf: durum hapı + zamanlayıcı düğmesi
        _status.AutoSize = true;
        var pill = new Panel { Dock = DockStyle.Right, Width = 330, Padding = new Padding(16, 12, 16, 8) };
        Theme.Bind(pill, Role.Background);
        var dot = new Label { Text = "●", ForeColor = Theme.Success, AutoSize = true, BackColor = Color.Transparent, Location = new Point(14, 12) };
        _status.Location = new Point(34, 12);
        pill.Controls.Add(dot);
        pill.Controls.Add(_status);

        var buttonHost = new Panel { Dock = DockStyle.Right, Width = 150, Padding = new Padding(10, 6, 0, 0), BackColor = Color.Transparent };
        _schedulerButton.Dock = DockStyle.Top;
        buttonHost.Controls.Add(_schedulerButton);

        // Eklenme sırası yerleşimi belirler: önce durum hapı, sonra düğme (düğme en sağda), sonra başlık, en son ikon.
        header.Controls.Add(pill);
        header.Controls.Add(buttonHost);
        header.Controls.Add(titles);
        header.Controls.Add(icon);
        return header;
    }

    private void AddPage(string title, PageBase page)
    {
        var tab = new XtraTabPage { Text = title };
        tab.Controls.Add(page);
        _tabs.TabPages.Add(tab);
        _pages.Add(page);
    }

    // ---------------------------------------------------------------- Meşgul yönetimi

    /// <summary>
    /// Servisler tek bir paylaşılan DbContext kullandığı için işlemler aynı anda değil sırayla
    /// çalıştırılır. İşlem sürerken işlem düğmeleri kapatılır.
    /// </summary>
    private async Task RunBusyAsync(string busyText, Func<Task> work, string doneText)
    {
        if (_busy) return;
        _busy = true;
        SetActionsEnabled(false);
        _status.Text = busyText;
        try
        {
            await work();
            _status.Text = doneText;
        }
        catch (Exception ex)
        {
            _status.Text = "Hata oluştu";
            XtraMessageBox.Show(ex.Message, "İşlem başarısız", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _busy = false;
            SetActionsEnabled(true);
        }
    }

    private void SetActionsEnabled(bool enabled)
    {
        foreach (var control in _actions) control.Enabled = enabled;
    }

    private async Task RefreshAllAsync()
    {
        await RunBusyAsync("Veriler yükleniyor...", async () =>
        {
            foreach (var page in _pages) await page.LoadAsync();
        }, _autoTimer.Enabled ? "Scheduler çalışıyor" : "Hazır");
    }

    private DialogResult ShowGuarded(Form dialog)
    {
        _dialogOpen = true;
        try { return dialog.ShowDialog(this); }
        finally { _dialogOpen = false; }
    }

    // ---------------------------------------------------------------- Zamanlayıcı

    private void ToggleScheduler()
    {
        var start = !_autoTimer.Enabled;
        _autoTimer.Enabled = start;
        _schedulerButton.Text = start ? "⏹ Durdur" : "▶️ Başlat";
        _status.Text = start ? "Scheduler çalışıyor (dakikada bir kontrol)" : "Scheduler durduruldu";
        if (start) _ = AutoTickAsync();
    }

    private async Task AutoTickAsync()
    {
        if (_busy || _dialogOpen) return;

        var result = new MonitoringResult();
        await RunBusyAsync("Otomatik kontrol yapılıyor...",
            async () => result = await _monitoring.RunDueSitesAsync(), "Scheduler çalışıyor");

        if (result.SitesChecked == 0) return;
        await RefreshAllAsync();
        _status.Text = $"Scheduler: {result.NewListings} yeni ilan, {result.NotificationsSent} bildirim" +
                       (result.Errors.Count > 0 ? $", {result.Errors.Count} hata" : "");
    }
}
