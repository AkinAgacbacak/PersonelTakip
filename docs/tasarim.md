# Personel Takip — Tasarım Sistemi
Son güncelleme: 2026-12-08 · Seçilen yön: A — Vardiya defteri (Elazığ vişnesi) · Ekran türü: Masaüstü uygulama ekranı (WinForms + DevExpress WXI)

İlk kaynak: `tasarim-sablonu.webp` (kullanıcının şablonu). 2026-12-08 revizyonu bu şablonun koyu menüsünü, kart yığınını ve çok renkli vurgularını bırakır; bkz. Değişiklik kaydı.

## 1. Fikir
Uygulama sakin ve yoğun bir puantaj defteri gibi okunur: tablo ekranın sahibidir, renk yalnızca eylemde ve durumda konuşur.
Ruh hali: sakin, düzenli, güvenilir · Kesinlikle olmasın: gösterişli, renk cümbüşü

## 2. Renk tokenları
Tek tema (açık). Koyu tema yok. Adlar `Tema.cs` alanlarıyla birebir aynıdır.

| Token (`Tema.`) | Değer | Rol | Çift (metin) |
|---|---|---|---|
| `Zemin` | #F8F6F4 | Uygulama ve yan menü zemini | `Yazi` |
| `Kart` | #FFFFFF | Tablo, diyalog, ayrık nesne yüzeyi | `Yazi` |
| `Yazi` | #1E1A1A | Birincil metin | — |
| `SolukYazi` | #6E6562 | İkincil metin, sütun başlığı, etiket | — |
| `Cizgi` | #E6E0DC | Ayraç, kenar, menü ile içerik arası çizgi | — |
| `CizgiAcik` | #EEE9E5 | Tablo satır ayracı | — |
| `AnaRenk` | #7D1F2E | Birincil düğme, seçili menü yazısı, bağlantı, odak halkası. DevExpress vurgu rengi (`SetAccentColor`) | `AnaRenkUstu` #FFFFFF |
| `AnaRenkKoyu` | #651826 | Birincil düğme üzerine gelince / basılı | #FFFFFF |
| `AnaRenkZemin` | #F2E9EA | Seçili menü satırı, seçili tablo satırı, avatar zemini | `AnaRenk` |
| `Basari` | #2D5E45 | İçeride, giriş, onaylandı, çalıştı | zemin `BasariZemin` #E6EFE9 |
| `Uyari` | #9A6A0B | Geç kalan, bekliyor, arızalı | zemin `UyariZemin` #F7EED9, rozet yazısı #7A520A |
| `Tehlike` | #B42318 | Silme, ret, devamsız. Yalnızca yazı/kenar; dolu düğme yok | zemin `TehlikeZemin` #FBEAE8 |
| `Notr` | #57504C | İzinli, tatil, plan yok, tür/rol rozetleri | zemin `NotrZemin` #ECE8E5 |

Kurallar:
- Ekran başına tek dolu `AnaRenk` düğme. Diğerleri ikincil.
- Durum renkleri (`Basari`, `Uyari`, `Tehlike`, `Notr`) yalnızca rozet, sayı ve satır işaretinde kullanılır; düğmede kullanılmaz (`Tehlike` istisnası: silme düğmesinin yazısı).
- Durum rengi tek başına anlam taşımaz: rozette her zaman metin vardır.
- `Uyari` ile `AnaRenk` yan yana kullanılabilir; kiremit/turuncu tonlar vişneye çok yakın olduğu için kullanılmaz.
- Metin/zemin çiftleri WCAG AA (4.5:1) geçmelidir; doğrulama visual-qa'da yapılır.

### Grafik dizisi (`Tema.Dizi`)
Sıra: `AnaRenk` #7D1F2E · petrol #1E5A66 · hardal #9A6A0B · mürekkep #284B7A · `Basari` #2D5E45 · gri #8A817C. Vardiya blokları ve grafik serileri bu sırayı izler. Avatar bu diziyi kullanmaz (bkz. 5).

