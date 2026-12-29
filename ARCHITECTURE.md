# 🏗️ Mimari Dökümanı

<div align="center">

**İlan Takip Sistemi - Teknik Mimari ve Tasarım Kararları**

</div>

---

## 📋 İçindekiler

1. [Genel Bakış](#1-genel-bakış)
2. [Katmanlı Mimari](#2-katmanlı-mimari)
3. [Scraping Mimarisi](#3-scraping-mimarisi)
4. [Veritabanı Tasarımı](#4-veritabanı-tasarımı)
5. [UI/UX Mimarisi](#5-uiux-mimarisi)
6. [Akış Diyagramları](#6-akış-diyagramları)
7. [Tasarım Kararları](#7-tasarım-kararları)
8. [Performans Optimizasyonları](#8-performans-optimizasyonları)

---

## 1. Genel Bakış

### 1.1 Sistem Özeti

```
┌──────────────────────────────────────────────────────────────┐
│                    İLAN TAKİP SİSTEMİ                        │
├──────────────────────────────────────────────────────────────┤
│                                                              │
│   ┌──────────┐     ┌──────────┐     ┌──────────┐            │
│   │ Youthall │     │İlanburda │     │ Microfon │   ...      │
│   └────┬─────┘     └────┬─────┘     └────┬─────┘            │
│        │                │                │                   │
│        └────────────────┼────────────────┘                   │
│                         │                                    │
│                         ▼                                    │
│              ┌─────────────────────┐                         │
│              │  Scraping Engine    │                         │
│              │  ├─ ModernScraper   │                         │
│              │  └─ ManualScraper   │                         │
│              └──────────┬──────────┘                         │
│                         │                                    │
│                         ▼                                    │
│              ┌─────────────────────┐                         │
│              │   SQLite Database   │                         │
│              │   (İlanlar, Siteler │                         │
│              │    Kurallar, Loglar)│                         │
│              └──────────┬──────────┘                         │
│                         │                                    │
│           ┌─────────────┼─────────────┐                      │
│           │             │             │                      │
│           ▼             ▼             ▼                      │
│    ┌──────────┐  ┌──────────┐  ┌──────────┐                 │
│    │  Alarm   │  │  Email   │  │Avalonia  │                 │
│    │  Rules   │  │ Service  │  │   UI     │                 │
│    └──────────┘  └──────────┘  └──────────┘                 │
│                                                              │
└──────────────────────────────────────────────────────────────┘
```

### 1.2 Teknoloji Stack

| Katman | Teknoloji | Versiyon |
|--------|-----------|----------|
| Framework | .NET | 8.0 |
| UI | Avalonia | 11.0 |
| Database | SQLite + EF Core | 8.0 |
| HTTP | HttpClient | Built-in |
| HTML Parsing | HtmlAgilityPack | 1.11.x |
| Email | MailKit | 4.x |
| MVVM | CommunityToolkit.Mvvm | 8.x |

---

## 2. Katmanlı Mimari

### 2.1 Clean Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                        Presentation                          │
│  ┌─────────────────────────────────────────────────────┐    │
│  │                    Avalonia UI                       │    │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  │    │
│  │  │   Views     │  │ ViewModels  │  │  Converters │  │    │
│  │  │  (AXAML)    │  │ (MVVM)      │  │             │  │    │
│  │  └─────────────┘  └─────────────┘  └─────────────┘  │    │
│  └─────────────────────────────────────────────────────┘    │
│                              │                               │
│                              │ Dependency Injection          │
│                              ▼                               │
├─────────────────────────────────────────────────────────────┤
│                        Application                           │
│  ┌─────────────────────────────────────────────────────┐    │
│  │                    Services                          │    │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  │    │
│  │  │SiteService  │  │AlertRuleS.  │  │Notification │  │    │
│  │  └─────────────┘  └─────────────┘  └─────────────┘  │    │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  │    │
│  │  │Scheduler    │  │ListingDiff  │  │InitialRun   │  │    │
│  │  └─────────────┘  └─────────────┘  └─────────────┘  │    │
│  └─────────────────────────────────────────────────────┘    │
│                              │                               │
│                              │ Interface Abstraction         │
│                              ▼                               │
├─────────────────────────────────────────────────────────────┤
│                       Infrastructure                         │
│  ┌─────────────────────────────────────────────────────┐    │
│  │              External Dependencies                   │    │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  │    │
│  │  │AppDbContext │  │SmtpEmail    │  │ModernScraper│  │    │
│  │  │(EF Core)    │  │Service      │  │             │  │    │
│  │  └─────────────┘  └─────────────┘  └─────────────┘  │    │
│  │  ┌─────────────────────────────────────────────────┐│    │
│  │  │                  Adapters                       ││    │
│  │  │  ┌─────────┐  ┌─────────┐  ┌─────────┐        ││    │
│  │  │  │Youthall │  │Ilanburda│  │Microfon │        ││    │
│  │  │  │Adapter  │  │Adapter  │  │Adapter  │        ││    │
│  │  │  └─────────┘  └─────────┘  └─────────┘        ││    │
│  │  └─────────────────────────────────────────────────┘│    │
│  └─────────────────────────────────────────────────────┘    │
│                              │                               │
│                              ▼                               │
├─────────────────────────────────────────────────────────────┤
│                          Domain                              │
│  ┌─────────────────────────────────────────────────────┐    │
│  │                    Entities                          │    │
│  │  ┌─────────┐  ┌─────────┐  ┌─────────┐  ┌─────────┐ │    │
│  │  │  Site   │  │ Listing │  │AlertRule│  │AppSett. │ │    │
│  │  └─────────┘  └─────────┘  └─────────┘  └─────────┘ │    │
│  │                     Enums                            │    │
│  │  ┌─────────┐  ┌─────────┐  ┌─────────┐              │    │
│  │  │SiteType │  │Selector │  │Notific. │              │    │
│  │  │         │  │Type     │  │Status   │              │    │
│  │  └─────────┘  └─────────┘  └─────────┘              │    │
│  └─────────────────────────────────────────────────────┘    │
└─────────────────────────────────────────────────────────────┘
```

### 2.2 Proje Bağımlılıkları

```
ListingMonitor.UI
    └── ListingMonitor.Application
            └── ListingMonitor.Infrastructure
                    └── ListingMonitor.Domain
```

**Dependency Flow:**
- UI → Application → Infrastructure → Domain
- Domain hiçbir şeye bağımlı değil (anemic)
- Infrastructure dış kütüphaneleri soyutlar

---

## 3. Scraping Mimarisi

### 3.1 Adapter Pattern

```
┌───────────────────────────────────────────────────────────┐
│                    ISiteScraper                           │
│  ┌─────────────────────────────────────────────────────┐  │
│  │ + FetchListingsAsync(site, config): List<ListingDto>│  │
│  │ + TestAdapterAsync(siteName): bool                  │  │
│  └─────────────────────────────────────────────────────┘  │
└───────────────────────────────────────────────────────────┘
                           △
                           │
           ┌───────────────┼───────────────┐
           │               │               │
           ▼               ▼               ▼
┌─────────────────┐ ┌─────────────────┐ ┌─────────────────┐
│ModernScraping   │ │ManualSiteScraper│ │ (Future)        │
│Service          │ │                 │ │ PlaywrightScr.  │
├─────────────────┤ ├─────────────────┤ ├─────────────────┤
│-youthallAdapter │ │-httpClient      │ │-browser         │
│-ilanburdaAdapter│ │                 │ │                 │
│-microfonAdapter │ │                 │ │                 │
└────────┬────────┘ └─────────────────┘ └─────────────────┘
         │
         │ Composition
         ▼
┌─────────────────────────────────────────────────────────┐
│                    ISiteAdapter                          │
│  ┌───────────────────────────────────────────────────┐  │
│  │ + SiteName: string                                │  │
│  │ + BaseUrl: string                                 │  │
│  │ + ScrapeListingsAsync(): List<ListingDto>         │  │
│  │ + IsAvailableAsync(): bool                        │  │
│  │ + Dispose()                                       │  │
│  └───────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────┘
                           △
                           │
           ┌───────────────┼───────────────┐
           │               │               │
           ▼               ▼               ▼
┌─────────────────┐ ┌─────────────────┐ ┌─────────────────┐
│YouthallAdapter  │ │IlanburdaAdapter │ │MicrofonAdapter  │
├─────────────────┤ ├─────────────────┤ ├─────────────────┤
│REST API         │ │HTML Parsing     │ │Next.js JSON     │
│JSON Response    │ │Table Rows       │ │__NEXT_DATA__    │
└─────────────────┘ └─────────────────┘ └─────────────────┘
```

### 3.2 Scraping Stratejileri

| Site | Strateji | Teknik Detay |
|------|----------|--------------|
| Youthall | REST API | `/api/talent-programs` endpoint |
| İlanburda | HTML Parsing | `<tr class="satir_link">` |
| Microfon | Next.js | `__NEXT_DATA__` JSON parse |
| Manuel Siteler | XPath/CSS | HtmlAgilityPack |

### 3.3 ManualSiteScraper Akışı

```
┌─────────────┐
│ HTTP GET    │
│ Base URL    │
└──────┬──────┘
       │
       ▼
┌─────────────┐
│ HTML Parse  │
│ HtmlAgility │
└──────┬──────┘
       │
       ▼
┌─────────────────────────────────────┐
│ Select Nodes                        │
│ XPath: //div[@class='item']         │
│ CSS:   .item-list .item             │
└──────┬──────────────────────────────┘
       │
       ▼
┌─────────────────────────────────────┐
│ For Each Node:                      │
│   ├─ Extract Title  (.//h2/a)       │
│   ├─ Extract URL    (.//a/@href)    │
│   ├─ Extract Price  (.//span.price) │
│   ├─ Extract City   (.//span.city)  │
│   └─ Extract ID     (.//a/@href)    │
└──────┬──────────────────────────────┘
       │
       ▼
┌─────────────┐
│ Create DTO  │
│ List        │
└─────────────┘
```

---

## 4. Veritabanı Tasarımı

### 4.1 Entity-Relationship Diagram

```
                    ┌─────────────────┐
                    │   AppSettings   │
                    ├─────────────────┤
                    │ Id (PK)         │
                    │ Key (Unique)    │
                    │ Value           │
                    └─────────────────┘


┌─────────────────┐       1:1        ┌─────────────────┐
│     Sites       │◄────────────────►│SiteParserConfig │
├─────────────────┤                  ├─────────────────┤
│ Id (PK)         │                  │ Id (PK,FK)      │
│ Name            │                  │ ListingItemSel. │
│ BaseUrl         │                  │ TitleSelector   │
│ SiteType        │                  │ UrlSelector     │
│ IsActive        │                  │ PriceSelector   │
│ CheckInterval   │                  │ ...             │
│ CreatedAt       │                  │ SelectorType    │
└────────┬────────┘                  │ Encoding        │
         │                           └─────────────────┘
         │
         │ 1:N
         │
         ├──────────────────────────────┐
         │                              │
         ▼                              ▼
┌─────────────────┐            ┌─────────────────┐
│    Listings     │            │   AlertRules    │
├─────────────────┤            ├─────────────────┤
│ Id (PK)         │            │ Id (PK)         │
│ SiteId (FK)     │            │ SiteId (FK)?    │
│ ExternalId      │            │ Name            │
│ Title           │            │ Keywords        │
│ Company         │            │ MinPrice        │
│ Price           │            │ MaxPrice        │
│ Url             │            │ City            │
│ City            │            │ EmailsToNotify  │
│ FirstSeenAt     │            │ IsActive        │
│ CreatedAtOnSite │            │ OnlyNewListings │
└────────┬────────┘            │ EnableScheduled │
         │                     │ EmailInterval   │
         │                     │ NextEmailSendAt │
         │                     │ CreatedAt       │
         │                     └────────┬────────┘
         │                              │
         │              ┌───────────────┘
         │              │
         │   N:1        │  N:1
         ▼              ▼
┌─────────────────────────────────────┐
│        NotificationLogs             │
├─────────────────────────────────────┤
│ Id (PK)                             │
│ RuleId (FK)?    ──────────────────►│ AlertRules
│ ListingId (FK)? ──────────────────►│ Listings
│ ToEmail                             │
│ Status                              │
│ ErrorMessage                        │
│ SentAt                              │
└─────────────────────────────────────┘
```

### 4.2 İndeksler

```sql
-- Performans için önemli indeksler
CREATE INDEX IX_Listings_SiteId ON Listings(SiteId);
CREATE INDEX IX_Listings_ExternalId ON Listings(SiteId, ExternalId);
CREATE INDEX IX_Listings_FirstSeenAt ON Listings(FirstSeenAt DESC);
CREATE INDEX IX_AlertRules_SiteId ON AlertRules(SiteId);
CREATE INDEX IX_AlertRules_IsActive ON AlertRules(IsActive);
CREATE INDEX IX_NotificationLogs_SentAt ON NotificationLogs(SentAt DESC);
CREATE UNIQUE INDEX IX_AppSettings_Key ON AppSettings(Key);
```

### 4.3 Cascade Delete Kuralları

| Parent | Child | Aksiyon |
|--------|-------|---------|
| Sites | Listings | CASCADE |
| Sites | SiteParserConfig | CASCADE |
| Sites | AlertRules | SET NULL |
| AlertRules | NotificationLogs | SET NULL |
| Listings | NotificationLogs | SET NULL |

---

## 5. UI/UX Mimarisi

### 5.1 MVVM Pattern

```
┌─────────────────────────────────────────────────────────────┐
│                          View                                │
│                    (MainWindow.axaml)                       │
├─────────────────────────────────────────────────────────────┤
│  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐         │
│  │  TabItem    │  │  TabItem    │  │  TabItem    │   ...   │
│  │  Dashboard  │  │  Siteler    │  │  Kurallar   │         │
│  └──────┬──────┘  └──────┬──────┘  └──────┬──────┘         │
│         │                │                │                  │
│         └────────────────┼────────────────┘                  │
│                          │                                   │
│                          │ Data Binding                      │
│                          ▼                                   │
├─────────────────────────────────────────────────────────────┤
│                       ViewModel                              │
│                 (MainWindowViewModel)                        │
├─────────────────────────────────────────────────────────────┤
│  Observable Properties:                                     │
│  ┌────────────────┐  ┌────────────────┐                     │
│  │ Sites          │  │ AlertRules     │                     │
│  │ Listings       │  │ NotificationLog│                     │
│  │ IsDarkTheme    │  │ StatusMessage  │                     │
│  └────────────────┘  └────────────────┘                     │
│                                                              │
│  Commands:                                                   │
│  ┌────────────────┐  ┌────────────────┐                     │
│  │ AddSiteCommand │  │ EditRuleCommand│                     │
│  │ DeleteCommand  │  │ ScrapeSiteCmd  │                     │
│  └────────────────┘  └────────────────┘                     │
│                          │                                   │
│                          │ Service Calls                     │
│                          ▼                                   │
├─────────────────────────────────────────────────────────────┤
│                        Model                                 │
│                   (Domain Entities)                          │
├─────────────────────────────────────────────────────────────┤
│  ┌────────┐  ┌────────┐  ┌────────┐  ┌────────┐            │
│  │  Site  │  │Listing │  │AlertRule│ │AppSett.│            │
│  └────────┘  └────────┘  └────────┘  └────────┘            │
└─────────────────────────────────────────────────────────────┘
```

### 5.2 Theme System

```csharp
// Dark Theme
ThemeBg:           #0F172A
ThemeCardBg:       #1E293B
ThemeText:         #F1F5F9
ThemeTextSecondary:#94A3B8
ThemeBorder:       #334155
ThemeAccent:       #3B82F6

// Light Theme
ThemeBg:           #F1F5F9
ThemeCardBg:       #FFFFFF
ThemeText:         #1E293B
ThemeTextSecondary:#64748B
ThemeBorder:       #E2E8F0
ThemeAccent:       #3B82F6
```

### 5.3 Tab Yapısı

```
┌─────────────────────────────────────────────────────────────┐
│ Header: Logo + Başlat/Durdur + Settings                     │
├─────────────────────────────────────────────────────────────┤
│ Tab Bar:                                                    │
│ ┌─────────┬─────────┬─────────┬─────────┬─────────┬───────┐│
│ │Dashboard│ Siteler │ Kurallar│ İlanlar │ Ayarlar │ Loglar││
│ └─────────┴─────────┴─────────┴─────────┴─────────┴───────┘│
├─────────────────────────────────────────────────────────────┤
│ Content Area:                                               │
│ ┌─────────────────────────────────────────────────────────┐│
│ │                                                         ││
│ │           Tab-specific content here                     ││
│ │                                                         ││
│ └─────────────────────────────────────────────────────────┘│
└─────────────────────────────────────────────────────────────┘
```

---

## 6. Akış Diyagramları

### 6.1 Scraping Akışı

```
┌─────────────┐
│   Başlat    │
│   Butonu    │
└──────┬──────┘
       │
       ▼
┌─────────────────────┐
│ ScraperScheduler    │
│ Start()             │
└──────┬──────────────┘
       │
       ▼
┌─────────────────────┐
│ GetActiveSites()    │
└──────┬──────────────┘
       │
       ▼
┌─────────────────────┐     ┌─────────────────┐
│ For Each Site       │────►│ SiteType?       │
└─────────────────────┘     └────────┬────────┘
                                     │
                    ┌────────────────┴────────────────┐
                    │                                 │
                    ▼                                 ▼
           ┌─────────────────┐              ┌─────────────────┐
           │ AutoSupported   │              │ Manual          │
           │ ModernScraper   │              │ ManualScraper   │
           └────────┬────────┘              └────────┬────────┘
                    │                                 │
                    └─────────────┬───────────────────┘
                                  │
                                  ▼
                    ┌─────────────────────┐
                    │ ListingDiffService  │
                    │ ProcessNewListings  │
                    └──────────┬──────────┘
                               │
                               ▼
                    ┌─────────────────────┐
                    │ AlertRuleService    │
                    │ GetActiveRules()    │
                    └──────────┬──────────┘
                               │
                               ▼
                    ┌─────────────────────┐
                    │ DoesListingMatch?   │
                    │ (For each rule)     │
                    └──────────┬──────────┘
                               │
                        ┌──────┴──────┐
                        │             │
                        ▼             ▼
                   ┌─────────┐   ┌─────────┐
                   │ Match   │   │No Match │
                   └────┬────┘   └─────────┘
                        │
                        ▼
                   ┌─────────────────────┐
                   │ NotificationService │
                   │ SendEmail           │
                   └──────────┬──────────┘
                              │
                              ▼
                   ┌─────────────────────┐
                   │ NotificationLog     │
                   │ Save to DB          │
                   └─────────────────────┘
```

### 6.2 Kural Eşleştirme Algoritması

```
┌─────────────────────┐
│ DoesListingMatch    │
│ (Listing, Rule)     │
└──────────┬──────────┘
           │
           ▼
┌─────────────────────┐     No
│ Rule.SiteId?        │────────►┌─────────┐
│ Listing.SiteId ==   │         │ Return  │
│ Rule.SiteId         │         │ False   │
└──────────┬──────────┘         └─────────┘
           │ Yes/Null
           ▼
┌─────────────────────┐     No
│ Keywords match?     │────────►┌─────────┐
│ Regex word boundary │         │ Return  │
│ \b{keyword}\b       │         │ False   │
└──────────┬──────────┘         └─────────┘
           │ Yes/Empty
           ▼
┌─────────────────────┐     No
│ City contains?      │────────►┌─────────┐
│ Case insensitive    │         │ Return  │
└──────────┬──────────┘         │ False   │
           │ Yes/Empty          └─────────┘
           ▼
┌─────────────────────┐     No
│ MinPrice <=         │────────►┌─────────┐
│ Listing.Price       │         │ Return  │
└──────────┬──────────┘         │ False   │
           │ Yes/Null           └─────────┘
           ▼
┌─────────────────────┐     No
│ MaxPrice >=         │────────►┌─────────┐
│ Listing.Price       │         │ Return  │
└──────────┬──────────┘         │ False   │
           │ Yes/Null           └─────────┘
           ▼
┌─────────────────────┐
│ Return True         │
│ ✅ Match!           │
└─────────────────────┘
```

---

## 7. Tasarım Kararları

### 7.1 Neden SQLite?

| Alternatif | Karar | Neden |
|------------|-------|-------|
| PostgreSQL | ❌ | Kurulum gerektiriyor |
| MySQL | ❌ | Ağır, masaüstü için uygun değil |
| SQL Server | ❌ | Windows-only, lisans |
| **SQLite** | ✅ | Portable, zero-config, yeterli |

### 7.2 Neden Avalonia?

| Alternatif | Karar | Neden |
|------------|-------|-------|
| WPF | ❌ | Windows-only |
| WinForms | ❌ | Eski, Windows-only |
| MAUI | ❌ | Mobile odaklı, karmaşık |
| **Avalonia** | ✅ | Cross-platform, modern, XAML |

### 7.3 Neden Adapter Pattern?

```
❌ Monolitik Scraper
├─ Tüm site mantığı tek sınıfta
├─ Yeni site = mevcut kodu değiştir
└─ Test edilmesi zor

✅ Adapter Pattern
├─ Her site kendi adapter'ında
├─ Yeni site = yeni adapter ekle
├─ Open/Closed principle
└─ Bağımsız test edilebilir
```

### 7.4 Neden Manual vs AutoSupported?

```
AutoSupported Siteler:
├─ Karmaşık yapı (API, JS render)
├─ Özel parsing mantığı gerekli
├─ Adapter yazılması zorunlu
└─ Örnek: Youthall (REST API)

Manual Siteler:
├─ Basit HTML yapısı
├─ XPath/CSS ile parse edilebilir
├─ Kullanıcı konfigüre edebilir
└─ Örnek: Eleman.net
```

---

## 8. Performans Optimizasyonları

### 8.1 HTTP İstekleri

```csharp
// Connection pooling
services.AddSingleton<HttpClient>();

// User-Agent header (403 engeli için)
httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
    "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
```

### 8.2 Veritabanı

```csharp
// Async tüm DB işlemleri
await context.Listings
    .Where(l => l.SiteId == siteId)
    .OrderByDescending(l => l.FirstSeenAt)
    .Take(100)
    .ToListAsync();

// Unique constraint duplicate kontrolü yerine
CREATE UNIQUE INDEX IX_Listings_SiteId_ExternalId 
ON Listings(SiteId, ExternalId);
```

### 8.3 UI Thread

```csharp
// Heavy operations background'da
await Task.Run(async () =>
{
    var listings = await _scraper.FetchListingsAsync(site);
    
    // UI update main thread'de
    await Dispatcher.UIThread.InvokeAsync(() =>
    {
        Listings.Clear();
        foreach (var l in listings) Listings.Add(l);
    });
});
```

### 8.4 Memory

```csharp
// IDisposable pattern
public class ModernScrapingService : ISiteScraper, IDisposable
{
    public void Dispose()
    {
        _youthallAdapter?.Dispose();
        _ilanburdaAdapter?.Dispose();
        _microfonAdapter?.Dispose();
    }
}
```

---

<div align="center">

**Mimari sorular için [GitHub Issues](https://github.com/meeertysl/ilantakip-ntpproject/issues) kullanın 🏗️**

</div>
