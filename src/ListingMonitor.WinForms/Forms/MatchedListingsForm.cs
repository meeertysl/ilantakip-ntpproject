using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using ListingMonitor.Domain.Entities;
using ListingMonitor.WinForms.Models;
using ListingMonitor.WinForms.Ui;

namespace ListingMonitor.WinForms.Forms;

/// <summary>Bir kuralla eşleşen mevcut ilanların listesi (kural analizi).</summary>
public class MatchedListingsForm : XtraForm
{
    public MatchedListingsForm(string ruleName, IReadOnlyList<Listing> matches)
    {
        Text = $"🎯 {ruleName}: {matches.Count} ilan eşleşti";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(960, 560);

        var grid = UiFactory.Grid(out var view);
        UiFactory.Bind(grid, matches.Select(l => new RecentRow(l)).ToList());
        view.DoubleClick += (_, _) =>
        {
            if (view.GetFocusedRow() is RecentRow row) ListingLinks.Open(row.Baglanti);
        };

        var hint = UiFactory.Text(
            matches.Count == 0
                ? "Bu kuralla eşleşen ilan yok. Anahtar kelime, şehir veya fiyat sınırlarını gevşetmeyi deneyin."
                : "Bağlantıyı açmak için bir satıra çift tıklayın.",
            10f, role: Role.Muted);
        hint.Dock = DockStyle.Top;
        hint.Padding = new Padding(8);

        Controls.Add(grid);
        Controls.Add(hint);
    }
}