### `DurumRengi` eşlemesi
| Değer | Renk |
|---|---|
| `Onaylandi`, `Calisti`, `Iceride`, `Depoda` | `Basari` |
| `Bekliyor`, `Bekleniyor`, `Arizali` | `Uyari` |
| `Reddedildi`, `Devamsiz` | `Tehlike` |
| `Izinli`, `Tatil`, `PlanYok`, `Zimmetli`, `Hurda`, tüm `PersonelTuru` ve `Rol` değerleri | `Notr` |

## 3. Tipografi
Aileler: Segoe UI Variable Display (başlık) / Segoe UI Variable Text (gövde) / Bahnschrift (sayılar) — üçü de Windows ile gelir, lisans gerekmez. Windows 10'da Segoe UI Variable yoksa `Segoe UI`'a düşülür. · Oran: 1.2 · Taban: 10pt

| Token | Boyut | Ağırlık | Aile | Kullanım |
|---|---|---|---|---|
| `KucukYazi` | 8.5pt | Normal | Text | Rozet, tarih, yardım metni |
| `Govde` | 10pt | Normal | Text | Tablo hücresi, form, menü (`WindowsFormsSettings.DefaultFont`) |
| `AltBaslik` | 12pt | Semibold | Display | Bölüm ve diyalog başlığı |
| `Baslik` | 14.5pt | Semibold | Display | Ekran başlığı (üst çubuk) |
| `Sayi` | 17pt | Normal | Bahnschrift | Özet şeridindeki sayılar |

- Saat, süre, tutar ve sicil sütunları sağa yaslı; Bahnschrift veya sabit genişlikli rakam kullanılır ki rakamlar alt alta hizalansın.
- Önem tek araçla verilir: ya boyut ya ağırlık. Renkle önem verilmez.

## 4. Boşluk, şekil, derinlik
Boşluk: 4 · 8 · 12 · 16 · 24 · 32 · 48 · 64. Ara değer (10, 14, 18…) kullanılmaz.
Radius: 4 (düğme, rozet hariç her şey) · 8 (diyalog, ayrık kart) · rozet tam yuvarlak.
Derinlik: 1px `Cizgi` ayraç. Gölge yok. Tek istisna açılır menü ve diyalog (DevExpress varsayılanı).
Yan menü: açık 220px, daralmış 64px; zemin `Zemin`, sağında 1px `Cizgi`.
İçerik kenar boşluğu: 24px. Üst çubuk 60px.
Tablo satırı: sıkı 32px / rahat 40px (kullanıcı ayarı).

## 5. Bileşen kalıpları
- **Birincil düğme:** dolu `AnaRenk`, beyaz yazı, radius 4, yükseklik 36. Üzerine gelince `AnaRenkKoyu`. Basınca küçülme yok.
- **İkincil düğme:** `Kart` zemin, 1px #C9C1BC kenar, `Yazi` metin.
- **Silme / ret düğmesi:** ikincil düğme ile aynı, yazı `Tehlike`. Silmeden önce onay diyaloğu.
- **Giriş-çıkış ekranı:** "Giriş" düğmesi birincil (`AnaRenk`), "Çıkış" ikincil. Eski "mavi giriş, kırmızı çıkış" kuralı kalktı.
- **Özet şeridi:** sayılar kart içinde değil, üstte ve altta 1px `Cizgi` olan tek şeritte; aralarında dikey ayraç. Etiket `SolukYazi` üstte, sayı `Sayi` altta. Sayıya renk yalnızca durum anlamı varsa verilir (ör. geç kalan → `Uyari`). İkon kutusu yok.
- **Tablo:** tam genişlik, tek bir 1px kenarlı yüzeyde (`ListeModulu`; kart içinde kart yok). Satır yüksekliği `Tema.SatirYuksekligi` (sıkı 32 / rahat 40). Sütun başlığı `SolukYazi`, satır ayracı `CizgiAcik`, seçili satır `AnaRenkZemin`. Satır işlemleri `SatirIslemi` ("..." menüsü) veya `SatirdaDugme` ile.
- **Kart:** yalnızca ayrık nesne için (personel kartı, bildirim, şube). 1px `Cizgi` kenar, radius 8, gölge yok, üzerine gelince yükselme yok. Kart içinde kart yok.
- **Yan menü:** seçili satır `AnaRenkZemin` zemin + `AnaRenk` yazı ve ikon; diğerleri `SolukYazi`. Parlama yok. Grup başlıkları büyük harf değil, cümle düzeninde.
- **Avatar:** adın baş harfleri, `AnaRenkZemin` zemin, `AnaRenk` yazı. Fotoğraf tutulmaz.
- **Rozet:** durum zemini + durum yazısı, 8.5pt, radius tam yuvarlak, yatay 8px.
- **Boş durum:** ne olduğunu söyleyen başlık + tek cümle + tek eylem ("Henüz izin talebi yok · İzin talebi oluştur"). Özür dili yok.
- **Yükleniyor:** veriler eşzamanlı okunur, ayrı bir yükleniyor görünümü yok. Uzun işler (`CalistirAsync`) ekranı kilitlemeden çalışır. İleride 1 sn'yi aşan bir yükleme olursa tablo iskelet satırları (`CizgiAcik` çubuklar) kullanılır.
- **Hata:** ne oldu + ne yapılmalı, "Hata:" öneki yok, ham istisna metni gösterilmez (`Mesaj` sınıfı).

