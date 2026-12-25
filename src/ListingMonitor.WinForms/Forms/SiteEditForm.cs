using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using ListingMonitor.Domain.Entities;
using ListingMonitor.Domain.Enums;

namespace ListingMonitor.WinForms.Forms;

/// <summary>Site ekleme/düzenleme penceresi. Doğrulama başarılıysa verileri Site nesnesine yazar.</summary>
public class SiteEditForm : XtraForm
{
    private readonly TextEdit _name = new();
    private readonly TextEdit _url = new();
    private readonly ComboBoxEdit _type = new();
    private readonly SpinEdit _interval = new();
    private readonly CheckEdit _active = new() { Text = "Aktif" };
    private readonly SimpleButton _selectors = new() { Text = "Seçici Ayarları..." };
    private SiteParserConfig? _config;

    public Site Entity { get; }

    public SiteEditForm(Site site, bool isNew)
    {
        Entity = site;
        Text = isNew ? "Yeni Site" : "Siteyi Düzenle";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
                _config = Entity.ParserConfig;

        _type.Properties.Items.AddRange(new[] { "Otomatik", "Manuel" });
        _type.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _interval.Properties.MinValue = 0;
        _interval.Properties.MaxValue = 1440;
        _interval.Properties.IsFloatValue = false;
        _interval.Properties.NullText = "";

        var layout = new LayoutControl { Dock = DockStyle.Fill };
        layout.AddItem("Site adı", _name);
        layout.AddItem("Adres (URL)", _url);
        layout.AddItem("Tür", _type);
        layout.AddItem("Kontrol aralığı (dk)", _interval);
        layout.AddItem(string.Empty, _active);
        layout.AddItem(string.Empty, _selectors);
        _type.SelectedIndexChanged += (_, _) => _selectors.Enabled = _type.SelectedIndex == 1;
        _selectors.Click += (_, _) =>
        {
            using var dialog = new ParserConfigForm(_config);
            if (dialog.ShowDialog(this) == DialogResult.OK) _config = dialog.Config;
        };

        var ok = new SimpleButton { Text = "Kaydet", DialogResult = DialogResult.None };
        var cancel = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) => Save();
        layout.AddItem(string.Empty, ok);
        layout.AddItem(string.Empty, cancel);
        this.HostLayout(layout, 480);
        AcceptButton = ok;
        CancelButton = cancel;

        _name.Text = Entity.Name;
        _url.Text = Entity.BaseUrl;
        _type.SelectedIndex = Entity.SiteType == SiteType.AutoSupported ? 0 : 1;
        _selectors.Enabled = _type.SelectedIndex == 1;
        _interval.EditValue = Entity.CheckIntervalMinutes;
        _active.Checked = Entity.IsActive;
    }

    private void Save()
    {
        var name = _name.Text.Trim();
        var url = _url.Text.Trim();

        if (name.Length == 0)
        {
            Warn("Site adı boş olamaz.", _name);
            return;
        }
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            Warn("Geçerli bir adres girin (http:// veya https:// ile başlamalı).", _url);
            return;
        }

        var isManual = _type.SelectedIndex == 1;
        if (isManual && _config == null)
        {
            Warn("Manuel siteler için önce \"Seçici Ayarları\"nı doldurun.", _selectors);
            return;
        }

        Entity.ParserConfig = isManual ? _config : Entity.ParserConfig;
        Entity.Name = name;
        Entity.BaseUrl = url;
        Entity.SiteType = _type.SelectedIndex == 0 ? SiteType.AutoSupported : SiteType.Manual;
        Entity.CheckIntervalMinutes = _interval.EditValue is null or DBNull || _interval.Value == 0
            ? null
            : (int)_interval.Value;
        Entity.IsActive = _active.Checked;

        DialogResult = DialogResult.OK;
    }

    private static void Warn(string message, Control focus)
    {
        XtraMessageBox.Show(message, "Eksik veya hatalı bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        focus.Focus();
    }
}
