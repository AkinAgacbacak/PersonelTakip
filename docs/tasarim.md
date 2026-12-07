# Tasarım

Kaynak: `tasarim-sablonu.webp` (kullanıcının şablonu).

| Parça | Dosya |
|---|---|
| Renk, yazı, süre | `Tema.cs` |
| Yumuşak geçiş (ease-in-out) | `Tasarim/Canlandirma.cs` |
| Kart ve sayı kartı | `Tasarim/Kart.cs` |
| Düğme (basınca küçülme) | `Tasarim/Dugme.cs` |
| Menü (300 ms daralma, parlama) | `Tasarim/YanMenu.cs` |
| Üst çubuk | `Tasarim/UstCubuk.cs` |
| Grafik görünümü | `Tasarim/Grafik.cs` |
| Şube haritası | `Tasarim/Harita.cs` |

Kurallar:

- Yeşil ekranın asıl işi, mavi giriş, kırmızı çıkış, ret ve silme içindir.
- Yeni ekran `ModulTabani` veya `ListeModulu<T>` sınıfından türer; görünüm kendiliğinden gelir.
- Satır işlemleri `SatirIslemi` ("..." menüsü) veya `SatirdaDugme` ile eklenir.
- Windows'ta görsel efektler kapalıysa animasyonlar çalışmaz.
- Personel fotoğrafı tutulmaz; avatar adın baş harfleridir.
- Harita görüntüsü OpenStreetMap'ten gelir. İstek "PersonelTakip/1.0" adını ve bakılan bölgeyi taşır; kullanıcı buna 2026-12-03'te izin verdi. DevExpress `MapControl` ile gelen görüntü engellendiği için kareleri `HaritaKareleri` sınıfı indirir ve `Harita` çizer. Kareler 7 gün `%LocalAppData%\PersonelTakip\Harita` klasöründe tutulur. İnternet yoksa daire ve işaret düz zeminde görünür.
