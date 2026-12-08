# Yeni personel kaydı ve giriş hesabı (8 Aralık 2026)

Eski "Yeni Personel" penceresi yalnızca ad, soyad, tür, departman, şube, işe giriş ve ücreti alıyordu. Kimlik, iletişim, görev ve ödeme bilgisi ile evrak takibi yoktu. Personelin uygulamaya nasıl gireceği de belli değildi.

## Araştırma özeti

- SGK işe giriş bildirgesi kimlik bilgileri, işe giriş tarihi, meslek kodu, görev ve adres/iletişim bilgisi ister. Meslek kodu yanlış bildirilirse denetimde ceza uygulanır. Öğrenim durumu alanının zorunluluğu kaynaklarda çelişkilidir; bu yüzden uygulamada alınmaz.
  Kaynaklar: yenibiris.com (işe giriş bildirgesi), muhasebenews.com, mukellef.co (meslek kodu).
- İşe girişte genellikle şu evraklar istenir: kimlik fotokopisi, ikametgâh, diploma, sağlık raporu, fotoğraf, imzalı iş sözleşmesi. Adli sicil kaydı hassas veridir ve yalnızca iş gerektiriyorsa istenmelidir. Özlük dosyası 4857 m. 75 gereğidir; 2026 tutmama cezası işçi başına 26.620 TL.
  Kaynaklar: alomaliye.com (özlük dosyası belgeleri 2026), kazimceylan.av.tr, cottgroup.com.
- Sağlık verisi sınırlı tutulmalıdır; ayrıntılı sağlık geçmişi özlük dosyasına konmaz. Bu yüzden kan grubu ve engellilik gibi özel nitelikli veriler alınmaz.
- İK yazılımlarında hesap iki yoldan açılır:
  - Davet bağlantısı veya PIN ile (Jisr, Trimble, Workable). Personel ilk girişte kendi şifresini belirler.
  - Yöneticinin verdiği geçici bilgilerle.
  Bu uygulama masaüstü ve e-posta göndermediği için ikinci yolu kullanır. Geçici şifre ilk girişte değiştirilir.

## Kurgu

Yeni personel, DevExpress sihirbazı (`XtraWizard`) ile adım adım kaydedilir. Personel düzenleme penceresi aynı kalır. Özlük bilgileri "Özlük Dosyaları → Bilgiler"den düzenlenir.

1. **Kimlik**: ad, soyad, TC kimlik no (algoritma ve tekrar denetimi), doğum tarihi (15 yaş altı reddedilir, 4857 m. 71), cinsiyet.
2. **İletişim**: cep telefonu, e-posta, adres; acil durum kişisi, yakınlığı ve telefonu.
3. **Görev**: personel türü, departman, şube, unvan, SGK meslek kodu (isteğe bağlı, `1234.56` biçimi), işe giriş tarihi, başlangıç vardiyası (seçilirse atama da açılır).
4. **Ücret ve ödeme**: ücret, çalışma miktarı ve maaşın yatacağı IBAN (TR, 26 karakter, mod-97 denetimi).
5. **Evraklar**: teslim alınan işe giriş evrakları işaretlenir. Eksikler yöneticiye bildirim olarak düşer. Ayrıca "SGK işe giriş bildirgesi işe başlamadan önce verilir (5510 m. 8)" hatırlatması düşer.
6. **Giriş hesabı**: "Uygulamaya giriş hesabı aç" (varsayılan açık). Rol personel veya şube yetkilisidir.
   - Kullanıcı adı `ad.soyad` olarak önerilir; Türkçe harfler sadeleşir, aynısı varsa sonuna sayı eklenir.
   - 10 karakterlik geçici şifre üretilir. Karışan karakterler (0/O, 1/l/I) kullanılmaz.
7. **Özet**: bütün bilgiler gözden geçirilir ve "Kaydet" ile hepsi birlikte yazılır. Kayıttan önce bütün denetimler yapılır, yarım kayıt kalmaz.

Kayıttan sonra hesap bilgisi kartı (DevExpress rapor) yazdırılıp personele elden verilir. Kart üzerinde kullanıcı adı, geçici şifre ve giriş adımları bulunur. Geçici şifre yalnızca bu ekranda görünür; veritabanında yalnızca hash'i saklanır.

### Giriş

- Geçici şifreyle giren personelden yeni şifre istenir. Yeni şifre belirlenmeden ana ekran açılmaz (`Kullanici.SifreDegistirmeli`).
- Kullanıcılar ekranındaki "Şifre Sıfırla" yine geçici şifre üretir ve kartı yazdırır.
- Personel listesinde hesabı olmayan kişi için "Hesap Aç" işlemi vardır.

## Uygulamada nerede

| İş | Yer |
|---|---|
| Yeni personel | Personel → **Ekle** (Ctrl+N): 7 adımlı sihirbaz (`YeniPersonelSihirbazi`). Kayıt `PersonelKayitServisi.Kaydet` ile tek seferde yazılır. |
| Hesap bilgisi kartı | Kayıttan sonra açılan "Hesap hazır" kutusu → **Kartı Yazdır** (`HesapKarti`, A5). |
| Hesabı olmayan personel | Personel satırı → **Hesap Aç** (`HesapAcForm`): kullanıcı adı önerilir, rol seçilir, şifre uygulama tarafından üretilir. |
| Şifresini unutan | Kullanıcılar → **Şifre Sıfırla**: onaydan sonra yeni geçici şifre ve kart. |
| İlk giriş | Geçici şifreyle giriş → "İlk giriş: yeni şifre belirleyin" penceresi. Geçici şifre tekrar kullanılamaz. **Çıkış** giriş ekranına döner. |
| Elle açılan hesap | Kullanıcılar → Ekle: personel ve şube yetkilisi hesabının şifresi de geçicidir. Yalnızca yönetici hesabı kalıcı şifreyle açılır. |
| Özlük düzenleme | Özlük Dosyaları → Bilgiler: cinsiyet, unvan, SGK meslek kodu, IBAN, acil kişi yakınlığı ve teslim alınan evraklar eklendi. "Eksik" sütunu eksik evrak sayısını ve IBAN eksikliğini de gösterir. |

Örnek veri, işe giriş alanları boş olan özlük kayıtlarına unvan, yakınlık, uydurma ama geçerli IBAN ve evrak listesi doldurur. Bazı kişilerde IBAN veya evrak bilerek eksik bırakılır. Mevcut veritabanında bunun için Özet ekranındaki "Örnek Veriyi Tamamla" kullanılır.

SGK meslek kodu örnek veride doldurulmaz. Doğru kod kişinin işine göre resmî listeden seçilmelidir; uydurma kod yanıltıcı olur.
