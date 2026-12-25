using System.Diagnostics;

namespace ListingMonitor.WinForms.Ui;

public static class ListingLinks
{
    /// <summary>İlan bağlantısını varsayılan tarayıcıda açar; yalnızca http/https adreslerine izin verir.</summary>
    public static void Open(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return;
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return;
        Process.Start(new ProcessStartInfo(uri.ToString()) { UseShellExecute = true });
    }
}
