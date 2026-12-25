using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using ListingMonitor.Domain.Entities;
using ListingMonitor.Domain.Enums;

namespace ListingMonitor.WinForms.Forms;

/// <summary>Manuel (XPath/CSS) siteler için ilan seçicilerinin girildiği pencere.</summary>
public class ParserConfigForm : XtraForm
{
    private readonly ComboBoxEdit _selectorType = new();
    private readonly TextEdit _item = new();
    private readonly TextEdit _title = new();
    private readonly TextEdit _price = new();
    private readonly TextEdit _url = new();
    private readonly TextEdit _date = new();
    private readonly TextEdit _id = new();
    private readonly TextEdit _encoding = new();

    public SiteParserConfig Config { get; }

    public ParserConfigForm(SiteParserConfig? existing)
    {
        Config = existing ?? new SiteParserConfig();
        Text = "Seçici Ayarları (Manuel Site)";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        
        _selectorType.Properties.Items.AddRange(new[] { "CSS", "XPath" });
        _selectorType.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

        var hint = new LabelControl
        {
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Text = "İlan kutusu seçicisi sayfadaki her ilanı bulur; diğer seçiciler her ilanın içinde, ilan kutusuna göre çalışır. " +
                   "Örn. XPath: //div[@class='ilan']  →  başlık: .//h2   adres: .//a/@href"
        };

        var layout = new LayoutControl { Dock = DockStyle.Fill };
        layout.AddItem(string.Empty, hint);
        layout.AddItem("Seçici türü", _selectorType);
        layout.AddItem("İlan kutusu seçicisi *", _item);
        layout.AddItem("Başlık seçicisi *", _title);
        layout.AddItem("Adres (link) seçicisi *", _url);
        layout.AddItem("Fiyat seçicisi", _price);
        layout.AddItem("Tarih seçicisi", _date);
        layout.AddItem("İlan numarası seçicisi", _id);
        layout.AddItem("Karakter kodlaması", _encoding);

        var ok = new SimpleButton { Text = "Tamam" };
        var cancel = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) => Save();
        layout.AddItem(string.Empty, ok);
        layout.AddItem(string.Empty, cancel);
        this.HostLayout(layout, 620);
        AcceptButton = ok;
        CancelButton = cancel;

        _selectorType.SelectedIndex = Config.SelectorType == SelectorType.XPath ? 1 : 0;
        _item.Text = Config.ListingItemSelector;
        _title.Text = Config.TitleSelector;
        _price.Text = Config.PriceSelector;
        _url.Text = Config.UrlSelector;
        _date.Text = Config.DateSelector ?? "";
        _id.Text = Config.ListingIdSelector ?? "";
        _encoding.Text = string.IsNullOrWhiteSpace(Config.Encoding) ? "utf-8" : Config.Encoding;
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_item.Text)) { Warn("İlan kutusu seçicisi boş olamaz.", _item); return; }
        if (string.IsNullOrWhiteSpace(_title.Text)) { Warn("Başlık seçicisi boş olamaz.", _title); return; }
        if (string.IsNullOrWhiteSpace(_url.Text)) { Warn("Adres seçicisi boş olamaz.", _url); return; }

        var encoding = _encoding.Text.Trim();
        try { System.Text.Encoding.GetEncoding(encoding.Length == 0 ? "utf-8" : encoding); }
        catch (ArgumentException) { Warn($"Bilinmeyen karakter kodlaması: {encoding}", _encoding); return; }

        Config.SelectorType = _selectorType.SelectedIndex == 1 ? SelectorType.XPath : SelectorType.Css;
        Config.ListingItemSelector = _item.Text.Trim();
        Config.TitleSelector = _title.Text.Trim();
        Config.PriceSelector = _price.Text.Trim();
        Config.UrlSelector = _url.Text.Trim();
        Config.DateSelector = string.IsNullOrWhiteSpace(_date.Text) ? null : _date.Text.Trim();
        Config.ListingIdSelector = string.IsNullOrWhiteSpace(_id.Text) ? null : _id.Text.Trim();
        Config.Encoding = encoding.Length == 0 ? "utf-8" : encoding;

        DialogResult = DialogResult.OK;
    }

    private static void Warn(string message, Control focus)
    {
        XtraMessageBox.Show(message, "Eksik veya hatalı bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        focus.Focus();
    }
}
