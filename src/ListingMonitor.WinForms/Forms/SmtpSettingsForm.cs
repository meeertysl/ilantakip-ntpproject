using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using ListingMonitor.Application.Services;
using ListingMonitor.Infrastructure.Ai;
using ListingMonitor.Infrastructure.Email;

namespace ListingMonitor.WinForms.Forms;

/// <summary>E-posta (SMTP) ve genel kontrol aralığı ayarları.</summary>
public class SmtpSettingsForm : XtraForm
{
    private readonly SettingsService _settings;
    private readonly SmtpSettings _shared;

    private readonly TextEdit _host = new();
    private readonly SpinEdit _port = new();
    private readonly ComboBoxEdit _security = new();
    private readonly TextEdit _username = new();
    private readonly TextEdit _password = new();
    private readonly TextEdit _fromEmail = new();
    private readonly TextEdit _fromName = new();
    private readonly SpinEdit _interval = new();
    private readonly ComboBoxEdit _aiProvider = new();
    private readonly TextEdit _geminiKey = new();
    private readonly ComboBoxEdit _geminiModel = new();
    private readonly TextEdit _aiKey = new();
    private readonly ComboBoxEdit _aiModel = new();
    private readonly SimpleButton _test = new() { Text = "SMTP Bağlantısını Test Et" };
    private readonly SimpleButton _save = new() { Text = "Kaydet" };
    private readonly AiSettings _sharedAi;

    public SmtpSettingsForm(SettingsService settings, SmtpSettings shared, AiSettings sharedAi, int checkIntervalMinutes)
    {
        _settings = settings;
        _shared = shared;
        _sharedAi = sharedAi;
        Text = "E-posta, Takip ve AI Ayarları";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        
        _port.Properties.MinValue = 1;
        _port.Properties.MaxValue = 65535;
        _port.Properties.IsFloatValue = false;
        _interval.Properties.MinValue = 1;
        _interval.Properties.MaxValue = 1440;
        _interval.Properties.IsFloatValue = false;
        _security.Properties.Items.AddRange(new[] { "Yok", "STARTTLS (587)", "SSL/TLS (465)" });
        _security.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _password.Properties.PasswordChar = '●';
        _aiProvider.Properties.Items.AddRange(new[] { "Gemini (ücretsiz katman var)", "Claude (ücretli)" });
        _aiProvider.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _geminiKey.Properties.PasswordChar = '●';
        _geminiKey.Properties.NullValuePrompt = "aistudio.google.com'dan alınır (boşsa GEMINI_API_KEY kullanılır)";
        _geminiModel.Properties.Items.AddRange(new[] { "gemini-2.5-flash", "gemini-2.5-flash-lite", "gemini-2.5-pro" });
        _aiKey.Properties.PasswordChar = '●';
        _aiKey.Properties.NullValuePrompt = "sk-ant-... (boşsa ANTHROPIC_API_KEY ortam değişkeni kullanılır)";
        _aiModel.Properties.Items.AddRange(new[] { "claude-opus-5-5", "claude-sonnet-5-5", "claude-haiku-4-5" });

        var layout = new LayoutControl { Dock = DockStyle.Fill };
        layout.AddItem("SMTP sunucusu", _host);
        layout.AddItem("Port", _port);
        layout.AddItem("Güvenlik", _security);
        layout.AddItem("Kullanıcı adı", _username);
        layout.AddItem("Parola (şifreli saklanır)", _password);
        layout.AddItem("Gönderen e-posta", _fromEmail);
        layout.AddItem("Gönderen adı", _fromName);
        layout.AddItem("Otomatik kontrol aralığı (dk)", _interval);
        layout.AddItem("Yapay zeka sağlayıcısı", _aiProvider);
        layout.AddItem("Gemini API anahtarı (şifreli)", _geminiKey);
        layout.AddItem("Gemini modeli", _geminiModel);
        layout.AddItem("Claude API anahtarı (şifreli)", _aiKey);
        layout.AddItem("Claude modeli", _aiModel);
        layout.AddItem(string.Empty, _test);
        layout.AddItem(string.Empty, _save);
        var cancel = new SimpleButton { Text = "Kapat", DialogResult = DialogResult.Cancel };
        layout.AddItem(string.Empty, cancel);
        this.HostLayout(layout, 520);
        CancelButton = cancel;

        _test.Click += async (_, _) => await TestAsync();
        _save.Click += async (_, _) => await SaveAsync();

        _host.Text = shared.SmtpHost;
        _port.Value = shared.SmtpPort;
        _security.SelectedIndex = shared.UseSsl ? 2 : shared.UseStartTls ? 1 : 0;
        _username.Text = shared.Username;
        _password.Text = shared.Password;
        _fromEmail.Text = shared.FromEmail;
        _fromName.Text = shared.FromName;
        _interval.Value = checkIntervalMinutes;
        _aiProvider.SelectedIndex = sharedAi.Provider == AiSettings.ProviderClaude ? 1 : 0;
        _geminiKey.Text = sharedAi.GeminiApiKey;
        _geminiModel.Text = sharedAi.GeminiModel;
        _aiKey.Text = sharedAi.ApiKey;
        _aiModel.Text = sharedAi.Model;
    }

