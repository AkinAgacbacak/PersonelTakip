# Yeni özellikler (7 Aralık 2026)

Kullanıcı dördünü de seçti. Sıra küçükten büyüğe; her biri bitince test edilir ve bu belgede işaretlenir.

| Sıra | Özellik | Durum |
|---|---|---|
| 1 | Resmî tatiller | bitti (7 Aralık 2026; 45 birim testi ve ekran testi geçti) |
| 2 | Zimmet takibi | bitti (7 Aralık 2026) |
| 3 | Özlük dosyası | bitti (7 Aralık 2026) |
| 4 | Net bordro | bitti (7 Aralık 2026; toplam 71 birim testi ve ekran testi geçti) |

Ortak kurallar: DevExpress ve `docs/tasarim.md` görünümü; yeni ekranlar `ModulTabani` / `ListeModulu<T>`, formlar `DuzenlemeFormu`; iş kuralları `PersonelTakip.Core` içinde ve birim testli; şema `Veritabani.Sema` içinde `IF OBJECT_ID ... CREATE` ile eklenir (var olan veri silinmez); örnek veri `OrnekVeri` ile tamamlanır.

## 1. Resmî tatiller
- Sabit tatiller: 1 Ocak, 23 Nisan, 1 Mayıs, 19 Mayıs, 15 Temmuz, 30 Ağustos, 29 Ekim. 28 Ekim yarım gün (13.00'ten sonra).
- Dinî bayramlar yıla göre değişir: Ramazan (3 gün) ve Kurban (4 gün) bayramı, arifeleri yarım gün. Tarihler kodda yıl yıl tablo olarak tutulur; kaynağı burada yazılır.
- Yönetici ekrandan ek tatil (ör. idari izin) ekleyebilir; tablo `Tatil`.
- Puantaj: tatil günü "Tatil" durumudur, devamsız sayılmaz. Tatilde çalışma fazla mesai sayılır (4857, madde 47).
- Yıllık izin tatil gününü saymaz.
- İzin Takvimi ve Vardiya Planı tatili gösterir.

Yapılan (kod: `PersonelTakip.Core/Tatil.cs`, `TatilModulu`, `TatilForm`, testler `TatilTestleri`):
- `ResmiTatiller.Yil(yil)` sabit tatilleri her yıl, dinî bayramları 2025-2027 tablosundan üretir. Tablo dışındaki yılda yalnızca sabit tatiller gelir; yeni yıl için tabloya bir satır eklenir.
- `TatilTakvimi` resmî tatillerle şirket tatillerini (tablo `Tatil`, yalnızca yönetici ekler/siler) birleştirir; aynı güne ikisi düşerse tam gün olan geçerlidir.
- Puantaj: tam gün tatilde plan 0 dakikadır, gelinmezse durum "Tatil", çalışılırsa hepsi fazla mesaidir. Yarım günde plan 13.00'te biter; vardiya 13.00 veya sonra başlıyorsa gün bütünüyle tatildir. Tatil, vardiyanın başladığı güne göre belirlenir (gece vardiyası arife akşamı başlarsa normal sayılır).
- Yıllık izin: pazar ve tam gün resmî tatil düşülür (4857, madde 56). Yarım gün arife ve şirket tatili izinden sayılır.
- Örnek veri tam gün tatillerde giriş-çıkış üretmez. Daha önce yüklenmiş verideki 29 Ekim kayıtları silinmez; puantajda fazla mesai olarak görünür.

Dinî bayram tarihleri (Diyanet takvimini aktaran haberlerden, 7 Aralık 2026 kontrolü):
- 2026: Ramazan 20-22 Mart (arife 19 Mart), Kurban 27-30 Mayıs (arife 26 Mayıs). Kaynak: CNN Türk ve NTV 2026 resmî tatil haberleri.
- 2027: Ramazan 9-11 Mart (arife 8 Mart), Kurban 16-19 Mayıs (arife 15 Mayıs). Kaynak: https://www.cnnturk.com/turkiye/2027-resmi-tatiller-takvimi-dini-bayramlar-resmi-tatil-gunler-ne-zaman-2027-ramazan-ve-kurban-bayrami-tarihleri-3447415 . Bir kaynak Kurban için 17-20 Mayıs yazıyor; çoğunluk 16-19.
- 2025 (geçmiş puantaj için): Ramazan 30 Mart-1 Nisan, Kurban 6-9 Haziran.

## 2. Zimmet takibi
- Demirbaş: ad, tür (bilgisayar, telefon, araç, kart, diğer), seri no, değer, durum (depoda, zimmetli, arızalı, hurda).
- Zimmet hareketi: demirbaş, personel, veriş tarihi, iade tarihi, açıklama. Bir demirbaş aynı anda tek kişide olur.
- Teslim tutanağı yazdırılır (DevExpress rapor).
- Personel kendi zimmetlerini görür. İşten ayrılırken üzerinde zimmet varsa uyarı verilir.

## 3. Özlük dosyası
- Personele iletişim, acil durum kişisi, doğum tarihi ve TC kimlik no (doğrulama algoritmasıyla) eklenir.
- Belgeler: tür (sözleşme, diploma, sağlık raporu, kimlik, diğer), dosya, bitiş tarihi. Dosya veritabanında `VARBINARY` saklanır, 10 MB sınırı.
- Süresi 30 gün içinde dolacak belgeler bildirim olarak düşer.
- TC kimlik no ve belgeler yalnızca yöneticiye görünür.

## 4. Net bordro
- Brütten nete: SGK işçi payı, işsizlik sigortası işçi payı, gelir vergisi (kümülatif matrah, dilimler), damga vergisi, asgari ücret istisnası.
- Oranlar ve dilimler yıla göre değişir; yürürlükteki 2026 değerleri resmî kaynaktan doğrulanıp tabloda tutulur, kaynak burada yazılır.
- Bordro fişi kesintileri satır satır gösterir. İşveren maliyeti ayrı sütun.
- Basitleştirme kalır: engellilik indirimi, AGİ benzeri eski uygulamalar ve teşvikler yok.

## Yapılanlar: Zimmet, Özlük, Net bordro (7 Aralık 2026)

Zimmet (`Core/Zimmet.cs`, `ZimmetModulleri.cs`, `ZimmetTutanagi.cs`, testler `ZimmetTestleri`):
- Yalnızca "Depoda" durumundaki demirbaş zimmetlenir; iade "Depoda", arızalı iade "Arızalı" yapar. Zimmetli durumu formdan seçilemez.
- Zimmet geçmişi olan demirbaş silinmez (Hurda yapılır). Üzerinde açık zimmet olan personel silinmez (işten ayrılma denetimi).
- Teslim tutanağı kişinin üzerindeki bütün eşyaları tek sayfada, iki imzalı çıkarır.
- Menü: yönetici "Özlük ve Zimmet" grubunda Demirbaşlar ve Zimmetler; personel ve şube yetkilisi "Zimmetlerim" (yalnızca kendisininki).

Özlük (`Core/Ozluk.cs`, `OzlukModulleri.cs`, `OzlukFormlari.cs`, testler `OzlukTestleri`):
- `Ozluk` tablosu personel başına bir satır; `Belge` tablosu dosyayı `VARBINARY(MAX)` saklar, 10 MB sınırı hem kodda hem `CHECK` kısıtında.
- Liste sorgusu dosya içeriğini getirmez; içerik "Aç" veya "Farklı Kaydet" denince okunur. "Aç" dosyayı `%TEMP%\PersonelTakip\Belgeler` altına yazıp Windows'un varsayılan programıyla açar.
- TC kimlik no algoritmayla doğrulanır, aynı numara iki kişide olamaz. Özlük ve belgeler yalnızca yöneticiye görünür (`Depolar.Yetkili`).
- Bitişine 30 gün kalan veya geçmiş belge için yöneticiye bir kez "Sistem" bildirimi düşer (bildirim zamanlayıcısı her turda denetler).
- Örnek veri: TC numaraları 1000000 ile başlayan uydurma ama algoritmaya uyan numaralar; e-postalar example.com.

Net bordro (`Core/Bordro.cs`, `BordroFisi.cs`, testler `NetBordroTestleri`):
- Brüt ödenecek (kazanç + fazla mesai − ücretsiz izin) üzerinden: SGK işçi %14 ve işsizlik %1 (matrah SGK tavanıyla sınırlı), gelir vergisi kümülatif matrahla, damga binde 7,59.
- Asgari ücret istisnası: gelir vergisinde asgari ücretlinin o ay (kümülatif) ödeyeceği vergi kadar, damgada asgari ücretin damga vergisi kadar.
- Kümülatif matrah, aynı yılın önceki aylarının bordrosu yeniden hesaplanarak bulunur (ayrı tablo tutulmaz).
- İşveren maliyeti: brüt + SGK işveren %21,75 + işsizlik işveren %2 (teşviksiz).
- Basitleştirme: teşvik, engellilik indirimi, stajyer/emekli istisnası yok; her personel normal SGK'lı sayılır. Tanımsız yılda en yakın yılın oranı kullanılır ve fişte "tahmini" yazar.

2026 değerleri ve kaynakları (7 Aralık 2026 kontrolü):
- Brüt asgari ücret 33.030 TL (net 28.075,50), yıl boyunca değişmedi; SGK tavanı 297.270 TL. Kaynak: KPMG 2026 SGK ve bordro parametre kitapçığı (kpmgvergi.com), Alomaliye Temmuz-Aralık 2026 bordro parametreleri.
- Ücret gelir vergisi tarifesi (GVK 103, 332 seri no.lu tebliğ, RG 31.12.2025): 190.000'e kadar %15; 400.000'e kadar %20; 1.500.000'e kadar %27; 5.300.000'e kadar %35; üstü %40. Kaynak: alomaliye.com 2026 vergi dilimleri. Üst iki dilim tek kaynaktan alındı; PwC bülteni okunamadı. Resmî Gazete'den bir kez kontrol edilmeli.
- İşveren SGK %21,75 + işsizlik %2 = %23,75 (KPMG kitapçığındaki "teşviksiz %23,75" ile uyumlu).

## Ek düzeltmeler (7 Aralık 2026)

- Departmanlar ekranı özet gösterir: kadro (türlere göre), şubeler, aylık maaş toplamı ve ortalaması, ortalama kıdem, bugün gelen / içeride / izinli, devam oranı, bekleyen izin, bu ayki onaylı mesai, açık zimmet. Satırdaki "Rapor" düğmesi departman raporunu (özet + personel listesi) yazdırır. Personeli olan departman silinmez.
- Vardiya Atama: satırdaki "Yeni Vardiya" seçili kişiyle formu açar. Kişinin süren ataması varsa onay alınır ve o atama yeni başlangıçtan bir gün önce biter (`VardiyaServisi.Gecir`). "Bitir" atamaya bitiş tarihi koyar. Personel ekranından "Vardiya Ata" ve "Zimmet Ver", Zimmetler ekranından "Aynı Kişiye Zimmet Ver" kişi seçili açılır.
- Dosya seçme penceresi donuyordu: DevExpress'in kendi çizdiği pencere yerine Windows'un yerel penceresi kullanılır (`WindowsFormsSettings.UseDXDialogs = False`).
- Örnek belgeler artık PDF (`OrnekBelgeler`): belirsiz süreli iş sözleşmesi (4857 m. 11, 15, 17, 32, 41, 47, 53, 63, 68; 6698; 7036 m. 3), EK-2 İşe Giriş / Periyodik Muayene Formu (İSG Hizmetleri Yönetmeliği), lisans diploması ve nüfus kayıt örneği. Kişi, kurum ve numaralar uydurmadır; her sayfada büyük "ÖRNEKTİR" damgası vardır. Önceki sürümün .txt örnek belgeleri "Örnek Veriyi Tamamla" ile PDF'lerle değiştirilir.
  Kaynaklar: ÇSGB "İşyerlerinde Sağlık Gözetimi" rehberleri (csgb.gov.tr), belirsiz süreli iş sözleşmesi örnekleri (ayboga.av.tr, birfatura.com).

## Kullanım kolaylıkları ve detay sütunları (7 Aralık 2026)

Bütün liste ekranları (`ListeModulu`, `ModulTabani`):
- Kısayollar: Ctrl+N veya Insert ana işi açar (ör. Ekle, Ata), F5 yeniler, Ctrl+F arama kutusuna gider, Delete seçili satırda "Sil"i çalıştırır, Enter satır menüsünü açar. Ana düğmenin ipucunda kısayol yazar.
- Çift tıklama: "Düzenle" işlemi, yoksa satırdaki ilk düğme (ör. Belgeler'de "Aç").
- İlk sütunun altında arama ve süzgeçten sonra kalan kayıt sayısı ("20 kayıt").
- `Hesapli(...)`: varlıkta olmayan, satırdan hesaplanan sütun; sıralama, arama ve dışa aktarmada çalışır.

Detay eklenen ekranlar:
- Personel: Bugün (Çalıştı / İçeride / İzinli / Devamsız … renkli), bugünkü vardiya, kıdem, kalan yıllık izin, açık zimmet; "Bugün" süzgeci.
- Vardiyalar: haftalık saat, bugün atanmış kişi sayısı.
- Vardiya Atama: saatler, gün sayısı, durum (Sürüyor / Başlayacak / Bitti) ve durum süzgeci.
- Kullanıcılar ve Cihazlar: departman, şube; rol ve durum süzgeci.
- Mesai: tahmini fazla mesai ücreti (puantajlı türlerde kazanca dahil olduğu için boş) ve toplamı.

## Yeni personel kaydı ve giriş hesabı (8 Aralık 2026)

Araştırma ve kurgu: [yeni-personel-kaydi.md](yeni-personel-kaydi.md).

- Eski tek pencerelik "Yeni Personel" yerine 7 adımlı DevExpress sihirbazı: kimlik, iletişim, görev, ücret ve IBAN, evraklar, giriş hesabı, özet.
- Kayıt bütün denetimlerden (TC tekrarı, 15 yaş, kullanıcı adı) sonra tek seferde yazılır; yarım kayıt kalmaz.
- Giriş hesabı: `ad.soyad` kullanıcı adı ve 10 karakterlik geçici şifre. Kart yazdırılır, personel ilk girişte kendi şifresini belirler.
- Şifre Sıfırla da geçici şifre üretir. Personel satırına "Hesap Aç" eklendi.
- Eksik evrak, SGK bildirgesi ve IBAN eksikliği yöneticiye bildirim olarak düşer.
- Testler: `PersonelKaydiTestleri` (IBAN, kullanıcı adı, geçici şifre, toplu kayıt, geri alma, yaş, örnek veri).

## Etkileşimli tablolar ve grafikler (8 Aralık 2026)

Tablo hücreleri, özet kartları ve grafikler ilgili ekrana götürür; hedef ekran doğru süzgeçle açılır, önceki arama temizlenir.

- **Tablolar:** "Departman", "Şube", "Vardiya" gibi kayıt sütunları ve satırdaki kişi adı, kaydın kendi ekranını açar. Bağlantılı hücre mavi yazılır, üstüne gelince altı çizilir, ipucu çıkar.
  - Personel: Bugün → günün puantajı; Vardiya → atamalar; Kalan izin → izin geçmişi; Zimmet → üzerindeki zimmetler.
  - Departmanlar: personel sayısı, bugün gelen/içeride/izinli, bekleyen izin ve aylık mesai, o departmana süzülmüş ilgili listeyi açar.
  - Vardiyalar: atanan sayısı → o vardiyanın atamaları.
- **Özet paneli:** sayı kartları ("Aç ›"), departman halkası, son 7 gün grafiği ve son hareketler tıklanabilir.
- **Raporlar:** haftalık saat, günlük gelen, sapma ve maaş grafikleri ilgili döneme/departmana süzülmüş rapora gider.
- **Vardiya planı ve izin takvimi:** etkinliğe çift tıklayınca tatil, vardiya ataması ya da izin kaydı açılır.
- Kullanıcının yetkisi olmayan ekrana bağlantı çizilmez.

## Görev rolleri ve yetkiler (8 Aralık 2026)

Ayrıntılı tablo: [yetki-rolleri.md](yetki-rolleri.md).

- Yeni roller: insan kaynakları, muhasebe, departman müdürü, vardiya amiri. Eski "şube yetkilisi" artık **şube müdürü** adıyla görünür; veritabanı değişmez.
- Her rolün yetkisi (ne yapar) ve kapsamı (kimin verisi) tek tabloda; menü, düğmeler, ücret sütunları ve veri erişimi buna göre.
- Şube müdürü kendi şubesinin personelini görür, ekler, izin/mesai onaylar, giriş-çıkış düzeltir, vardiya ve zimmet verir, personel ve vardiya amiri hesabı açar.
- Kimse kendi talebini onaylayamaz, kimse kendinden yetkili hesap açamaz; benzersizlik kontrolü kapsam dışındaki kayıtlara da bakar.
- Sihirbaz ve "Hesap Aç" ünvandan rol önerir ve seçilen rolün ne yapabildiğini yazar.
