using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using ListingMonitor.Domain.Entities;
using ListingMonitor.Domain.Enums;

namespace ListingMonitor.WinForms.Models;

// Grid'lerde gösterilen, kullanıcıya uygun başlıklara sahip satır sınıfları.
// Asıl entity "Source" alanında tutulur ve grid'de gizlenir.

public class SiteRow
{
    public SiteRow(Site site) => Source = site;

    [Browsable(false)] public Site Source { get; }

    [Display(Name = "Site Adı", Order = 0)] public string Ad => Source.Name;
    [Display(Name = "Adres", Order = 1)] public string Adres => Source.BaseUrl;
    [Display(Name = "Tür", Order = 2)]
    public string Tur => Source.SiteType == SiteType.AutoSupported ? "Otomatik" : "Manuel";
    [Display(Name = "Kontrol Aralığı (dk)", Order = 3)] public int? Aralik => Source.CheckIntervalMinutes;
    [Display(Name = "Durum", Order = 4)] public string Durum => Source.IsActive ? "● Aktif" : "○ Pasif";
    [Display(Name = "Oluşturulma", Order = 5)] public DateTime Olusturulma => Source.CreatedAt.ToLocalTime();
}

public class ListingRow
{
    public ListingRow(Listing listing) => Source = listing;

    [Browsable(false)] public Listing Source { get; }

    [Display(Name = "Başlık", Order = 0)] public string Baslik => Source.Title;
    [Display(Name = "Şirket", Order = 1)] public string? Sirket => Source.Company;
    [Display(Name = "Şehir", Order = 2)] public string? Sehir => Source.City;
    [Display(Name = "Fiyat", Order = 3)] public decimal? Fiyat => Source.Price;
    [Display(Name = "Site", Order = 4)] public string Site => Source.Site?.Name ?? "";
    [Display(Name = "İlk Görülme", Order = 5)] public DateTime IlkGorulme => Source.FirstSeenAt.ToLocalTime();
    [Display(Name = "Aktif", Order = 6)] public bool Aktif => Source.IsActive;
    [Display(Name = "Bağlantı", Order = 7)] public string Baglanti => Source.Url;
}

public class RecentRow
{
    public RecentRow(Listing listing) => Source = listing;

    [Browsable(false)] public Listing Source { get; }

    [Display(Name = "Başlık", Order = 0)] public string Baslik => Source.Title;
    [Display(Name = "Site", Order = 1)] public string Site => Source.Site?.Name ?? "";
    [Display(Name = "Şehir", Order = 2)] public string? Sehir => Source.City;
    [Display(Name = "Fiyat", Order = 3)] public decimal? Fiyat => Source.Price;
    [Display(Name = "Saat", Order = 4)] public string Saat => Source.FirstSeenAt.ToLocalTime().ToString("dd.MM HH:mm");
    [Browsable(false)] public string Baglanti => Source.Url;
}

public class AiHitRow
{
    public AiHitRow(ListingMonitor.Application.Services.AiSearchHit hit) => Source = hit;

    [Browsable(false)] public ListingMonitor.Application.Services.AiSearchHit Source { get; }

    [Display(Name = "Başlık", Order = 0)] public string Baslik => Source.Listing.Title;
    [Display(Name = "Şirket", Order = 1)] public string? Sirket => Source.Listing.Company;
    [Display(Name = "Şehir", Order = 2)] public string? Sehir => Source.Listing.City;
    [Display(Name = "Claude'un Gerekçesi", Order = 3)] public string Gerekce => Source.Reason;
    [Display(Name = "Bağlantı", Order = 4)] public string Baglanti => Source.Listing.Url;
}

public class RuleRow
{
    public RuleRow(AlertRule rule) => Source = rule;

    [Browsable(false)] public AlertRule Source { get; }

    [Display(Name = "Kural Adı", Order = 0)] public string Ad => Source.Name;
    [Display(Name = "Site", Order = 1)] public string Site => Source.Site?.Name ?? "Tüm siteler";
    [Display(Name = "Anahtar Kelimeler", Order = 2)] public string? Anahtar => Source.Keywords;
    [Display(Name = "Min Fiyat", Order = 3)] public decimal? MinFiyat => Source.MinPrice;
    [Display(Name = "Maks Fiyat", Order = 4)] public decimal? MaksFiyat => Source.MaxPrice;
    [Display(Name = "Şehir", Order = 5)] public string? Sehir => Source.City;
    [Display(Name = "Bildirim E-postaları", Order = 6)] public string Epostalar => Source.EmailsToNotify;
    [Display(Name = "Durum", Order = 7)] public string Durum => Source.IsActive ? "● Aktif" : "○ Pasif";
}

public class LogRow
{
    public LogRow(NotificationLog log) => Source = log;

    [Browsable(false)] public NotificationLog Source { get; }

    [Display(Name = "Gönderim Zamanı", Order = 0)] public DateTime Zaman => Source.SentAt.ToLocalTime();
    [Display(Name = "Alıcı", Order = 1)] public string Alici => Source.ToEmail;
    [Display(Name = "Durum", Order = 2)]
    public string Durum => Source.Status == NotificationStatus.Success ? "Başarılı" : "Başarısız";
    [Display(Name = "Hata Mesajı", Order = 3)] public string? Hata => Source.ErrorMessage;
}
