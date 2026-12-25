using DevExpress.XtraEditors;
using DevExpress.XtraLayout;

namespace ListingMonitor.WinForms.Forms;

internal static class FormLayoutExtensions
{
    /// <summary>
    /// Düzen kontrolünü forma ekler ve pencere yüksekliğini, tüm alanlar kaydırma
    /// çubuğu olmadan sığacak şekilde düzenin gerektirdiği yüksekliğe ayarlar.
    /// </summary>
    public static void HostLayout(this XtraForm form, LayoutControl layout, int width)
    {
        layout.Dock = DockStyle.Fill;
        form.Controls.Add(layout);

        var needed = layout.Root.MinSize.Height + layout.Padding.Vertical + 24;
        // Ekrana sığmayacak kadar uzun formlarda yüksekliği sınırla; düzen kendi kaydırma çubuğunu gösterir.
        var maxHeight = (int)(Screen.FromControl(form).WorkingArea.Height * 0.82);
        form.ClientSize = new Size(width, Math.Clamp(needed, 200, maxHeight));
    }
}
