using System.Net.Mail;
using DevExpress.XtraEditors;
using ListingMonitor.Application.Services;
using ListingMonitor.Domain.Entities;
using ListingMonitor.Infrastructure.Ai;
using ListingMonitor.Infrastructure.Email;
using ListingMonitor.WinForms.Forms;
using ListingMonitor.WinForms.Ui;

namespace ListingMonitor.WinForms.Pages;

/// <summary>⚙️ Ayarlar: tema, SMTP/AI, ilan maili gönderme, hızlı ayarlar, veritabanı yönetimi.</summary>
public class SettingsPage : PageBase
{
    private readonly SettingsService _settings = AppBootstrapper.Get<SettingsService>();
    private readonly SiteService _sites = AppBootstrapper.Get<SiteService>();
    private readonly ListingService _listings = AppBootstrapper.Get<ListingService>();
    private readonly NotificationService _notifications = AppBootstrapper.Get<NotificationService>();
    private readonly InitialRunEmailService _initialMail = AppBootstrapper.Get<InitialRunEmailService>();
    private readonly SmtpSettings _smtp = AppBootstrapper.Get<SmtpSettings>();
    private readonly AiSettings _ai = AppBootstrapper.Get<AiSettings>();

    private readonly ToggleSwitch _themeToggle = new() { Properties = { OnText = "Gece", OffText = "Gündüz" } };
    private readonly ComboBoxEdit _mailSite = new() { Width = 300 };
    private readonly TextEdit _mailTo = new() { Width = 300 };
    private readonly SpinEdit _interval = new() { Width = 120 };
    private List<Site> _siteList = new();
    private bool _loading;

