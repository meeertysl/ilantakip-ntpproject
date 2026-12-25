using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using ListingMonitor.Application.Services;
using ListingMonitor.Domain.Entities;
using ListingMonitor.WinForms.Models;
using ListingMonitor.WinForms.Ui;

namespace ListingMonitor.WinForms.Pages;

/// <summary>📋 İlanlar: toplam sayı, site filtresi, ilan listesi, Excel'e aktarma.</summary>
public class ListingsPage : PageBase
{
    private readonly SiteService _sites = AppBootstrapper.Get<SiteService>();
    private readonly ListingService _listings = AppBootstrapper.Get<ListingService>();

    private readonly Label _title = UiFactory.Text("📋 Toplam 0 İlan", 18f, bold: true);
    private readonly ComboBoxEdit _siteFilter = new() { Width = 260 };
    private readonly GridControl _grid;
    private List<Site> _siteList = new();

    public ListingsPage(PageHost host) : base(host)
    {
        var export = Action("📥 Excel'e Aktar", ButtonKind.Ghost, () => { ExportToExcel(); return Task.CompletedTask; });
        var header = new Panel { Dock = DockStyle.Top, Height = 64, Padding = new Padding(0, 12, 0, 12) };
        Theme.Bind(header, Role.Background);
        _title.Dock = DockStyle.Left;
        _title.TextAlign = ContentAlignment.MiddleLeft;
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, BackColor = Color.Transparent };
        buttons.Controls.Add(export);
        header.Controls.Add(buttons);
        header.Controls.Add(_title);

        // Filtre kartı
        _siteFilter.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _siteFilter.Dock = DockStyle.Left;
        var filterLabel = UiFactory.Text("🔍 Filtre:", 11f, role: Role.Muted);
        filterLabel.Dock = DockStyle.Left;
        filterLabel.Padding = new Padding(0, 6, 12, 0);
        var filterButton = Action("🔄 Filtrele", ButtonKind.Primary, Host.RefreshAll);
        filterButton.Dock = DockStyle.Left;
        var filterCard = UiFactory.Card(14);
        filterCard.Dock = DockStyle.Top;
        filterCard.Height = 66;
        filterCard.Controls.Add(filterButton);
        filterCard.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 10, BackColor = Color.Transparent });
        filterCard.Controls.Add(_siteFilter);
        filterCard.Controls.Add(filterLabel);

        _grid = UiFactory.Grid(out var view);
        view.DoubleClick += (_, _) =>
        {
            if (view.GetFocusedRow() is ListingRow row) ListingLinks.Open(row.Baglanti);
        };
        var card = UiFactory.Card(16);
        card.Dock = DockStyle.Fill;
        card.Controls.Add(_grid);

        Controls.Add(card);
        Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Color.Transparent });
        Controls.Add(filterCard);
        Controls.Add(header);
    }

    public override async Task LoadAsync()
    {
        _siteList = await _sites.GetAllSitesAsync();
        var selected = _siteFilter.SelectedIndex;
        _siteFilter.Properties.Items.Clear();
        _siteFilter.Properties.Items.Add("Tüm Siteler");
        _siteFilter.Properties.Items.AddRange(_siteList.Select(s => s.Name).ToArray());
        _siteFilter.SelectedIndex = selected >= 0 && selected < _siteFilter.Properties.Items.Count ? selected : 0;

        int? siteId = _siteFilter.SelectedIndex > 0 ? _siteList[_siteFilter.SelectedIndex - 1].Id : null;
        var rows = (await _listings.GetListingsAsync(siteId)).Select(l => new ListingRow(l)).ToList();
        UiFactory.Bind(_grid, rows);
        _title.Text = $"📋 Toplam {rows.Count} İlan";
    }

    private void ExportToExcel()
    {
        using var dialog = new SaveFileDialog { Filter = "Excel dosyası (*.xlsx)|*.xlsx", FileName = "ilanlar.xlsx" };
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        try
        {
            _grid.ExportToXlsx(dialog.FileName);
            Host.SetStatus($"Dışa aktarıldı: {dialog.FileName}");
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Dışa aktarma başarısız", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
