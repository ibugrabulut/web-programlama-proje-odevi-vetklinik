// README için ekran görüntülerini alır. Uygulama çalışırken: node scripts/ekran-goruntuleri.js
const { chromium } = require('playwright');
const BASE = process.env.BASE || 'http://localhost:5080';
const OUT = 'docs/img/';

function isGunu(ileri) {
  const d = new Date(); d.setDate(d.getDate() + ileri);
  if (d.getDay() === 0) d.setDate(d.getDate() + 1);
  return d.toISOString().slice(0, 10);
}

(async () => {
  const browser = await chromium.launch();
  const yeni = async () => (await browser.newContext({ viewport: { width: 1280, height: 800 }, deviceScaleFactor: 2, locale: 'tr-TR' })).newPage();
  const foto = (p, ad, tam = false) => p.screenshot({ path: OUT + ad + '.jpg', type: 'jpeg', quality: 80, fullPage: tam });
  // Metni verilen ifadeyle başlayan/ifadeyi içeren seçeneği seçer.
  const sec = async (p, sel, metin) => {
    await p.waitForFunction(([s, m]) => [...document.querySelectorAll(s + ' option')].some(o => o.text.includes(m)), [sel, metin]);
    const val = await p.$eval(sel, (el, m) => [...el.options].find(o => o.text.includes(m)).value, metin);
    await p.selectOption(sel, val);
  };
  const giris = async (p, e, s) => { await p.goto(BASE + '/Account/Giris'); await p.fill('#Email', e); await p.fill('#Sifre', s); await p.click('form button[type=submit]'); await p.waitForLoadState(); };

  const misafir = await yeni();
  await misafir.goto(BASE + '/'); await foto(misafir, '01-ana-sayfa', true);
  await misafir.goto(BASE + '/Account/Kayit');
  await misafir.click('form button[type=submit]'); // istemci tarafı doğrulama mesajları
  await foto(misafir, '02-kayit-validation');

  const uye = await yeni();
  await giris(uye, 'uye@vetklinik.com', 'uye');
  await foto(uye, '03-hayvanlarim');
  await uye.click('.card:has-text("Pamuk") >> text=Detay / Aşılar');
  await uye.waitForLoadState();
  await foto(uye, '04-asi-takvimi');

  const tarih = isGunu(2);
  await uye.goto(BASE + '/Randevu/Olustur');
  await uye.selectOption('#EvcilHayvanId', { label: 'Pamuk (Kedi)' });
  await sec(uye, '#HizmetId', 'Muayene');
  await uye.fill('#Tarih', tarih); await uye.dispatchEvent('#Tarih', 'change');
  await uye.waitForSelector('.slot-btn');
  await uye.click('.slot-btn >> text=10:00');
  await foto(uye, '05-randevu-al');
  await uye.click('#randevuForm button[type=submit]'); await uye.waitForLoadState();

  // Çakışma uyarısı
  await uye.goto(BASE + '/Randevu/Olustur');
  await uye.selectOption('#EvcilHayvanId', { label: 'Karabaş (Köpek)' });
  await sec(uye, '#HizmetId', 'Muayene');
  await uye.fill('#Tarih', tarih); await uye.dispatchEvent('#Tarih', 'change');
  await uye.waitForSelector('.slot-btn');
  await sec(uye, '#VeterinerId', 'Ayşe');
  await uye.fill('#Saat', '10:15');
  await uye.click('#randevuForm button[type=submit]'); await uye.waitForLoadState();
  await uye.waitForSelector('.slot-btn');
  await foto(uye, '06-cakisma-uyarisi');
  // Admin panelinde görünmesi için onay bekleyen ikinci bir randevu
  await uye.fill('#Saat', '11:00');
  await uye.click('#randevuForm button[type=submit]'); await uye.waitForLoadState();

  const r404 = await uye.goto(BASE + '/Randevu/Detay/999'); await foto(uye, '07-yetkisiz-404');

  const vet = await yeni();
  await giris(vet, 'vet1@vetklinik.com', 'vet1');
  await foto(vet, '08-veteriner-panel');
  await vet.click('a:has-text("Detay")'); await vet.click('button:has-text("Onayla")');
  await vet.click('button:has-text("Muayene Tamamlandı")');
  await vet.fill('textarea[name=muayeneNotu]', 'Genel durum iyi. Kilo ideal. 6 ay sonra kontrol önerildi.');
  await vet.click('button:has-text("Notu Kaydet")');
  await foto(vet, '09-muayene-notu');

  const admin = await yeni();
  await giris(admin, 'B231200033@sakarya.edu.tr', 'sau');
  await foto(admin, '10-admin-panel', true);
  await admin.goto(BASE + '/Veteriner'); await foto(admin, '11-veteriner-yonetimi');
  await admin.goto(BASE + '/Veteriner/Detay/1'); await foto(admin, '12-musaitlik');
  await admin.goto(BASE + '/Hizmet'); await foto(admin, '13-hizmet-yonetimi');
  await admin.goto(BASE + '/Admin/Rapor'); await foto(admin, '14-ciro-raporu');

  await uye.goto(BASE + '/api/veterinerler'); await foto(uye, '15-api-veterinerler');
  await uye.goto(BASE + '/Profil');
  await uye.click('button:has-text("Anahtar Oluştur")'); await uye.waitForLoadState();
  const anahtar = await uye.inputValue('#anahtar');
  require('fs').writeFileSync(process.env.ANAHTAR_DOSYASI || '/dev/null', anahtar);
  // Ekran görüntüsünde gerçek anahtar görünmesin
  await uye.evaluate(a => { document.body.innerHTML = document.body.innerHTML.split(a).join('vk_••••••••••••••••'); }, anahtar);
  await foto(uye, '16-profil-mcp-anahtar', true);

  await browser.close();
})().catch(e => { console.error(e); process.exit(1); });