    public SettingsPage(PageHost host) : base(host)
    {
        AutoScroll = true;

        // Tek sütunlu tablo: kartlar tam genişlikte, yükseklikleri içeriğe göre.
        var stack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 1,
            BackColor = Color.Transparent
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var card in new[] { ThemeCard(), SmtpCard(), MailCard(), QuickCard(), DatabaseCard() })
        {
            card.Dock = DockStyle.Fill;
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(card);
        }
        Controls.Add(stack);
    }

    /// <summary>Başlık + alt başlık + içerik satırı üst üste dizilir; kart yüksekliği içeriğe göre otomatik.</summary>
    private static Panel CardWithHeader(string icon, string title, string subtitle, Color? titleColor = null)
    {
        var card = UiFactory.Card();
        card.AutoSize = true;
        card.AutoSizeMode = AutoSizeMode.GrowAndShrink;

        var heading = UiFactory.Text($"{icon}  {title}", 14f, bold: true);
        if (titleColor.HasValue) heading.ForeColor = titleColor.Value;
        heading.Dock = DockStyle.Top;
        var sub = UiFactory.Text(subtitle, 10f, role: Role.Muted);
        sub.Dock = DockStyle.Top;
        sub.Padding = new Padding(0, 2, 0, 0);

        // Dock=Top denetimler son eklenen en üstte durur; satırlar sonradan Add ile gelir (Row).
        card.Controls.Add(sub);
        card.Controls.Add(heading);
        return card;
    }

    /// <summary>Satırı kartın en altına koyar (Dock=Top denetimlerde BringToFront en alta yerleştirir).</summary>
    private static void AddRow(Panel card, FlowLayoutPanel row)
    {
        card.Controls.Add(row);
        row.BringToFront();
    }

    private static FlowLayoutPanel Row(params Control[] controls)
    {
        var row = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 14, 0, 0)
        };
        row.Controls.AddRange(controls);
        return row;
    }

    private Panel ThemeCard()
    {
        var card = CardWithHeader("🎨", "Tema Ayarları", "Gece veya gündüz modunu seçin");
        _themeToggle.IsOn = Theme.IsDark;
        _themeToggle.Toggled += (_, _) =>
        {
            if (_loading) return;
            Theme.Set(_themeToggle.IsOn);
            _ = Host.RunBusy("Tema değiştiriliyor...", () => Task.CompletedTask, "Tema değişti");
        };
        AddRow(card, Row(UiFactory.Text("🌙 Gece Modu", 11f), _themeToggle, UiFactory.Text("☀️ Gündüz Modu", 11f)));
        return card;
    }

    private Panel SmtpCard()
    {
        var card = CardWithHeader("📧", "SMTP ve AI Ayarları", "E-posta gönderimi, Claude API anahtarı ve takip aralığı");
        AddRow(card, Row(Action("⚙️ SMTP ve AI Ayarlarını Düzenle", ButtonKind.Primary, OpenSettingsAsync)));
        return card;
    }

    private Panel MailCard()
    {
        var card = CardWithHeader("📤", "İlan Mail Gönder", "Seçili sitenin ilanlarını mail olarak gönder");
        _mailSite.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _mailTo.Properties.NullValuePrompt = "ornek@mail.com";
        AddRow(card, Row(
            UiFactory.Text("Site:", 10f, role: Role.Muted), _mailSite,
            UiFactory.Text("   Alıcı e-posta:", 10f, role: Role.Muted), _mailTo,
            Action("📧 İlanları Mail Gönder", ButtonKind.Success, SendListingsMailAsync)));
        return card;
    }

    private Panel QuickCard()
    {
        var card = CardWithHeader("⚡", "Hızlı Ayarlar", "Otomatik takip için varsayılan kontrol aralığı");
        _interval.Properties.MinValue = 1;
        _interval.Properties.MaxValue = 1440;
        _interval.Properties.IsFloatValue = false;
        _interval.Leave += async (_, _) => await SaveIntervalAsync();
        AddRow(card, Row(
            UiFactory.Text("Kontrol aralığı (dakika):", 10f, role: Role.Muted), _interval,
            Action("📧 Test Mail Gönder", ButtonKind.Primary, SendTestMailAsync)));
        return card;
    }

    private Panel DatabaseCard()
    {
        var card = CardWithHeader("🗃️", "Veritabanı Yönetimi", "⚠️ Dikkat: Bu işlemler geri alınamaz!", Theme.Danger);
        AddRow(card, Row(Action("🗑️ İlanları ve Logları Temizle", ButtonKind.Danger, ClearDataAsync)));
        return card;
    }

    public override async Task LoadAsync()
    {
        _loading = true;
        try
        {
            _siteList = await _sites.GetAllSitesAsync();
            _mailSite.Properties.Items.Clear();
            _mailSite.Properties.Items.Add("Tüm Siteler");
            _mailSite.Properties.Items.AddRange(_siteList.Select(s => s.Name).ToArray());
            if (_mailSite.SelectedIndex < 0) _mailSite.SelectedIndex = 0;
            _interval.Value = await _settings.GetCheckIntervalMinutesAsync();
        }
        finally { _loading = false; }
    }

    private async Task OpenSettingsAsync()
    {
        var interval = await _settings.GetCheckIntervalMinutesAsync();
        using var form = new SmtpSettingsForm(_settings, _smtp, _ai, interval);
        Host.ShowDialog(form);
        await Host.RefreshAll();
    }

    private async Task SaveIntervalAsync()
    {
        if (_loading) return;
        await Host.RunBusy("Aralık kaydediliyor...",
            () => _settings.SaveCheckIntervalMinutesAsync((int)_interval.Value), "Kontrol aralığı kaydedildi");
    }

    private async Task SendListingsMailAsync()
    {
        var to = _mailTo.Text.Trim();
        try { _ = new MailAddress(to); }
        catch (FormatException) { Info("Geçerli bir alıcı e-posta adresi girin."); return; }

        int? siteId = _mailSite.SelectedIndex > 0 ? _siteList[_mailSite.SelectedIndex - 1].Id : null;
        if (await _listings.CountAsync(siteId) == 0) { Info("Gönderilecek ilan yok. Önce bir siteyi tarayın."); return; }

        var ok = false;
        await Host.RunBusy("İlanlar mail olarak gönderiliyor...", async () =>
        {
            try { await _initialMail.SendAllListingsAsync(to, siteId); ok = true; }
            catch (Exception ex) { Warn($"Mail gönderilemedi: {ex.Message}"); }
        }, "Mail işlemi bitti");

        if (ok) Info($"İlanlar {to} adresine gönderildi.");
    }

    private async Task SendTestMailAsync()
    {
        if (string.IsNullOrWhiteSpace(_smtp.SmtpHost)) { Info("Önce SMTP ayarlarını yapın."); return; }

        var ok = false;
        await Host.RunBusy("Test maili gönderiliyor...", async () =>
        {
            try
            {
                await _notifications.SendEmailAsync("İlan Takip Sistemi - Test",
                    "<p>SMTP ayarlarınız çalışıyor. ✅</p>");
                ok = true;
            }
            catch (Exception ex) { Warn($"Mail gönderilemedi: {ex.Message}"); }
        }, "Test maili işlemi bitti");

        if (ok) Info($"Test maili {_smtp.FromEmail} adresine gönderildi.");
    }

    private async Task ClearDataAsync()
    {
        if (!Confirm("Tüm ilanlar ve bildirim kayıtları silinecek (siteler ve kurallar kalır). Bu işlem geri alınamaz. Emin misiniz?"))
            return;

        await Host.RunBusy("Veriler temizleniyor...", _listings.DeleteAllListingsAndLogsAsync, "İlanlar ve loglar temizlendi");
        await Host.RefreshAll();
    }

    private static void Warn(string message) =>
        XtraMessageBox.Show(message, "İlan Takip Sistemi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
