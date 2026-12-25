using System.Globalization;
using System.Net.Mail;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using ListingMonitor.Domain.Entities;

namespace ListingMonitor.WinForms.Forms;

/// <summary>Uyarı kuralı ekleme/düzenleme penceresi.</summary>
public class RuleEditForm : XtraForm
{
    private const string AllSites = "Tüm siteler";

    private readonly IReadOnlyList<Site> _sites;
    private readonly TextEdit _name = new();
    private readonly ComboBoxEdit _site = new();
    private readonly TextEdit _keywords = new();
    private readonly TextEdit _minPrice = new();
    private readonly TextEdit _maxPrice = new();
    private readonly TextEdit _city = new();
    private readonly TextEdit _emails = new();
    private readonly CheckEdit _onlyNew = new() { Text = "Yalnızca yeni ilanlar" };
    private readonly CheckEdit _active = new() { Text = "Aktif" };

    public AlertRule Rule { get; }

    public RuleEditForm(AlertRule rule, IReadOnlyList<Site> sites, bool isNew)
    {
        Rule = rule;
        _sites = sites;
        Text = isNew ? "Yeni Uyarı Kuralı" : "Uyarı Kuralını Düzenle";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        
        _site.Properties.Items.Add(AllSites);
        _site.Properties.Items.AddRange(sites.Select(s => s.Name).ToArray());
        _site.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

        var layout = new LayoutControl { Dock = DockStyle.Fill };
        layout.AddItem("Kural adı", _name);
        layout.AddItem("Site", _site);
        layout.AddItem("Anahtar kelimeler (virgülle)", _keywords);
        layout.AddItem("Minimum fiyat", _minPrice);
        layout.AddItem("Maksimum fiyat", _maxPrice);
        layout.AddItem("Şehir", _city);
        layout.AddItem("Bildirim e-postaları (virgülle)", _emails);
        layout.AddItem(string.Empty, _onlyNew);
        layout.AddItem(string.Empty, _active);

        var ok = new SimpleButton { Text = "Kaydet" };
        var cancel = new SimpleButton { Text = "İptal", DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) => Save();
        layout.AddItem(string.Empty, ok);
        layout.AddItem(string.Empty, cancel);
        this.HostLayout(layout, 520);
        AcceptButton = ok;
        CancelButton = cancel;

        _name.Text = rule.Name;
        var siteIndex = rule.SiteId.HasValue ? sites.ToList().FindIndex(s => s.Id == rule.SiteId.Value) + 1 : 0;
        _site.SelectedIndex = Math.Max(siteIndex, 0);
        _keywords.Text = rule.Keywords ?? "";
        _minPrice.Text = rule.MinPrice?.ToString(CultureInfo.CurrentCulture) ?? "";
        _maxPrice.Text = rule.MaxPrice?.ToString(CultureInfo.CurrentCulture) ?? "";
        _city.Text = rule.City ?? "";
        _emails.Text = rule.EmailsToNotify;
        _onlyNew.Checked = rule.OnlyNewListings;
        _active.Checked = rule.IsActive;
    }

    private void Save()
    {
        if (_name.Text.Trim().Length == 0) { Warn("Kural adı boş olamaz.", _name); return; }

        if (!TryParsePrice(_minPrice.Text, out var min)) { Warn("Minimum fiyat geçerli bir sayı olmalı.", _minPrice); return; }
        if (!TryParsePrice(_maxPrice.Text, out var max)) { Warn("Maksimum fiyat geçerli bir sayı olmalı.", _maxPrice); return; }
        if (min < 0 || max < 0) { Warn("Fiyat negatif olamaz.", _minPrice); return; }
        if (min.HasValue && max.HasValue && min > max) { Warn("Minimum fiyat, maksimum fiyattan büyük olamaz.", _minPrice); return; }

        var emails = _emails.Text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (emails.Length == 0) { Warn("En az bir bildirim e-postası girin.", _emails); return; }
        var invalid = emails.FirstOrDefault(e => !IsValidEmail(e));
        if (invalid != null) { Warn($"Geçersiz e-posta adresi: {invalid}", _emails); return; }

        Rule.Name = _name.Text.Trim();
        Rule.SiteId = _site.SelectedIndex <= 0 ? null : _sites[_site.SelectedIndex - 1].Id;
        Rule.Keywords = NullIfEmpty(_keywords.Text);
        Rule.MinPrice = min;
        Rule.MaxPrice = max;
        Rule.City = NullIfEmpty(_city.Text);
        Rule.EmailsToNotify = string.Join(", ", emails);
        Rule.OnlyNewListings = _onlyNew.Checked;
        Rule.IsActive = _active.Checked;

        DialogResult = DialogResult.OK;
    }

    private static bool TryParsePrice(string text, out decimal? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out var parsed)) return false;
        value = parsed;
        return true;
    }

    private static bool IsValidEmail(string email)
    {
        try { return new MailAddress(email).Address == email; }
        catch (FormatException) { return false; }
    }

    private static string? NullIfEmpty(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private static void Warn(string message, Control focus)
    {
        XtraMessageBox.Show(message, "Eksik veya hatalı bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        focus.Focus();
    }
}
