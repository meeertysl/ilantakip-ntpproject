using DevExpress.XtraEditors;
using ListingMonitor.WinForms.Ui;

namespace ListingMonitor.WinForms.Pages;

/// <summary>Sayfaların ana pencereyle konuşma yolu: meşgul yönetimi, yenileme, pencere açma.</summary>
public class PageHost
{
    /// <summary>Uzun işi sırayla çalıştırır, sırasında işlem düğmelerini kapatır (paylaşılan DbContext güvenliği).</summary>
    public required Func<string, Func<Task>, string, Task> RunBusy { get; init; }
    public required Func<Task> RefreshAll { get; init; }
    public required Func<Form, DialogResult> ShowDialog { get; init; }
    public required Action<string> SetStatus { get; init; }
    public required Action<Control> RegisterAction { get; init; }
}

public abstract class PageBase : XtraUserControl
{
    protected PageHost Host { get; }

    protected PageBase(PageHost host)
    {
        Host = host;
        Dock = DockStyle.Fill;
        Padding = new Padding(28, 12, 28, 20);
        Theme.Bind(this, Role.Background);
    }

    /// <summary>Sayfanın verisini servislerden yeniden yükler. Meşgul bayrağı çağıran tarafından yönetilir.</summary>
    public abstract Task LoadAsync();

    /// <summary>İşlem düğmesi oluşturur ve "meşgulken kapat" listesine ekler.</summary>
    protected SimpleButton Action(string text, ButtonKind kind, Func<Task> onClick)
    {
        var button = UiFactory.Button(text, kind, async (_, _) => await onClick());
        Host.RegisterAction(button);
        return button;
    }

    protected static void Info(string message, string title = "İlan Takip Sistemi") =>
        XtraMessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    protected static bool Confirm(string message) =>
        XtraMessageBox.Show(message, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
}