    private SmtpSettings Read() => new()
    {
        SmtpHost = _host.Text.Trim(),
        SmtpPort = (int)_port.Value,
        UseSsl = _security.SelectedIndex == 2,
        UseStartTls = _security.SelectedIndex == 1,
        Username = _username.Text.Trim(),
        Password = _password.Text,
        FromEmail = _fromEmail.Text.Trim(),
        FromName = _fromName.Text.Trim()
    };

    private string? Validate(SmtpSettings s)
    {
        if (s.SmtpHost.Length == 0) return "SMTP sunucusu boş olamaz.";
        if (s.FromEmail.Length == 0) return "Gönderen e-posta adresi boş olamaz.";
        try { _ = new System.Net.Mail.MailAddress(s.FromEmail); }
        catch (FormatException) { return "Gönderen e-posta adresi geçerli değil."; }
        return null;
    }

    private async Task TestAsync()
    {
        var settings = Read();
        var error = Validate(settings);
        if (error != null) { XtraMessageBox.Show(error, "Eksik bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

        SetBusy(true);
        try
        {
            var failure = await new SmtpEmailService(settings).TestConnectionDetailedAsync();
            XtraMessageBox.Show(
                failure == null ? "Bağlantı ve kimlik doğrulama başarılı." : $"Bağlantı kurulamadı.\n\n{failure}",
                "Bağlantı testi", MessageBoxButtons.OK, failure == null ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
        finally { SetBusy(false); }
    }

    private async Task SaveAsync()
    {
        var settings = Read();
        // SMTP alanları tamamen boşsa (yalnızca AI ayarı kaydediliyorsa) e-posta doğrulaması atlanır.
        var smtpUntouched = settings.SmtpHost.Length == 0 && settings.FromEmail.Length == 0;
        var error = smtpUntouched ? null : Validate(settings);
        if (error != null) { XtraMessageBox.Show(error, "Eksik bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

        var ai = new AiSettings
        {
            Provider = _aiProvider.SelectedIndex == 1 ? AiSettings.ProviderClaude : AiSettings.ProviderGemini,
            GeminiApiKey = _geminiKey.Text.Trim(),
            GeminiModel = _geminiModel.Text.Trim(),
            ApiKey = _aiKey.Text.Trim(),
            Model = _aiModel.Text.Trim()
        };

        SetBusy(true);
        try
        {
            await _settings.SaveSmtpAsync(settings);
            await _settings.SaveAiAsync(ai);
            await _settings.SaveCheckIntervalMinutesAsync((int)_interval.Value);
            SettingsService.CopySmtp(settings, _shared);
            _sharedAi.Provider = ai.Provider;
            _sharedAi.GeminiApiKey = ai.GeminiApiKey;
            _sharedAi.GeminiModel = string.IsNullOrWhiteSpace(ai.GeminiModel) ? AiSettings.DefaultGeminiModel : ai.GeminiModel;
            _sharedAi.ApiKey = ai.ApiKey;
            _sharedAi.Model = string.IsNullOrWhiteSpace(ai.Model) ? AiSettings.DefaultModel : ai.Model;
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Kaydedilemedi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private void SetBusy(bool busy)
    {
        _test.Enabled = _save.Enabled = !busy;
        UseWaitCursor = busy;
    }
}
