using DevExpress.LookAndFeel;

namespace ListingMonitor.WinForms.Ui;

public enum Role { Background, Card, Text, Muted }

/// <summary>
/// Gece/gündüz temalı renk paleti. Eski uygulamadaki renklerle aynıdır
/// (zemin #0F172A, kart #1E293B, vurgu #3B82F6 ...). Denetimler <see cref="Bind"/> ile
/// kaydedilir ve tema değişince otomatik yeniden renklendirilir.
/// </summary>
public static class Theme
{
    public static bool IsDark { get; private set; } = true;

    public static Color Background => IsDark ? Hex("#0F172A") : Hex("#F1F5F9");
    public static Color Card => IsDark ? Hex("#1E293B") : Hex("#FFFFFF");
    public static Color Text => IsDark ? Hex("#F1F5F9") : Hex("#1E293B");
    public static Color Muted => IsDark ? Hex("#94A3B8") : Hex("#64748B");

    public static readonly Color Accent = Hex("#3B82F6");
    public static readonly Color Success = Hex("#10B981");
    public static readonly Color Warning = Hex("#F59E0B");
    public static readonly Color Danger = Hex("#EF4444");
    public static readonly Color Purple = Hex("#8B5CF6");

    private static readonly List<Action> Appliers = new();

    public static event Action? Changed;

    public static Color Hex(string hex) => ColorTranslator.FromHtml(hex);

    public static Color Of(Role role) => role switch
    {
        Role.Background => Background,
        Role.Card => Card,
        Role.Text => Text,
        _ => Muted
    };

    /// <summary>Denetimin zemin/yazı rengini role göre ayarlar ve tema değişimlerine bağlar.</summary>
    public static T Bind<T>(T control, Role role, bool foreground = false) where T : Control
    {
        void Apply()
        {
            if (control.IsDisposed) return;
            if (foreground) control.ForeColor = Of(role);
            else control.BackColor = Of(role);
        }

        Apply();
        Appliers.Add(Apply);
        control.Disposed += (_, _) => Appliers.Remove(Apply);
        return control;
    }

    public static void Set(bool dark)
    {
        IsDark = dark;
        ApplySkin();
        foreach (var apply in Appliers.ToArray()) apply();
        Changed?.Invoke();
    }

    /// <summary>DevExpress kontrollerinin (grid, sekme, pencere) aşağıdaki skin'ini temaya uydurur.</summary>
    public static void ApplySkin()
    {
        UserLookAndFeel.Default.SetSkinStyle(
            SkinStyle.WXI,
            IsDark ? SkinSvgPalette.WXI.Darkness : SkinSvgPalette.WXI.Default);
    }
}
