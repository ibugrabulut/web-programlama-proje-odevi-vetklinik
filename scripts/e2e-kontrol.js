// Uçtan uca kontrol: üye randevu alır, çakışma uyarısı görür, veteriner onaylar ve not girer,
// üye başkasının kaydına id ile erişemez, admin hizmet ekler. Çalıştırma: node scripts/e2e-kontrol.js
const { chromium } = require('playwright');
const BASE = process.env.BASE || 'http://localhost:5080';

function isGunu(ileri) {
  const d = new Date(); d.setDate(d.getDate() + ileri);
  if (d.getDay() === 0) d.setDate(d.getDate() + 1);
  return d.toISOString().slice(0, 10);
}

async function giris(page, email, sifre) {
  await page.goto(BASE + '/Account/Giris');
  await page.fill('#Email', email);
  await page.fill('#Sifre', sifre);
  await page.click('form button[type=submit]');
}

(async () => {
  const browser = await chromium.launch();
  const sonuc = [];
  const kontrol = (ad, ok) => { sonuc.push(`${ok ? 'OK  ' : 'FAIL'} ${ad}`); };

  // Üye
  const uye = await (await browser.newContext()).newPage();
  const hatalar = [];
  uye.on('console', m => { if (m.type() === 'error') hatalar.push(m.text()); });
  await giris(uye, 'uye@vetklinik.com', 'uye');
  kontrol('üye girişi → Hayvanlarım', (await uye.textContent('h1')).includes('Hayvanlarım'));

  await uye.goto(BASE + '/Randevu/Olustur');
  await uye.selectOption('#EvcilHayvanId', { label: 'Pamuk (Kedi)' });
  await uye.selectOption('#HizmetId', { index: 1 }); // alfabetik ilk: Aşı
  const tarih = isGunu(4);
  await uye.fill('#Tarih', tarih);
  await uye.dispatchEvent('#Tarih', 'change');
  await uye.waitForSelector('.slot-btn');
  kontrol('uygun saat butonları geldi', (await uye.$$('.slot-btn')).length > 5);
  await uye.click('.slot-btn >> text=10:00');
  await uye.click('#randevuForm button[type=submit]');
  await uye.waitForLoadState();
  kontrol('randevu oluşturuldu (Bekliyor)', (await uye.textContent('body')).includes('Onay bekleniyor'));
  const randevuUrl = uye.url();

  // Aynı saat tekrar → çakışma uyarısı
  await uye.goto(BASE + '/Randevu/Olustur');
  await uye.selectOption('#EvcilHayvanId', { label: 'Karabaş (Köpek)' });
  await uye.selectOption('#HizmetId', { index: 1 });
  await uye.fill('#Tarih', tarih);
  await uye.dispatchEvent('#Tarih', 'change');
  await uye.waitForSelector('#VeterinerId option:nth-child(2)', { state: 'attached' });
  await uye.selectOption('#VeterinerId', { index: 1 });
  await uye.fill('#Saat', '10:00');
  await uye.click('#randevuForm button[type=submit]');
  await uye.waitForLoadState();
  kontrol('çakışma uyarısı gösterildi', (await uye.textContent('body')).includes('çakışıyor'));

  // İstemci tarafı validation: boş form
  await uye.goto(BASE + '/EvcilHayvan/Olustur');
  await uye.fill('#Ad', '');
  await uye.click('form button.btn-primary');
  kontrol('istemci validation mesajı', (await uye.textContent('body')).includes('Ad zorunludur.'));

  kontrol('konsol hatası yok', hatalar.length === 0);

  // Yetki: başka id
  const r404 = await uye.goto(BASE + '/EvcilHayvan/Detay/9999');
  kontrol('olmayan/başkasının hayvanı → 404', r404.status() === 404);
  const rAdmin = await uye.goto(BASE + '/Admin');
  kontrol('üye admin paneline giremez', rAdmin.url().includes('ErisimEngellendi'));

  // Veteriner: onayla, tamamla, not gir
  const vet = await (await browser.newContext()).newPage();
  await giris(vet, 'vet1@vetklinik.com', 'vet1');
  await vet.click('a:has-text("Detay")');
  await vet.click('button:has-text("Onayla")');
  kontrol('veteriner onayladı', (await vet.textContent('body')).includes('Onaylandı'));
  await vet.click('button:has-text("Muayene Tamamlandı")');
  await vet.fill('textarea[name=muayeneNotu]', 'Genel durum iyi, aşı yapıldı.');
  await vet.click('button:has-text("Notu Kaydet")');
  kontrol('muayene notu kaydedildi', (await vet.textContent('body')).includes('Muayene notu kaydedildi'));

  await uye.goto(randevuUrl);
  kontrol('üye notu görüyor', (await uye.textContent('body')).includes('Genel durum iyi'));

  // Admin: hizmet ekle, rapor
  const admin = await (await browser.newContext()).newPage();
  await giris(admin, 'B231200033@sakarya.edu.tr', 'sau');
  kontrol('admin paneli', (await admin.textContent('h1')).includes('Admin Paneli'));
  await admin.goto(BASE + '/Hizmet/Olustur');
  await admin.fill('#Ad', 'Mikroçip');
  await admin.fill('#SureDakika', '15');
  await admin.fill('#Ucret', '450.50');
  await admin.click('form button.btn-primary');
  kontrol('admin hizmet ekledi', (await admin.textContent('body')).includes('Mikroçip') && (await admin.textContent('body')).includes('450,50'));
  await admin.goto(BASE + '/Admin/Rapor');
  kontrol('ciro raporu', (await admin.textContent('body')).includes('Aşı'));

  console.log(sonuc.join('\n'));
  await browser.close();
  process.exit(sonuc.some(s => s.startsWith('FAIL')) ? 1 : 0);
})().catch(e => { console.error(e); process.exit(1); });
