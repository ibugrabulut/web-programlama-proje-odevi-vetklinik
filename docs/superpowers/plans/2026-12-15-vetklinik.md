# VetKlinik Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Veteriner kliniği randevu ve hasta takip sistemi (MVC + REST API + MCP), ödev isterlerinin tamamı.

**Architecture:** Tek ASP.NET Core MVC projesi. `Services/` iş kurallarının tek yeri; MVC controller'lar, `Controllers/Api` ve `Mcp/` araçları yalnızca servisleri çağırır. EF Core + SQLite, Identity rolleri (Admin, Veteriner, Uye).

**Tech Stack:** .NET 10, ASP.NET Core MVC, EF Core 10 Sqlite, Identity, ModelContextProtocol.AspNetCore, Bootstrap 5, jQuery (+ validation unobtrusive), xUnit.

**Spec:** `docs/superpowers/specs/2026-12-15-vetklinik-design.md`

## Global Constraints

- Hedef framework `net10.0`; veritabanı SQLite, bağlantı dizesi `Data Source=vetklinik.db` (parolasız). `*.db` git'e girmez.
- Admin: `B231200033@sakarya.edu.tr` / `sau`. Identity şifre kuralları: RequiredLength=3, digit/upper/lower/nonalnum kapalı.
- Roller tam olarak: `Admin`, `Veteriner`, `Uye`. Kayıt olan kullanıcı `Uye`.
- Randevu durumları: `Bekliyor, Onaylandi, Reddedildi, Tamamlandi, Iptal`. Yeni randevu `Bekliyor`.
- Kullanıcıya görünen metinler Türkçe. Kod tanımlayıcıları Türkçe alan adlarıyla (ör. `EvcilHayvan`, `AsiKaydi`).
- Başkasına ait kayda erişim → 404 (MVC `NotFound()`, API 404, MCP "bulunamadı" mesajı).
- Para: `decimal`; süre: `int SureDakika`; saatler: `TimeOnly`, tarihler: `DateTime`/`DateOnly`.
- Randevu slot aralığı 15 dk.
- Depoda parola/API anahtarı yok; MCP anahtarları DB'de SHA-256 hash.

## Review Focus

