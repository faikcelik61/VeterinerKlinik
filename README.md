# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci No:** b241200054
- **Ad Soyad:** Faik Çelik
- **Ders Grubu:** 1. Öğretim A Grubu
- **GitHub:** https://github.com/faikcelik61/VeterinerKlinik

---

## 1. Proje Tanıtımı

Sakarya Üniversitesi Web Programlama dersi (2026-2027 Güz) proje ödevi.

Bu uygulama, ASP.NET Core MVC ile geliştirilmiş bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

- **Klinik:** Kliniğin adı, adresi, çalışma saatleri ve hafta sonu durumu tanımlanır. (Uygulama tek klinik üzerinde çalışır.)
- **Hizmetler:** Muayene, aşı, kısırlaştırma, diş temizliği, tıraş/bakım gibi hizmetler süre ve ücretleriyle tanımlanır.
- **Veteriner hekimler:** Uzmanlık alanları (küçük hayvan, egzotik, cerrahi, dermatoloji), verebildikleri hizmetler ve haftalık müsaitlik saatleri tanımlanır. Her hekimin "Veteriner" rolünde bir giriş hesabı vardır.
- **Hayvan sahipleri:** Üye olur, birden fazla evcil hayvan (tür, ırk, doğum tarihi, kilo, isteğe bağlı fotoğraf) ve aşı kayıtlarını (aşı adı, yapıldığı tarih, sonraki doz) tutar.
- **Randevu:** Üye; hayvanı, hizmeti ve hekimi seçerek randevu alır. Sistem hekimin müsaitliğini, kliniğin çalışma saatlerini ve **hizmet süresini dahil ederek** önceki randevularla çakışmayı kontrol eder, uygun değilse nedenini söyler. Randevu "Bekliyor" olarak oluşur; Admin veya ilgili hekim onaylar/reddeder.
- **Muayene notu:** Hekim, onaylanan randevu için teşhis/tedavi notu girer; randevu "Tamamlandı" olur.
- **REST API:** DTO döndüren, LINQ ile filtreleme yapan, doğru HTTP durum kodlarını kullanan uç noktalar.
- **MCP sunucusu:** Claude Desktop, VS Code veya MCP Inspector gibi bir yapay zekâ istemcisinin çağırabileceği 6 araç. Örneğin asistana "Pamuk'un bir sonraki aşısı ne zaman?" diye sorulduğunda cevap doğrudan bu uygulamadan gelir.

### Kullanılan Teknolojiler