### Kullanışlılık
- `Ctrl+K` veya üst çubuktaki "Ara" kutusu: komut arama (`Tasarim/KomutArama.cs`). Ekran adı → ekrana git; personel adı → Personel ekranında kaydı seç (yalnızca Personel ekranını gören rolde). Türkçe harf ve büyük-küçük harf fark etmez. Sıra: ad sorguyla başlıyor < bir kelimesi başlıyor < içinde geçiyor; eşitlikte ekranlar önce.
- `Ctrl+N` / `Insert`: ekranın ilk `DugmeTuru.Ana` üst düğmesi (`ModulTabani._anaIslem`). `F5`: ekranı yeniler.
- `F2` / `Del`: tablo odaktayken satır menüsündeki "Düzenle" / "Sil" işlemi. Silme işlemleri kendi onayını sorar (`Mesaj.Sil`).
- `Ctrl+F`: açık listenin arama kutusu (`ListeModulu`). `Esc`: diyaloğu kapatır.
- Ctrl+K `AnaForm.ProcessCmdKey` içinde; diğer kısayollar ekranın kendi `ProcessCmdKey`/`KeyDown` işleyicisinde.
- Tablodaki bağlantılı hücreler (başka ekrana giden adlar) `AnaRenk` yazılır.
- Özet şeridindeki tıklanabilir hücreler (`OzetSeridi.Tiklaninca`): el imleci, üzerine gelince `NotrZemin`, sağ altta "Aç ›".
- Tablo yoğunluğu: kişi menüsünde "Sıkı Tablo". Bilgisayardaki kullanıcıya özeldir, `%LocalAppData%\PersonelTakip\siki-tablo` dosyasının varlığıyla saklanır.
- Her liste ekranında boş durum metni ("Gösterilecek kayıt yok") ve hata mesajı (`Mesaj.Uyar`) hazırdır.
- Odak halkası her zaman görünür: 2px `AnaRenk`.

## 6. Hareket
Tek an: yan menünün daralması, 200ms ease-out (`Tema.MenuSuresi`). Diğer her şey anında.
Kalkanlar: kart yükselmesi, düğme basınca küçülme, menü parlaması, ekran geçişindeki solma.
Azaltılmış hareket: Windows'ta görsel efektler kapalıysa (`Tema.Hareketli = false`) menü de anında daralır.

## 7. Yapma listesi
- Koyu lacivert yan menü veya koyu üst çubuk kullanma.
- Özet sayılarını ayrı kartlara bölme; ikon kutusu ekleme.
- Tabloyu kart içine koyma; kart içinde kart kurma.
- Bir ekranda birden fazla dolu `AnaRenk` düğme kullanma.
- Kırmızı, turuncu veya kiremit tonunu vurgu olarak kullanma; vişneyle karışır.
- Durum rengini düğmede kullanma; rengi metinsiz rozet yapma.
- Gölge + kenar birlikte kullanma; dekoratif gölge ekleme.
- Mor kullanma (eski "izinli/stajyer/yönetici" anlam çakışması).
- 4'ün katı olmayan boşluk kullanma.

