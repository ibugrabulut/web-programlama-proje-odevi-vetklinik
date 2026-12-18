# VetKlinik — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | B231200033 |
| **Ad Soyad** | İbrahim Buğra Bulut |
| **Ders Grubu** | Baran Kaynak |
| **GitHub** | https://github.com/ibugrabulut/web-programlama-proje-odevi-vetklinik |

Web Programlama dersi (2026-2027 Güz) proje ödevi.

---

## İçindekiler

1. [Projenin Tanıtımı](#1-projenin-tanıtımı)
2. [Kullanılan Teknolojiler](#2-kullanılan-teknolojiler)
3. [Kurulum ve Çalıştırma](#3-kurulum-ve-çalıştırma)
4. [Mimari](#4-mimari)
5. [Veritabanı Modeli (ER Diyagramı)](#5-veritabanı-modeli-er-diyagramı)
6. [Roller ve Yetkilendirme](#6-roller-ve-yetkilendirme)
7. [Randevu Kuralları](#7-randevu-kuralları)
8. [Ekran Görüntüleri](#8-ekran-görüntüleri)
9. [REST API](#9-rest-api)
10. [MCP Sunucusu (Yapay Zekâ Entegrasyonu)](#10-mcp-sunucusu-yapay-zekâ-entegrasyonu)
11. [Testler](#11-testler)
12. [İsterlerin Karşılanması](#12-isterlerin-karşılanması)

---

## 1. Projenin Tanıtımı

VetKlinik; bir veteriner kliniğinin sunduğu hizmetleri, veteriner hekimleri ve onların müsaitlik
saatlerini, evcil hayvanların aşı ve muayene geçmişini ve hayvan sahiplerinin randevularını yöneten
bir ASP.NET Core MVC uygulamasıdır.

- **Hayvan sahibi (Üye):** Üye olur, birden fazla evcil hayvan kaydeder (tür, ırk, doğum tarihi, kilo,
  isteğe bağlı fotoğraf), aşı kayıtlarını tutar, uygun saatleri görerek randevu alır ve muayene notlarını görür.
- **Veteriner:** Kendisine gelen randevuları onaylar veya reddeder, muayeneyi tamamlar ve muayene notu girer.
- **Admin:** Klinik bilgilerini ve çalışma saatlerini, hizmetleri (süre ve ücret), veterinerleri (uzmanlık,
  verdiği hizmetler, müsaitlik saatleri) yönetir, tüm randevuları onaylar veya reddeder ve ciro raporunu görür.
- **Yapay zekâ asistanı:** Uygulama bir **MCP sunucusu** içerir. Hayvan sahibi, Claude Desktop veya VS Code
  gibi bir asistana *“Pamuk'un bir sonraki aşısı ne zaman?”* diye sorduğunda asistan cevabı doğrudan bu
  uygulamadan alır. Asistan uygun saatleri sorgulayabilir ve randevu talebi de oluşturabilir.

Uygulama tek bir klinik üzerinde çalışır. İster dosyası buna izin vermektedir.

## 2. Kullanılan Teknolojiler

| Katman | Teknoloji |
|---|---|
| Web çatısı | ASP.NET Core MVC (.NET 10 LTS), C# |
| Veritabanı | SQLite, Entity Framework Core 10 (Code First + Migration), LINQ |
| Kimlik / Yetki | ASP.NET Core Identity (rol bazlı) |
| Yapay zekâ | ModelContextProtocol.AspNetCore (resmî MCP C# SDK) |
| Arayüz | Bootstrap 5, HTML5, CSS3, JavaScript, jQuery, jQuery Validation (Unobtrusive) |
| Test | xUnit, WebApplicationFactory (entegrasyon), Playwright (uçtan uca tarayıcı kontrolü) |

## 3. Kurulum ve Çalıştırma

Gereksinim: [.NET 10 SDK](https://dotnet.microsoft.com/download)

```bash
git clone https://github.com/ibugrabulut/web-programlama-proje-odevi-vetklinik.git
cd web-programlama-proje-odevi-vetklinik/src/VetKlinik.Web
dotnet run
```

Uygulama ilk açılışta veritabanını migration'larla oluşturur (`vetklinik.db`) ve örnek verileri ekler.
Bağlantı dizesinde parola yoktur; depoda parola veya API anahtarı bulunmaz.

**Hazır hesaplar**

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | `B231200033@sakarya.edu.tr` | `sau` |
| Veteriner | `vet1@vetklinik.com` (Dr. Ayşe Yılmaz) | `vet1` |
| Veteriner | `vet2@vetklinik.com` (Dr. Mehmet Kaya) | `vet2` |
| Üye | `uye@vetklinik.com` (Ali Demir; hayvanları Pamuk ve Karabaş) | `uye` |

Testleri çalıştırmak için:

```bash
dotnet test
```

## 4. Mimari

```
src/VetKlinik.Web/
├── Models/          Varlıklar (Klinik, Hizmet, Veteriner, Musaitlik, EvcilHayvan, AsiKaydi, Randevu ...)
├── Data/            AppDbContext, SeedData, Migrations
├── Services/        ★ İş kuralları (RandevuService, EvcilHayvanService, AsiService, RaporService ...)
├── Controllers/     MVC controller'ları (sayfalar)
├── Controllers/Api/ REST API controller'ları
├── Dtos/            API'nin döndürdüğü DTO'lar
├── Mcp/             MCP araçları ve MCP anahtar doğrulaması
├── ViewModels/      Form modelleri
└── Views/           Razor görünümleri (Bootstrap 5)
tests/VetKlinik.Tests/  xUnit testleri
```

**İş kuralları tek yerde yazılır.** MVC sayfaları, REST API ve MCP araçları aynı servis katmanını
çağırır. Örneğin randevu oluşturmanın üç yolu da `RandevuService.OlusturAsync(...)` metodunu kullanır.
Çakışma kontrolü, müsaitlik kontrolü ve sahiplik kontrolü yalnızca bu metotta yazılıdır.

```mermaid
flowchart LR
    T[Tarayıcı<br/>MVC + jQuery] --> C[MVC Controller'ları]
    T -- AJAX --> A[REST API<br/>/api/...]
    AI[Yapay zekâ asistanı<br/>Claude / VS Code] -- MCP --> M[MCP Araçları<br/>/mcp]
    C --> S[Servis Katmanı<br/>RandevuService, EvcilHayvanService,<br/>AsiService, RaporService ...]
    A --> S
    M --> S
    S --> DB[(SQLite<br/>EF Core)]
```

## 5. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    AspNetUsers ||--o{ EvcilHayvan : "sahibidir"
    AspNetUsers |o--o| Veteriner : "giriş hesabı"
    AspNetUsers ||--o| McpAnahtar : "MCP anahtarı"
    Veteriner ||--o{ VeterinerHizmet : ""
    Hizmet ||--o{ VeterinerHizmet : ""
    Veteriner ||--o{ Musaitlik : "çalışma saatleri"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : ""
    Hizmet ||--o{ Randevu : ""
    Veteriner ||--o{ Randevu : ""

    AspNetUsers {
        string Id PK
        string Email
        string AdSoyad
        string PhoneNumber
    }
    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string Uzmanlik
        string Telefon
        string UserId FK
    }
    VeterinerHizmet {
        int VeterinerId PK,FK
        int HizmetId PK,FK
    }
    Musaitlik {
        int Id PK
        int VeterinerId FK
        int Gun "DayOfWeek"
        time Baslangic
        time Bitis
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime Baslangic
        int SureDakika
        decimal Ucret
        int Durum "Bekliyor/Onaylandi/Reddedildi/Tamamlandi/Iptal"
        string MuayeneNotu
        datetime OlusturmaTarihi
    }
    McpAnahtar {
        int Id PK
        string UserId FK
        string AnahtarHash "SHA-256"
        datetime Olusturma
    }
```

Tablolar hakkında notlar:

- **Veteriner ↔ Hizmet** arasında çoka-çok ilişki vardır (`VeterinerHizmet`). Bir hekim yalnızca
  verebildiği hizmetler için randevu alabilir.
- **Randevu**, alındığı andaki hizmet **süresini ve ücretini kopyalar**. Böylece admin hizmet ücretini
  sonradan değiştirse bile geçmiş randevuların ücreti ve ciro raporu değişmez.
- Randevuların yabancı anahtarları `Restrict` ile tanımlıdır, böylece geçmiş kayıtlar yanlışlıkla silinmez.
  Örneğin randevusu olan bir hizmet silinemez.
- `McpAnahtar` tablosunda anahtarın kendisi değil, **SHA-256 hash'i** saklanır.

## 6. Roller ve Yetkilendirme

Sistemde üç rol vardır: **Admin**, **Veteriner** ve **Uye**. Kayıt sayfasından üye olan herkes `Uye` rolünü alır.
Admin, veteriner eklerken o veteriner için `Veteriner` rolünde bir giriş hesabı da açabilir.

| Sayfa / İşlem | Admin | Veteriner | Üye |
|---|:-:|:-:|:-:|
| Hizmet, veteriner, müsaitlik ve klinik CRUD | ✔ | | |
| Tüm randevular, onay/red, ciro raporu | ✔ | | |
| Kendi randevularını onay/red, tamamlama, muayene notu | | ✔ | |
| Tüm hastaların kaydını görme, aşı kaydı girme | ✔ | ✔ | |
| Kendi hayvanları ve aşı kayıtları (CRUD), randevu alma ve iptal | | | ✔ |

**Adres çubuğunda id değiştirme koruması:** Üyeye ait her sorgu, giriş yapan kullanıcının Id'si ile
filtrelenir. Örneğin `EvcilHayvanService.GetirAsync(id, kullaniciId, ...)` sorgusu
`e.Id == id && e.SahipId == kullaniciId` koşulunu kullanır. Bir üye `/EvcilHayvan/Detay/5` veya
`/Randevu/Detay/7` adresinde başka birinin kaydını açmaya çalışırsa **404 Bulunamadı** sayfasını görür.
REST API'de de aynı servis kullanıldığı için cevap 404'tür. MCP araçları ise yalnızca anahtar sahibinin
verisine erişir. Veteriner de yalnızca kendi randevularını onaylayabilir; başka bir veterinerin
randevusunu onaylamaya çalışırsa "Bu işlem için yetkiniz yok." uyarısını alır.

**Doğrulama (validation)** hem istemci hem sunucu tarafında yapılır:
- İstemci tarafında DataAnnotations kuralları jQuery Validation Unobtrusive ile tarayıcıda çalışır.
- Sunucu tarafında `ModelState` ile birlikte `IValidatableObject` kullanılır (ör. bitiş saati başlangıçtan
  sonra olmalı, sonraki doz tarihi yapıldığı tarihten sonra olmalı). Servis kuralları da sunucuda kontrol edilir.

## 7. Randevu Kuralları

Randevu kuralları `Services/RandevuService.cs` dosyasındadır. Bir randevu ancak şu koşulların hepsi
sağlanırsa oluşturulur:

1. Seçilen evcil hayvan, randevuyu alan kullanıcıya ait olmalıdır.
2. Randevu zamanı geçmişte olamaz.
3. Veteriner seçilen hizmeti verebiliyor olmalıdır.
4. **Hizmet süresi dahil** `[başlangıç, başlangıç + süre)` aralığı, veterinerin o günkü müsaitlik
   aralıklarından birinin içinde kalmalıdır. Örneğin müsaitlik 12:00'de bitiyorsa, 90 dakikalık bir
   kısırlaştırma 11:00'de başlayamaz.
5. Randevu kliniğin çalışma saatleri içinde olmalıdır.
6. Aynı veterinerin başka bir randevusuyla **çakışmamalıdır**. İki aralık `A.başlangıç < B.bitiş && B.başlangıç < A.bitiş`
   koşulu sağlandığında çakışır. Reddedilen ve iptal edilen randevular saati meşgul etmez.

Bu koşullardan biri sağlanmazsa kullanıcı nedenini açıklayan bir mesaj görür. Örneğin:
*“Seçilen saat başka bir randevuyla çakışıyor (10:00-10:30).”*

**Durum akışı:**

```mermaid
stateDiagram-v2
    [*] --> Bekliyor : Üye randevu alır
    Bekliyor --> Onaylandi : Admin / ilgili veteriner onaylar
    Bekliyor --> Reddedildi : Admin / ilgili veteriner reddeder
    Bekliyor --> Iptal : Üye iptal eder
    Onaylandi --> Tamamlandi : Muayene yapıldı
    Onaylandi --> Iptal : Üye iptal eder
    Tamamlandi --> Tamamlandi : Veteriner muayene notu girer
```

Randevu formunda hizmet ve tarih seçildiğinde **jQuery** ile `/api/randevular/uygun-saatler` ucu
çağrılır ve boş saatler buton olarak listelenir. Kullanıcı saati elle de girebilir; uygun değilse
sunucu uyarı verir.

## 8. Ekran Görüntüleri

| | |
|---|---|
| **Ana sayfa** ![](docs/img/01-ana-sayfa.jpg) | **Üye ol: istemci tarafı validation** ![](docs/img/02-kayit-validation.jpg) |
| **Hayvanlarım** ![](docs/img/03-hayvanlarim.jpg) | **Aşı takvimi ve muayene geçmişi** ![](docs/img/04-asi-takvimi.jpg) |
| **Randevu al: uygun saatler (jQuery + API)** ![](docs/img/05-randevu-al.jpg) | **Çakışma uyarısı** ![](docs/img/06-cakisma-uyarisi.jpg) |
| **Başkasının kaydı: 404** ![](docs/img/07-yetkisiz-404.jpg) | **Veteriner paneli** ![](docs/img/08-veteriner-panel.jpg) |
| **Muayene notu** ![](docs/img/09-muayene-notu.jpg) | **Admin paneli** ![](docs/img/10-admin-panel.jpg) |
| **Veteriner yönetimi** ![](docs/img/11-veteriner-yonetimi.jpg) | **Müsaitlik saatleri** ![](docs/img/12-musaitlik.jpg) |
| **Hizmet yönetimi** ![](docs/img/13-hizmet-yonetimi.jpg) | **Ciro raporu** ![](docs/img/14-ciro-raporu.jpg) |
| **REST API cevabı** ![](docs/img/15-api-veterinerler.jpg) | **Profil: MCP anahtarı** ![](docs/img/16-profil-mcp-anahtar.jpg) |

## 9. REST API

Tüm uçlar `[ApiController]` ile yazılmıştır. Entity yerine **DTO** döndürürler (`Dtos/ApiDtos.cs`) ve
uygun HTTP durum kodunu kullanırlar: 200, 201, 400, 401, 403 veya 404. Filtreleme LINQ sorgularıyla yapılır.
Kimlik isteyen uçlar oturum çerezi (cookie) ile çalışır. Giriş yapılmamışsa API, giriş sayfasına
yönlendirmek yerine **401** döner; yetki yoksa **403** döner.

| Metot | Uç | Açıklama | Yetki | Kodlar |
|---|---|---|---|---|
| GET | `/api/hizmetler` | Tüm hizmetler | Herkes | 200 |
| GET | `/api/veterinerler?uzmanlik=&hizmetId=` | Veterinerleri listeler; uzmanlık ve hizmete göre filtreler | Herkes | 200 |
| GET | `/api/veterinerler/uygun?hizmetId=&tarih=` | Belirli bir tarihte, seçilen hizmet için boş saati olan hekimler | Herkes | 200, 400, 404 |
| GET | `/api/randevular/uygun-saatler?hizmetId=&tarih=&veterinerId=` | O gün boş olan hekim ve saatler | Herkes | 200, 400, 404 |
| GET | `/api/hayvanlar/{id}/asilar` | Aşı geçmişi, yaklaşan ve tarihi geçmiş dozlar | Sahip / Veteriner / Admin | 200, 401, 404 |
| GET | `/api/randevular` | Giriş yapan üyenin randevuları | Üye | 200, 401 |
| GET | `/api/randevular/{id}` | Üyenin tek randevusu | Üye | 200, 404 |
| POST | `/api/randevular` | “Bekliyor” durumunda randevu oluşturur | Üye | 201, 400, 401 |
| GET | `/api/raporlar/hizmet-ciro?baslangic=&bitis=` | Hizmet türüne göre randevu sayısı ve ciro | Admin | 200, 400, 403 |

**Örnek LINQ sorgusu** (`Services/RaporService.cs`, hizmet bazında ciro):

```csharp
var satirlar = await _db.Randevular
    .Where(r => r.Durum == RandevuDurum.Onaylandi || r.Durum == RandevuDurum.Tamamlandi)
    .Where(r => r.Baslangic >= bas && r.Baslangic < son)
    .Select(r => new { r.HizmetId, HizmetAd = r.Hizmet!.Ad, r.Ucret })
    .ToListAsync();

return satirlar
    .GroupBy(r => new { r.HizmetId, r.HizmetAd })
    .Select(g => new HizmetCiro(g.Key.HizmetId, g.Key.HizmetAd, g.Count(), g.Sum(x => x.Ucret)))
    .OrderByDescending(x => x.Ciro)
    .ToList();
```

### Örnek istek ve cevaplar

**Uzmanlığa göre veteriner filtreleme**

```http
GET /api/veterinerler?uzmanlik=Cerrahi
```
```json
HTTP/1.1 200 OK
[
  {
    "id": 2,
    "adSoyad": "Dr. Mehmet Kaya",
    "uzmanlik": "Cerrahi",
    "hizmetler": ["Muayene", "Kısırlaştırma", "Tıraş ve Bakım"]
  }
]
```

**Belirli bir tarihte, seçilen hizmet için uygun hekimler**

```http
GET /api/veterinerler/uygun?hizmetId=3&tarih=2026-12-19
```
```json
HTTP/1.1 200 OK
[
  { "id": 2, "adSoyad": "Dr. Mehmet Kaya", "uzmanlik": "Cerrahi", "bosSaatSayisi": 27, "ilkBosSaat": "09:00" }
]
```

**Bir evcil hayvanın aşı geçmişi ve yaklaşan aşıları**

```http
GET /api/hayvanlar/1/asilar
Cookie: .AspNetCore.Identity.Application=...
```
```json
HTTP/1.1 200 OK
{
  "hayvanId": 1,
  "hayvanAdi": "Pamuk",
  "gecmis": [
    { "id": 2, "asiAdi": "Kuduz", "yapildigiTarih": "2026-06-15", "sonrakiDozTarihi": "2027-06-15" },
    { "id": 1, "asiAdi": "Karma Aşı", "yapildigiTarih": "2026-01-15", "sonrakiDozTarihi": "2027-01-04" }
  ],
  "yaklasan": [
    { "id": 1, "asiAdi": "Karma Aşı", "yapildigiTarih": "2026-01-15", "sonrakiDozTarihi": "2027-01-04" },
    { "id": 2, "asiAdi": "Kuduz", "yapildigiTarih": "2026-06-15", "sonrakiDozTarihi": "2027-06-15" }
  ],
  "geciken": []
}
```

Başka bir üyenin hayvanı istenirse cevap `404 {"hata":"Evcil hayvan bulunamadı."}` olur. Giriş
yapılmamışsa `401` döner.

**Randevu oluşturma ve çakışma**

```http
POST /api/randevular
Content-Type: application/json

{ "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 1, "baslangic": "2026-12-19T11:00:00" }
```
```json
HTTP/1.1 201 Created
Location: http://localhost:5080/api/randevular/5

{ "id": 5, "evcilHayvan": "Pamuk", "hizmet": "Muayene", "veteriner": "Dr. Ayşe Yılmaz",
  "baslangic": "2026-12-19T11:00:00", "bitis": "2026-12-19T11:30:00",
  "sureDakika": 30, "ucret": 500.0, "durum": "Bekliyor", "muayeneNotu": null }
```

Aynı veteriner için 11:15'e ikinci bir randevu istenirse:

```json
HTTP/1.1 400 Bad Request
{ "hata": "Seçilen saat başka bir randevuyla çakışıyor (11:00-11:30)." }
```

## 10. MCP Sunucusu (Yapay Zekâ Entegrasyonu)

Uygulama, resmî `ModelContextProtocol.AspNetCore` paketiyle **`/mcp`** adresinde bir MCP sunucusu
(Streamable HTTP) yayınlar. Araçlar `Mcp/VetKlinikTools.cs` dosyasındadır ve iş kuralları için
MVC ile API'nin kullandığı servisleri çağırır.

| Araç | Parametreler | Açıklama |
|---|---|---|
| `hayvanlarim` | — | Kullanıcının evcil hayvanlarını ve hizmet listesini (Id'leriyle) döner |
| `uygun_saatler` | `hizmetId`, `tarih` | O gün boş olan hekim ve saatleri listeler |
| `asi_takvimi` | `hayvanAdi` | Evcil hayvanın geçmiş, yaklaşan ve tarihi geçmiş aşılarını döner |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarihSaat` | **Veri yazar:** “Bekliyor” durumunda randevu oluşturur; çakışma varsa nedenini açıklar |

**Yetkilendirme:** `/mcp` ucu `RequireAuthorization("Mcp")` ile korunur. Kullanıcı **Profilim**
sayfasından kişisel bir anahtar (`vk_...`) üretir. Anahtar yalnızca bir kez gösterilir ve veritabanında
hash'i saklanır. MCP istemcisi her istekte `Authorization: Bearer vk_...` başlığını gönderir.
`McpAnahtarAuthHandler` bu anahtarı doğrular ve isteği anahtarın sahibi adına çalıştırır. Bu sayede
araçlar yalnızca o kullanıcının verisini döndürür. Anahtar yoksa veya yanlışsa cevap **401** olur.

**İstemci yapılandırması** (anahtar Profilim sayfasından alınır):

VS Code, `.vscode/mcp.json`:
```json
{
  "servers": {
    "vetklinik": {
      "type": "http",
      "url": "http://localhost:5080/mcp",
      "headers": { "Authorization": "Bearer vk_ANAHTARINIZ" }
    }
  }
}
```

Claude Desktop, `claude_desktop_config.json`:
```json
{
  "mcpServers": {
    "vetklinik": {
      "command": "npx",
      "args": ["mcp-remote", "http://localhost:5080/mcp", "--allow-http",
               "--header", "Authorization:Bearer vk_ANAHTARINIZ"]
    }
  }
}
```

MCP Inspector ile test: `npx @modelcontextprotocol/inspector` → *Add Servers → Add manually*,
transport `streamable-http`, URL `http://localhost:5080/mcp`, *Settings → Custom Headers* bölümünde
`Authorization: Bearer vk_...`.

**MCP Inspector'dan `asi_takvimi("Pamuk")` çağrısı**

![MCP Inspector asi_takvimi](docs/img/17-mcp-inspector-asi-takvimi.jpg)

**MCP Inspector'dan `randevu_olustur` çağrısı (veri yazan araç)**

![MCP Inspector randevu_olustur](docs/img/18-mcp-inspector-randevu-olustur.jpg)

## 11. Testler

`tests/VetKlinik.Tests` projesinde **49 test** vardır. Hepsi `dotnet test` ile çalışır.

- **RandevuServiceTests:** Çakışma (uzun hizmetin sonraki randevuyu kapsaması dahil), bitişik saatler,
  müsaitliği taşan süre, reddedilen randevunun saati boşaltması, geçmiş tarih, pazar günü, hizmeti
  vermeyen veteriner, başkasının hayvanı, uygun saat listesi, başka veterinerin onay denemesi, durum
  akışı ve muayene notu.
- **SahiplikTests:** Başka sahibin hayvanını görme ve silme engeli, aşı takviminin geçmiş, yaklaşan ve
  geciken olarak ayrılması.
- **RaporTests:** Reddedilen ve bekleyen randevuların ciroya katılmaması, ciroya göre sıralama ve tarih filtresi.
- **ApiTests:** DTO dönüşü, filtreler, 200, 201, 400, 401, 403 ve 404 kodları.
- **McpTests:** Anahtarsız veya yanlış anahtarla 401, anahtarın hash'lenmesi ve yenilenmesi, araç listesi,
  `asi_takvimi`, başkasının hayvanı, `randevu_olustur` ile çakışma nedeni, `uygun_saatler`.

Ayrıca `scripts/e2e-kontrol.js` (Playwright) betiği, uygulama çalışırken tarayıcıda uçtan uca akışı
kontrol eder: randevu alma, çakışma uyarısı, istemci doğrulaması, 404, veteriner onayı ve notu, admin işlemleri.

## 12. İsterlerin Karşılanması

| İster | Nerede |
|---|---|
| Klinik çalışma saatleri, hizmetlerin süre ve ücretleri | `KlinikController`, `HizmetController` |
| Veteriner uzmanlık alanları, verdiği hizmetler, müsaitlik saatleri | `VeterinerController` (Detay sayfasında müsaitlik) |
| Üyelik, birden fazla evcil hayvan, tür/ırk/doğum tarihi/kilo, fotoğraf | `AccountController`, `EvcilHayvanController` |
| Aşı kayıtları (ad, tarih, sonraki doz) | `AsiController`, `AsiService` |
| Tamamlanan randevuya muayene notu | `VeterinerPanelController.Not` |
| Müsaitlik ve çakışma kontrolü (süre dahil), uyarı | `RandevuService` |
| Onay mekanizması (Bekliyor → Admin/veteriner onay veya red) | `AdminController`, `VeterinerPanelController` |
| REST API + LINQ + DTO + doğru durum kodları | `Controllers/Api`, `Dtos/ApiDtos.cs` |
| En az 3 araçlı, en az biri veri yazan, yetkili MCP sunucusu | `Mcp/VetKlinikTools.cs` (4 araç), `McpAnahtarAuthHandler` |
| MVC, API ve MCP'nin aynı servis katmanını kullanması | `Services/` |
| Tüm temel varlıklar için CRUD | Hizmet, Veteriner (+Müsaitlik), Evcil Hayvan, Aşı Kaydı, Randevu (oluştur/listele/iptal/durum/sil) |
| İstemci ve sunucu tarafı validation | DataAnnotations + jQuery Validation + `IValidatableObject` + servis kuralları |
| Admin paneli, kayıt sayfası, 3 rol | `AdminController`, `AccountController.Kayit`, `Roller` |
| Id değiştirerek başkasının verisine erişememe | Servislerde sahip filtresi → 404 |