| Katman | Teknoloji |
|---|---|
| Web | ASP.NET Core MVC (.NET 10 LTS), C# |
| Veri | Entity Framework Core 10 (Code First, Migration), LINQ, SQLite |
| Kimlik | ASP.NET Core Identity (rol bazlı yetkilendirme) |
| Yapay zekâ | ModelContextProtocol.AspNetCore (MCP C# SDK) |
| Arayüz | Bootstrap 5, Bootstrap Icons, HTML5, CSS3, JavaScript, jQuery, jQuery Validation |

### Mimari

```
Controllers (MVC)  ─┐
Controllers/Api    ─┼──►  Services (IRandevuService, IAsiService)  ──►  AppDbContext (EF Core)  ──►  SQLite
Mcp (MCP araçları) ─┘          ▲ iş kuralları TEK YERDE
```

Randevu uygunluk/çakışma kuralları, durum geçişleri, muayene notu ve aşı takvimi hesabı **servis katmanında** yazılmıştır.
MVC sayfaları, REST API ve MCP araçları aynı servisleri çağırır; kural bir yerde değişirse üçü birden etkilenir.

---

## 2. Kurulum ve Çalıştırma

Gereksinim: [.NET 10 SDK](https://dotnet.microsoft.com/download)

```bash
git clone https://github.com/faikcelik61/VeterinerKlinik.git
cd VeterinerKlinik/VeterinerKlinik
dotnet run
```

İlk çalıştırmada veritabanı (`veteriner.db`) migration'larla otomatik oluşturulur ve örnek veriler eklenir.
Tarayıcıda terminalde yazan adresi açın (ör. `http://localhost:5029`).

### Hazır Hesaplar

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | b241200054@sakarya.edu.tr | sau |
| Veteriner | ayse.vet@klinik.com | sau |
| Veteriner | mehmet.vet@klinik.com | sau |
| Üye (hayvan sahibi) | uye@ornek.com | sau |

> Admin e-postası `appsettings.json` → `Seed:AdminEmail` alanından gelir.

### Roller ve Yetkiler

| Rol | Yapabildikleri |
|---|---|
| **Admin** | Admin paneli; klinik bilgileri, hizmet, uzmanlık ve hekim CRUD; hekim müsaitlikleri; tüm randevuları filtreleme, onaylama/reddetme, silme; rapor API'si |
| **Veteriner** | Sadece kendi randevularını görür, onaylar/reddeder, muayene notu girer |
| **Üye** | Kendi evcil hayvanları ve aşı kayıtları için CRUD, randevu alma/iptal, MCP token üretme |

**Yetkilendirme:** Üye ve hekim sorgularının hepsinde "sahibi/hekimi giriş yapan kullanıcı mı?" şartı vardır.
Bir üye adres çubuğunda id değiştirse bile (ör. `/EvcilHayvan/Details/5`) başka bir üyenin hayvanını veya randevusunu göremez; 404 alır.

---

## 3. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    AspNetUsers ||--o{ EvcilHayvan : "sahibidir"
    AspNetUsers |o--o| Veteriner : "giriş hesabı"
    Veteriner ||--o{ Musaitlik : "çalışma aralıkları"
    Veteriner }o--o{ UzmanlikAlani : "VeterinerUzmanliklari"
    Veteriner }o--o{ Hizmet : "VeterinerHizmetleri"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Hizmet ||--o{ Randevu : ""
    Veteriner ||--o{ Randevu : ""
    Randevu ||--o| MuayeneNotu : "muayene notu"

    AspNetUsers {
        string Id PK
        string Email
        string AdSoyad
        string McpToken
    }
    Klinik {
        int Id PK
        string Ad
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
        bool HaftaSonuAcik
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
    }
    UzmanlikAlani {
        int Id PK
        string Ad
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string Unvan
        string KullaniciId FK
    }
    Musaitlik {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        DateOnly DogumTarihi
        double Kilo
        string SahipId FK
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly YapildigiTarih
        DateOnly SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        DateTime BaslangicZamani
        DateTime BitisZamani
        int SureDakika
        decimal Ucret
        int Durum
    }
    MuayeneNotu {
        int Id PK
        int RandevuId FK
        string Teshis
        string Tedavi
    }
```

- **Çoka-çok:** Veteriner–UzmanlikAlani ve Veteriner–Hizmet (EF Core ara tabloları otomatik oluşturur).
- **Bire-bir:** Randevu–MuayeneNotu.
- Randevuda süre ve ücret, randevu anındaki değerleriyle saklanır; hizmetin fiyatı sonradan değişse de eski randevular etkilenmez.
- Geçmiş randevusu olan hizmet veya hekim silinemez (`DeleteBehavior.Restrict`).

### Randevu Durumları

```
Bekliyor ──► Onaylandı ──► Tamamlandı (muayene notu girilince)
   │             │
   └──► Reddedildi ◄──┘        Bekliyor/Onaylandı ──► İptal Edildi (sahibi iptal eder)
```

### Çakışma Kuralı

Yeni randevu `[başlangıç, başlangıç + hizmet süresi)` aralığını kaplar. Aynı hekimin "Bekliyor" veya "Onaylandı" durumundaki
bir randevusu `[a, b)` ile **a < yeniBitiş ve yeniBaşlangıç < b** ise çakışma vardır. Ayrıca randevu hekimin müsaitlik aralığına
ve kliniğin çalışma saatlerine tamamen sığmalıdır. Uygun değilse kullanıcıya nedeni gösterilir (ör. *"Ayşe Yılmaz 14:00-15:00
arasında başka bir randevudadır. Seçtiğiniz saat (14:30-15:30, 60 dk) bununla çakışıyor."*).

---

## 4. Ekran Görüntüleri

| Ana sayfa | Randevu alma (boş saatler) |
|---|---|
| ![Ana sayfa](docs/anasayfa.png) | ![Randevu](docs/randevu-al.png) |

| Admin paneli | Hekim paneli |
|---|---|
| ![Admin](docs/admin-panel.png) | ![Hekim paneli](docs/hekim-paneli.png) |

---

## 5. REST API

Tüm uç noktalar entity yerine **DTO** döndürür. Hatalı istekte `400`, bulunamayan kayıtta `404`, giriş yapılmamışsa `401`,
yetkisiz rolde `403` döner. Kimlik doğrulama gerektiren uçlar, tarayıcıda giriş yapılmış oturum (cookie) ile çalışır.

| Metot | Adres | Yetki | Açıklama |
|---|---|---|---|
| GET | `/api/veterinerler?uzmanlik=cerrahi&hizmetId=3` | Herkes | Tüm hekimler (LINQ ile isteğe bağlı filtre) |
| GET | `/api/veterinerler/{id}` | Herkes | Tek hekim (yoksa 404) |
| GET | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15` | Herkes | Belirli tarihte seçilen hizmet için boş saati olan hekimler |
| GET | `/api/hizmetler?maksUcret=1000` | Herkes | Hizmetler |
| GET | `/api/evcilhayvanlar` | Üye | Kendi hayvanları |
| GET | `/api/evcilhayvanlar/{id}/asilar` | Üye | Aşı geçmişi, yaklaşan ve gecikmiş aşılar |
| GET | `/api/randevular?durum=Bekliyor` | Üye | Kendi randevuları |
| GET | `/api/randevular/{id}` | Üye | Tek randevu |
| POST | `/api/randevular` | Üye | Randevu oluşturur → `201 Created` veya `400` (çakışma nedeni) |
| GET | `/api/raporlar/hizmet-ozet?baslangic=2026-12-01&bitis=2026-12-31` | Admin | Hizmet türüne göre randevu sayısı ve ciro |

### Örnek istek / cevap

**İstek**

```http
GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-15
```

**Cevap `200 OK`**

```json
[
  {
    "veterinerId": 1,
    "veterinerAdi": "Vet. Hek. Ayşe Yılmaz",
    "bosSaatSayisi": 24,
    "saatler": ["09:00", "09:15", "09:30", "..."]
  },
  {
    "veterinerId": 2,
    "veterinerAdi": "Op. Dr. Mehmet Demir",
    "bosSaatSayisi": 29,
    "saatler": ["10:00", "10:15", "..."]
  }
]
```

**Hatalı istek `400 Bad Request`**

```http
GET /api/veterinerler/uygun?hizmetId=1
```

```json
{ "mesaj": "hizmetId ve tarih (yyyy-MM-dd) parametreleri zorunludur." }
```

**LINQ örneği (rapor):**

```csharp
var gruplar = kayitlar
    .GroupBy(r => new { r.HizmetId, r.HizmetAdi })
    .Select(g => new {
        g.Key.HizmetId,
        RandevuSayisi = g.Count(),
        TamamlananSayisi = g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
        Ciro = g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)
    });
```

---

## 6. MCP (Model Context Protocol) Sunucusu

Uygulama, `/mcp` adresinde **Streamable HTTP** taşımalı bir MCP sunucusu barındırır (resmî `ModelContextProtocol.AspNetCore` paketi).

### Araçlar

| Araç | Parametreler | Ne yapar | Tür |
|---|---|---|---|
| `hizmetleri_listele` | - | Hizmetleri id, süre ve ücretle listeler | Okuma |
| `evcil_hayvanlarim` | - | Kullanıcının hayvanlarını listeler | Okuma |
| `uygun_saatler` | `hizmetId`, `tarih` | O gün boş olan hekim ve saatleri listeler | Okuma |
| `asi_takvimi` | `hayvanAdi` | Geçmiş, yaklaşan ve gecikmiş aşıları döner | Okuma |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarih`, `saat`, `not?` | "Bekliyor" durumunda randevu oluşturur; çakışma varsa nedenini açıklar | **Yazma** |
| `randevularim` | - | Yaklaşan randevuları listeler | Okuma |

### Güvenlik

- `/mcp` ucu `McpPolitikasi` ile korunur; token'sız istek `401` alır.
- Her üye **Profilim** sayfasından kişisel bir token üretir. İstemci `Authorization: Bearer <token>` başlığını gönderir.
- `McpTokenAuthHandler` token'ı kullanıcıya çevirir; araçlar sadece o kullanıcının verisini döndürür.
- Araçlar iş kuralını kendisi yazmaz; `IRandevuService` ve `IAsiService`'i çağırır.

### MCP Inspector ile test

1. Uygulamayı çalıştırın, `uye@ornek.com / sau` ile giriş yapıp **Profilim → Token Üret** deyin.
2. Yeni bir terminalde: `npx @modelcontextprotocol/inspector`
3. **Add Server:** Transport **streamable-http**, URL `http://localhost:5029/mcp`
4. Sunucu kartında **Settings → Custom Headers:** `Authorization` = `Bearer vk_...`
5. Sunucuyu bağlayın, **Tools** sekmesinde 6 aracı görün; `asi_takvimi` aracını `hayvanAdi = Pamuk` ile çalıştırın.

### Claude Desktop ile kullanım

`claude_desktop_config.json` dosyasına:

```json
{
  "mcpServers": {
    "veteriner-klinik": {
      "command": "npx",
      "args": [
        "mcp-remote", "http://localhost:5029/mcp",
        "--header", "Authorization: Bearer vk_TOKENINIZ"
      ]
    }
  }
}
```

Sonra Claude'a *"Pamuk'un bir sonraki aşısı ne zaman?"* veya *"Yarın Pamuk için genel muayene randevusu al"* diye sorabilirsiniz.

| MCP Inspector | Araç çağrısı sonucu |
|---|---|
| ![Inspector](docs/mcp-araclar.png) | ![Araç sonucu](docs/mcp-asi-takvimi.png) |

---

## 7. Proje Yapısı

```
VeterinerKlinik/
├── Areas/Admin/          # Admin paneli (Panel, Klinik, Hizmet, Uzmanlik, Veteriner, Randevu)
├── Auth/                 # MCP token kimlik doğrulama şeması
├── Controllers/          # MVC controller'ları (Account, EvcilHayvan, AsiKaydi, Randevu, VeterinerPanel, Profil)
│   └── Api/              # REST API controller'ları
├── Data/                 # AppDbContext, DbSeeder
├── Dtos/                 # API veri transfer nesneleri
├── Helpers/              # View biçimlendirme yardımcıları
├── Mcp/                  # MCP araçları
├── Migrations/           # EF Core migration'ları
├── Models/               # Entity sınıfları
├── Services/             # İş kuralları (randevu, aşı)
├── ViewModels/           # Form modelleri
└── Views/                # Razor görünümleri
```