1. Randevu bitişi müsaitlik bitişini aşıyor (09:00-12:00 müsaitlik, 11:30'da 60 dk hizmet) → reddedilmeli. Test: Task 2 `Olustur_SureMusaitligiTasiyor_Hata`.
2. Reddedilmiş/iptal randevu aynı saati bloklamamalı. Test: Task 2 `Olustur_ReddedilenRandevuCakismaSayilmaz`.
3. Üye başka üyenin hayvanı için randevu/aşı/rapor isteyemez (servis düzeyinde). Test: Task 3 `Getir_BaskaSahip_Null`, Task 2 `Olustur_BaskaninHayvani_Hata`.
4. Veteriner başka veterinerin randevusunu onaylayamaz. Test: Task 2 `Onayla_BaskaVeteriner_Hata`.
5. MCP anahtarsız/yanlış anahtarla çağrı 401. Test: Task 8 `Mcp_AnahtarsizIstek_401`.

---

## File Structure

```
VetKlinik/
  README.md  .gitignore  VetKlinik.slnx
  src/VetKlinik.Web/
    Program.cs  appsettings.json
    Models/        Klinik, Hizmet, Veteriner, VeterinerHizmet, Musaitlik, EvcilHayvan, AsiKaydi, Randevu, RandevuDurum, AppUser, McpAnahtar
    Data/          AppDbContext.cs, SeedData.cs, Migrations/
    Services/      RandevuService, EvcilHayvanService, AsiService, VeterinerService, RaporService, McpAnahtarService, SonucMesaji
    Dtos/          ApiDtos.cs
    Controllers/   Home, Account, Hizmet, Veteriner, Musaitlik, Klinik, EvcilHayvan, Asi, Randevu, VeterinerPanel, Admin, Profil
    Controllers/Api/  VeterinerlerApi, HayvanlarApi, RandevularApi, RaporlarApi
    Mcp/           VetKlinikTools.cs, McpAnahtarAuthHandler.cs
    Views/ ...     wwwroot/js/randevu.js
  tests/VetKlinik.Tests/  TestDb.cs, RandevuServiceTests, SahiplikTests, RaporTests, ApiTests, McpTests
```

### Task 1: İskelet, modeller, DbContext, seed (ilk commit README ile)

**Files:** solution, web project, `Models/*`, `Data/AppDbContext.cs`, `Data/SeedData.cs`, first migration, `README.md`, `.gitignore`, `tests/VetKlinik.Tests/TestDb.cs`

**Interfaces — Produces:**
- `AppUser : IdentityUser` (+ `AdSoyad string`)
- `Klinik {Id, Ad, Adres, Telefon, AcilisSaati TimeOnly, KapanisSaati TimeOnly}`
- `Hizmet {Id, Ad, Aciklama?, SureDakika int [5..480], Ucret decimal [0..100000]}`
- `Veteriner {Id, AdSoyad, Uzmanlik, Telefon?, UserId string?, List<VeterinerHizmet> Hizmetler, List<Musaitlik> Musaitlikler}`
- `VeterinerHizmet {VeterinerId, HizmetId}` (bileşik anahtar)
- `Musaitlik {Id, VeterinerId, Gun DayOfWeek, Baslangic TimeOnly, Bitis TimeOnly}`
- `EvcilHayvan {Id, SahipId string, Ad, Tur, Irk, DogumTarihi DateOnly, Kilo decimal, FotografYolu?}`
- `AsiKaydi {Id, EvcilHayvanId, AsiAdi, YapildigiTarih DateOnly, SonrakiDozTarihi DateOnly?}`
- `Randevu {Id, EvcilHayvanId, HizmetId, VeterinerId, Baslangic DateTime, SureDakika, Ucret, Durum RandevuDurum, MuayeneNotu?, OlusturmaTarihi; Bitis => Baslangic.AddMinutes(SureDakika)}`
- `McpAnahtar {Id, UserId, AnahtarHash, Olusturma}`
- `SeedData.InitializeAsync(IServiceProvider)`: roller, admin, 2 veteriner kullanıcı (`vet1@vetklinik.com`/`vet1`, `vet2@vetklinik.com`/`vet2`), üye `uye@vetklinik.com`/`uye`, klinik, 5 hizmet (Muayene 30dk 500, Aşı 15dk 300, Kısırlaştırma 90dk 3000, Diş Temizliği 60dk 1500, Tıraş ve Bakım 60dk 800), Pzt–Cmt 09:00–17:00 müsaitlik, üyeye "Pamuk" (Kedi, Tekir) + 2 aşı kaydı (biri yaklaşan).
- `TestDb.Olustur() -> AppDbContext` (açık SQLite in-memory bağlantısı, `EnsureCreated`).

- [ ] Step 1: git init; README.md (başlık, öğrenci bilgileri, kısa açıklama); `.gitignore` (dotnet); commit `Proje açıklaması ile README eklendi`.
- [ ] Step 2: `dotnet new mvc --auth Individual` yerine boş mvc + Identity UI paketleri; modeller, DataAnnotations (Türkçe ErrorMessage), DbContext ilişkileri (Randevu FK'leri `Restrict`, AsiKaydi→EvcilHayvan `Cascade`).
- [ ] Step 3: `dotnet ef migrations add Ilk`; Program.cs'de `Database.Migrate()` + seed.
- [ ] Step 4: Run `dotnet build` → 0 error; uygulamayı başlat, `/` 200 döner, `vetklinik.db` oluşur.
- [ ] Step 5: Commit.

### Task 2: RandevuService (müsaitlik, çakışma, oluşturma, onay)

**Files:** `Services/RandevuService.cs`, `Services/SonucMesaji.cs`, `tests/.../RandevuServiceTests.cs`

**Interfaces — Produces:**
- `record Sonuc<T>(bool Basarili, string? Hata, T? Deger)` ile `Sonuc.Ok(x)`, `Sonuc.Fail<T>(msg)`.
- `record UygunSlot(int VeterinerId, string VeterinerAd, DateTime Baslangic)`
- `RandevuService(AppDbContext db, TimeProvider zaman)`
  - `Task<List<UygunSlot>> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)`
  - `Task<string?> UygunlukHatasiAsync(int veterinerId, int hizmetId, DateTime baslangic, int? haricRandevuId = null)` → null = uygun
  - `Task<Sonuc<Randevu>> OlusturAsync(string sahipId, int evcilHayvanId, int hizmetId, int veterinerId, DateTime baslangic)`
  - `Task<Sonuc<Randevu>> DurumDegistirAsync(int randevuId, RandevuDurum yeni, string kullaniciId, bool admin)` (Veteriner yalnızca kendi randevusu; Onaylandi/Reddedildi yalnızca Bekliyor'dan; Tamamlandi yalnızca Onaylandi'dan)
  - `Task<Sonuc<Randevu>> NotGirAsync(int randevuId, string not, string kullaniciId, bool admin)` (yalnızca Tamamlandi)
  - `Task<Sonuc<Randevu>> IptalAsync(int randevuId, string sahipId)` (Bekliyor/Onaylandi ise)
  - `IQueryable<Randevu> SahibinRandevulari(string sahipId)`, `IQueryable<Randevu> VeterinerinRandevulari(string userId)`

Hata mesajları (aynen): `"Bu tarih geçmişte kalıyor."`, `"Veteriner bu hizmeti vermiyor."`, `"Veteriner bu saatte müsait değil."`, `"Seçilen saat başka bir randevuyla çakışıyor ({saat})."`, `"Evcil hayvan bulunamadı."`, `"Bu işlem için yetkiniz yok."`

- [ ] Step 1: Failing tests (sabit `FakeTimeProvider` 2026-12-15 08:00; veteriner Pzt–Cmt 09:00–12:00; Muayene 30dk):
  - `Olustur_UygunSaat_BekliyorDurumundaOlusur` (Durum==Bekliyor, Ucret==hizmet ücreti)
  - `Olustur_CakisanSaat_Hata` (10:00 var, 10:15 → "çakışıyor")
  - `Olustur_BitisiBitisikSaat_Basarili` (10:00–10:30 var, 10:30 OK)
  - `Olustur_SureMusaitligiTasiyor_Hata` (90dk hizmet 11:00 → "müsait değil")
  - `Olustur_ReddedilenRandevuCakismaSayilmaz`
  - `Olustur_GecmisTarih_Hata`, `Olustur_PazarGunu_Hata`, `Olustur_VeterinerHizmetVermiyor_Hata`
  - `Olustur_BaskaninHayvani_Hata` ("Evcil hayvan bulunamadı.")
  - `UygunSaatler_DoluSlotlarHaric` (10:00 dolu → 09:45 ve 10:15 yok, 09:30 ve 10:30 var; 30dk hizmet)
  - `Onayla_BaskaVeteriner_Hata`, `Onayla_KendiVeterineri_Basarili`, `NotGir_TamamlanmamisRandevu_Hata`
- [ ] Step 2: `dotnet test` → FAIL (derleme hatası).
- [ ] Step 3: Implement. Çakışma: `mevcut.Baslangic < yeniBitis && yeniBaslangic < mevcut.Bitis` (SQLite'ta Bitis hesaplanmaz → gün içi randevuları çekip bellekte kontrol). Slotlar 15 dk adımla müsaitlik içinde, `slot + süre <= Bitis`.
- [ ] Step 4: `dotnet test` → PASS. Step 5: Commit.

### Task 3: Sahiplik servisleri (EvcilHayvan, Aşı, Veteriner)

**Files:** `Services/EvcilHayvanService.cs`, `Services/AsiService.cs`, `Services/VeterinerService.cs`, `tests/.../SahiplikTests.cs`

**Interfaces — Produces:**
- `EvcilHayvanService`: `IQueryable<EvcilHayvan> Listele(string sahipId)`, `Task<EvcilHayvan?> GetirAsync(int id, string kullaniciId, bool tumunuGorebilir)`, `Task<EvcilHayvan?> AdIleGetirAsync(string ad, string sahipId)` (büyük/küçük harf duyarsız), `EkleAsync`, `GuncelleAsync`, `SilAsync(int id, string sahipId) -> bool`
- `record AsiTakvimi(string HayvanAdi, List<AsiKaydi> Gecmis, List<AsiKaydi> Yaklasan)`; `AsiService.TakvimAsync(int hayvanId) -> AsiTakvimi` (Yaklasan: `SonrakiDozTarihi >= bugün`, tarihe göre artan), CRUD.
- `VeterinerService`: `IQueryable<Veteriner> Listele(string? uzmanlik)`, `Task<Veteriner?> UserIdIleAsync(string userId)`, CRUD + hizmet atama `HizmetleriAyarlaAsync(int vetId, int[] hizmetIdler)`.

- [ ] Step 1: Tests `Getir_BaskaSahip_Null`, `Getir_Admin_HerkesiGorur`, `AdIleGetir_BuyukKucukHarfDuyarsiz`, `Takvim_GecmisVeYaklasanAyrilir`, `Sil_BaskaSahip_False`.
- [ ] Step 2–4: fail → implement → pass. Step 5: Commit.

### Task 4: RaporService (LINQ)

**Files:** `Services/RaporService.cs`, `tests/.../RaporTests.cs`

- `record HizmetCiro(int HizmetId, string Hizmet, int RandevuSayisi, decimal Ciro)`; `Task<List<HizmetCiro>> HizmetCiroAsync(DateOnly? bas, DateOnly? bit)` — `Onaylandi`+`Tamamlandi` sayılır, ciroya göre azalan. (SQLite decimal Sum → bellekte topla.)
- [ ] Test `HizmetCiro_ReddedilenSayilmaz_SiralamaCiroyaGore`; fail → implement → pass → commit.

### Task 5: MVC — hesap, admin CRUD (Hizmet, Veteriner+Müsaitlik, Klinik), layout

**Files:** `Controllers/AccountController.cs` (Kayit, Giris, Cikis — kendi view'larımız), `HizmetController`, `VeterinerController`, `MusaitlikController`, `KlinikController`, `AdminController` (panel: sayılar + bekleyen randevular), `Views/Shared/_Layout.cshtml` (rol bazlı menü), ilgili view'lar.

- Admin controller'ları `[Authorize(Roles="Admin")]`. Veteriner oluştururken isteğe bağlı kullanıcı hesabı (e-posta+şifre) açılır ve `Veteriner` rolü verilir.
- Form view'larında `_ValidationScriptsPartial`.
- [ ] Doğrulama: uygulamayı çalıştır, Playwright script ile admin girişi → hizmet ekle/düzenle/sil 200 ve listede görünür; boş formda istemci hatası görünür. Commit.

### Task 6: MVC — Üye (hayvan, aşı, randevu) ve Veteriner paneli

**Files:** `EvcilHayvanController` (fotoğraf `wwwroot/uploads`, jpg/png ≤2MB), `AsiController`, `RandevuController` (Index, Olustur, Detay, Iptal), `VeterinerPanelController` (Index, Onayla, Reddet, Tamamla, Not), `wwwroot/js/randevu.js` (hizmet+tarih değişince `/api/randevular/uygun-saatler` çağırıp veteriner/saat seçeneklerini doldurur).

- Üye sayfaları `[Authorize(Roles="Uye")]`; tüm id'li action'lar servisin `GetirAsync(...)`'i null ise `NotFound()`.
- Aşı kaydı: üye kendi hayvanına, veteriner/admin tüm hayvanlara ekleyebilir.
- Admin tüm randevuları görür ve onay/red yapabilir (`AdminController.Randevular`).
- [ ] Doğrulama (Playwright): üye girişi → Pamuk için randevu al → admin değil vet1 onaylar → tamamlar → not girer; üye `/EvcilHayvan/Detay/{başkasının id}` → 404. Commit.

### Task 7: REST API + DTO

**Files:** `Dtos/ApiDtos.cs`, `Controllers/Api/*`, `tests/.../ApiTests.cs` (WebApplicationFactory, test ortamında SQLite in-memory + test auth handler).

Uçlar (`[ApiController]`, `[Route("api/...")]`):
- `GET /api/veterinerler?uzmanlik=` → 200 `VeterinerDto[] {Id, AdSoyad, Uzmanlik, Hizmetler string[]}` (anonim)
- `GET /api/hizmetler` → 200 `HizmetDto[]` (anonim)
- `GET /api/randevular/uygun-saatler?hizmetId&tarih&veterinerId?` → 200 `UygunSlotDto[]`; hizmet yoksa 404; tarih geçersizse 400
- `GET /api/hayvanlar/{id}/asilar` → 200 `AsiTakvimiDto` / 404 (yetkili; sahip değilse 404)
- `POST /api/randevular` body `RandevuOlusturDto` → 201 `RandevuDto` + Location / 400 `{hata}`
- `GET /api/raporlar/hizmet-ciro?baslangic&bitis` → 200 `HizmetCiroDto[]` (Admin)
- [ ] Tests: `Veterinerler_200_DtoDoner`, `UygunSaatler_OlmayanHizmet_404`, `Asilar_BaskaSahip_404`, `RandevuOlustur_Gecerli_201`, `RandevuOlustur_Cakisma_400`. fail → implement → pass → commit.

### Task 8: MCP sunucusu

**Files:** `Mcp/VetKlinikTools.cs`, `Mcp/McpAnahtarAuthHandler.cs`, `Services/McpAnahtarService.cs`, `Controllers/ProfilController.cs` (+view: anahtar üret, bir kez gösterilir), `tests/.../McpTests.cs`

- Paket `ModelContextProtocol.AspNetCore`; `AddMcpServer().WithHttpTransport().WithTools<VetKlinikTools>()`; `app.MapMcp("/mcp").RequireAuthorization("McpPolicy")`. Şema `McpAnahtar`: `Authorization: Bearer vk_<random>`.
- `McpAnahtarService`: `Task<string> UretAsync(string userId)` (eskisini siler, ham anahtarı döner), `Task<string?> DogrulaAsync(string hamAnahtar) -> userId`.
- Araçlar (`[McpServerTool(Name=...)]`, Türkçe `[Description]`), kullanıcı `IHttpContextAccessor`'dan:
  - `hayvanlarim()` → kullanıcının hayvanları
  - `uygun_saatler(int hizmetId, string tarih)` → `RandevuService.UygunSaatlerAsync`
  - `asi_takvimi(string hayvanAdi)` → `AdIleGetirAsync` + `AsiService.TakvimAsync`
  - `randevu_olustur(string hayvanAdi, int hizmetId, int veterinerId, string tarihSaat)` → `RandevuService.OlusturAsync`; hata mesajını aynen döner
- [ ] Tests: `Mcp_AnahtarsizIstek_401`, `AnahtarDogrula_DogruVeYanlis`, araç sınıfı doğrudan çağrılarak `AsiTakvimi_BaskasininHayvani_Bulunamadi`, `RandevuOlustur_Cakisma_NedenDoner`. fail → implement → pass → commit.
- [ ] Doğrulama: `npx @modelcontextprotocol/inspector` ile `/mcp`'ye bağlan, `asi_takvimi("Pamuk")` çağır.

### Task 9: README raporu ve ekran görüntüleri

**Files:** `README.md`, `docs/img/*.png`, `scripts/screenshots.js` (Playwright)

- [ ] README başlığı: proje başlığı, `B231200033 — İbrahim Buğra Bulut`, `Ders grubu: Baran Kaynak`, GitHub bağlantısı.
- [ ] Bölümler: Tanıtım, Kullanılan teknolojiler, Kurulum (`dotnet run`), Hesaplar, ER diyagramı (Mermaid `erDiagram`), Ekran görüntüleri (ana sayfa, kayıt, admin paneli, randevu alma + çakışma uyarısı, veteriner paneli, aşı takvimi), REST API uç tablosu + örnek curl istek/cevap, MCP araç tablosu + Claude Desktop/Inspector yapılandırması + Inspector ekran görüntüsü, Yetkilendirme açıklaması.
- [ ] Commit.

## Commit takvimi
Her gün (15, 16, 17, 18 Aralık) en az bir commit; görev bitince ayrı commit.