## 8. Referanslar
- Basılı puantaj defteri → satır ritmi, ince ayraçlar, kartsız düzen.
- Linear masaüstü uygulaması → açık yan menü, seçili satırın renkli zemini.
- Elazığ vişnesi → ana renk #7D1F2E (kullanıcı seçimi, 2026-12-08).

## Dosyalar
| Parça | Dosya |
|---|---|
| Renk, yazı, süre | `Tema.cs` |
| Yumuşak geçiş (ease-out) | `Tasarim/Canlandirma.cs` |
| Kart ve özet şeridi | `Tasarim/Kart.cs` |
| Düğme | `Tasarim/Dugme.cs` |
| Menü (200 ms daralma) | `Tasarim/YanMenu.cs` |
| Üst çubuk | `Tasarim/UstCubuk.cs` |
| Grafik görünümü | `Tasarim/Grafik.cs` |
| Şube haritası | `Tasarim/Harita.cs` |

## Diğer kurallar
- Yeni ekran `ModulTabani` veya `ListeModulu<T>` sınıfından türer; görünüm kendiliğinden gelir.
- Satır işlemleri `SatirIslemi` ("..." menüsü) veya `SatirdaDugme` ile eklenir.
- Personel fotoğrafı tutulmaz; avatar adın baş harfleridir.
- Harita görüntüsü OpenStreetMap'ten gelir. İstek "PersonelTakip/1.0" adını ve bakılan bölgeyi taşır; kullanıcı buna 2026-12-03'te izin verdi. DevExpress `MapControl` ile gelen görüntü engellendiği için kareleri `HaritaKareleri` sınıfı indirir ve `Harita` çizer. Kareler 7 gün `%LocalAppData%\PersonelTakip\Harita` klasöründe tutulur. İnternet yoksa daire ve işaret düz zeminde görünür.

## Değişiklik kaydı
- 2026-12-08 — Yön A (Vardiya defteri) seçildi, ana renk Elazığ vişnesi #7D1F2E.
  - Beş eşit güçte vurgu (yeşil, mavi, kırmızı, turuncu, mor) → tek `AnaRenk` + dört durum rengi. Neden: renk anlam taşımıyordu, mor üç farklı şeyi gösteriyordu (CLR-3).
  - Yeşil hem DevExpress vurgu rengi hem "giriş/onay" durumuydu → vurgu `AnaRenk`, yeşil yalnızca `Basari` durumu. Neden: birincil eylem ile durum karışıyordu (CLR-3).
  - Soğuk gri nötrler ve #F3F5F9 zemin → sıcak kâğıt nötrleri (#F8F6F4 / #E6E0DC). Neden: zemin-kart farkı zayıftı, nötrler markadan kopuktu (CLR-5).
  - Koyu lacivert yan menü → açık menü + 1px ayraç; özet kartları → tek şerit; tablolar kartsız. Neden: ekran üst üste kartlarla kuruluydu, hero metriği kalıbı (SPC-5, SPC-6).
  - Tek Segoe UI 9.75 → Segoe UI Variable Display/Text + Bahnschrift sayılar, oran 1.2. Neden: başlık-gövde ayrımı ve rakam hizası yoktu (TYP-1).
  - Menü parlaması, kart yükselmesi, düğme küçülmesi, ekran solması kaldırıldı; menü 300→200ms ease-out. Neden: birden çok hareket anı dikkat dağıtıyordu (MOT-1, MOT-6).
  - Turuncu uyarı → hardal #9A6A0B. Neden: kiremit/turuncu vişneye çok yakın.
  - Giriş-çıkış "mavi giriş / kırmızı çıkış" kuralı kaldırıldı. Neden: kırmızı yalnızca silme/ret içindir.
- 2026-12-08 — Kullanışlılık: `Ctrl+K` komut arama, `Ctrl+N`/`F2`/`Del`/`Ctrl+F` kısayolları, sıkı/rahat tablo, satır düğmeleri yeni düğme diline geçti. Tablolar kart yerine tek kenarlı yüzeyde kaldı; yükleniyor iskeleti şimdilik gerekmediği için yazılmadı.
