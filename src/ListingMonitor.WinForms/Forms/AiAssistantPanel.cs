using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using ListingMonitor.Application.Services;
using ListingMonitor.Infrastructure.Ai;
using ListingMonitor.WinForms.Models;
using ListingMonitor.WinForms.Pages;
using ListingMonitor.WinForms.Ui;

namespace ListingMonitor.WinForms.Forms;

/// <summary>
/// 🤖 AI Asistan sekmesi: Claude ile ilanlarda doğal dille arama ve son ilanların özeti.
/// Uzun süren çağrılar, ana pencerenin "meşgul" mekanizması üzerinden çalıştırılır.
/// </summary>
public class AiAssistantPanel : PageBase
{
    private readonly AiAssistantService _assistant = AppBootstrapper.Get<AiAssistantService>();

    private readonly TextEdit _query = new() { Dock = DockStyle.Fill };
    private readonly GridControl _grid;
    private readonly MemoEdit _output = new() { Dock = DockStyle.Bottom, Height = 190 };

    public AiAssistantPanel(PageHost host) : base(host)
    {
        _query.Properties.NullValuePrompt =
            "Ne arıyorsunuz? Örn: Ankara'da yazılım stajı, yarı zamanlı ve uzaktan çalışılabilen işler...";
        _query.KeyDown += async (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            await SearchAsync();
        };

        _output.Properties.ReadOnly = true;
        _output.Properties.ScrollBars = ScrollBars.Vertical;
        _output.Text = "Arama sonuçları yukarıda listelenir. \"Son İlanları Özetle\" Claude'un yazdığı özeti burada gösterir.";

        var header = UiFactory.PageHeader("🤖 AI Asistan",
            Action("📝 Son İlanları Özetle", ButtonKind.Ghost, SummarizeAsync),
            Action("✨ AI ile Ara", ButtonKind.Primary, SearchAsync));

        var queryRow = new Panel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 0, 0, 8), BackColor = Color.Transparent };
        queryRow.Controls.Add(_query);

        _grid = UiFactory.Grid(out var view);
        view.OptionsView.ShowAutoFilterRow = false;
        view.DoubleClick += (_, _) =>
        {
            if (view.GetFocusedRow() is AiHitRow row) ListingLinks.Open(row.Baglanti);
        };

        var card = UiFactory.Card(16);
        card.Dock = DockStyle.Fill;
        card.Controls.Add(_grid);
        card.Controls.Add(_output);

        Controls.Add(card);
        Controls.Add(queryRow);
        Controls.Add(header);
    }

    public override Task LoadAsync() => Task.CompletedTask;

    private async Task SearchAsync()
    {
        var query = _query.Text.Trim();
        if (query.Length == 0)
        {
            Info("Önce ne aradığınızı yazın.", "AI Asistan");
            return;
        }

        if (!await HasListingsAsync()) return;

        List<AiSearchHit>? hits = null;
        await Host.RunBusy("Claude ilanlarda arıyor...",
            async () => hits = await Guard(() => _assistant.SearchAsync(query)), "AI araması tamamlandı");
        if (hits == null) return;

        var rows = hits.Select(h => new AiHitRow(h)).ToList();
        UiFactory.Bind(_grid, rows);
        _output.Text = rows.Count == 0
            ? "İsteğinize uygun ilan bulunamadı. Farklı kelimelerle tekrar deneyin."
            : $"{rows.Count} ilan bulundu. Bağlantıyı açmak için bir satıra çift tıklayın.";
    }

    private async Task SummarizeAsync()
    {
        if (!await HasListingsAsync()) return;

        string? summary = null;
        await Host.RunBusy("Claude ilanları özetliyor...",
            async () => summary = await Guard(() => _assistant.SummarizeRecentAsync()), "Özet hazır");
        if (summary != null) _output.Text = summary.ReplaceLineEndings("\r\n");
    }

    /// <summary>Veritabanında hiç ilan yokken Claude'a boşuna gitmez; kullanıcıyı önce taramaya yönlendirir.</summary>
    private async Task<bool> HasListingsAsync()
    {
        if (await AppBootstrapper.Get<ListingService>().CountAsync() > 0) return true;

        _output.Text = "Veritabanında henüz hiç ilan yok, bu yüzden aranacak bir şey yok. " +
                       "Önce 🌐 Siteler sekmesinden bir siteyi 🔄 ile tarayın.";
        Info("Henüz ilan yok. Önce Siteler sekmesinden bir siteyi tarayın.", "AI Asistan");
        return false;
    }

    // Yapay zeka hatalarını kullanıcıya anlaşılır biçimde gösterir; başarısızlıkta null/default döner.
    private static async Task<T?> Guard<T>(Func<Task<T>> call)
    {
        try
        {
            return await call();
        }
        catch (AiServiceException ex)
        {
            XtraMessageBox.Show(ex.Message, "AI Asistan", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return default;
        }
    }
}
