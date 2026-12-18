# VetKlinik — Veteriner Kliniği Randevu ve Hasta Takip Sistemi (Tasarım)

- Öğrenci: B231200033 — İbrahim Buğra Bulut — Ders grubu: Baran Kaynak
- Tek kişilik proje. Son teslim: 18.12.2026 23:59

## Amaç
Web Programlama proje ödevindeki tüm zorunlu maddeleri karşılayan, sunumda satır satır
anlatılabilecek kadar sade bir ASP.NET Core MVC uygulaması.

## Hedefler
- İster dosyasındaki her madde (CRUD, iki taraflı validation, admin paneli, kayıt, 3 rol,
  id değiştirerek erişim engeli, LINQ'lu REST API + DTO, en az 3 araçlı MCP sunucusu).
- README.md raporu (tanıtım, ER diyagramı, ekran görüntüleri, API örnekleri, MCP ekran görüntüsü).

## Hedef dışı
- Çoklu klinik (ister tek klinik kabul ediyor), ödeme, e-posta/SMS bildirimi.

## Anti-hedef
- Öğrencinin sunumda açıklayamayacağı karmaşık mimari / gereksiz soyutlama.
- Depoya parola veya API anahtarı girmesi.

## Kısıtlar
- .NET 10, C#, EF Core Code First + Migration, ASP.NET Core Identity, Bootstrap 5, jQuery,
  ModelContextProtocol.AspNetCore.
- Admin: B231200033@sakarya.edu.tr / sau (Identity şifre kuralları buna göre gevşetilir).

## Yaklaşımlar
1. **Tek MVC projesi + Services katmanı (seçilen).** MVC controller, API controller ve MCP
   araçları aynı servisleri çağırır; iş kuralları tek yerde. Sunumda anlatması en kolay.
2. Ayrı Web API + MVC istemci projeleri: ister için gereksiz, 3 güne sığmaz.
3. Clean Architecture (çok katmanlı class library): açıklaması zor, anti-hedefle çelişir.

## Kararlar
- **Veritabanı:** SQLite (`vetklinik.db`), parolasız bağlantı dizesi.
- **Varlıklar:** Klinik (tek kayıt: ad, adres, açılış/kapanış saati), Hizmet (ad, süre dk, ücret),
  Veteriner (ad, uzmanlık, AppUser bağlantısı, verdiği hizmetler N-N), Müsaitlik (veteriner,
  haftanın günü, başlangıç-bitiş saati), EvcilHayvan (sahip, ad, tür, ırk, doğum tarihi, kilo,
  isteğe bağlı fotoğraf), AşıKaydı (hayvan, aşı adı, yapıldığı tarih, sonraki doz), Randevu
  (hayvan, hizmet, veteriner, başlangıç, süre, ücret — o anki hizmetten kopyalanır, durum:
  Bekliyor/Onaylandı/Reddedildi/Tamamlandı/İptal, muayene notu).
- **Roller:** Admin, Veteriner, Uye. Kayıt olan herkes Uye.
- **Randevu kuralları (RandevuService):** saat veterinerin o günkü müsaitliğine ve klinik
  saatlerine tamamen sığmalı; veteriner o hizmeti verebilmeli; [başlangıç, başlangıç+süre)
  aralığı aynı veterinerin Reddedildi/İptal dışındaki randevularıyla çakışmamalı; geçmiş tarihe
  randevu yok. Uygun değilse nedeni Türkçe mesajla döner. Yeni randevu "Bekliyor".
- **Yetki:** Üye yalnızca kendi hayvan/aşı/randevularını görür; sorgular OwnerId ile filtrelenir,
  başkasının kaydı 404 (NotFound). Veteriner yalnızca kendi randevularını onaylar/reddeder ve
  not girer. Admin hepsini yönetir.
- **REST API (/api):** veterinerler (filtre: uzmanlık), uygun-hekimler?hizmetId&tarih,
  hayvanlar/{id}/asilar (geçmiş + yaklaşan), raporlar/hizmet-ciro, randevular POST (201/400).
  DTO döner, doğru durum kodları. Cookie oturumuyla yetkilendirilir.
- **MCP (/mcp):** araçlar `uygun_saatler(hizmetId, tarih)`, `asi_takvimi(hayvanAdi)`,
  `randevu_olustur(hayvanAdi, hizmetId, veterinerId, tarihSaat)`, ek olarak `hayvanlarim()`.
  Uç, kullanıcıya özel API anahtarı (Bearer) ile korunur; anahtar profil sayfasından üretilir,
  veritabanında hash'li saklanır. Araçlar yalnızca anahtar sahibinin verisini döndürür.
- **Arayüz:** Bootstrap 5; randevu formunda seçilen gün/hizmet için boş saatler jQuery ile
  API'den çekilir. Client validation: jQuery Validation Unobtrusive; server: DataAnnotations +
  servis kuralları.
- **Seed:** admin, 2 veteriner (kullanıcı hesaplı), hizmetler, müsaitlikler, örnek üye ve
  "Pamuk" adlı kedi + aşı kayıtları.

## Builder'a kalanlar
- Sayfa düzeni ayrıntıları, slot aralığı (15 dk önerilir), testlerin kapsamı.
