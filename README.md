# Personel Takip Uygulaması

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![C#](https://img.shields.io/badge/C%23-Windows%20Forms-239120) ![DevExpress](https://img.shields.io/badge/DevExpress-26.1-FF7200)
![SQL Server LocalDB](https://img.shields.io/badge/SQL%20Server-LocalDB-CC2927) ![Testler](https://img.shields.io/badge/birim%20testi-146-2E7D32)

Personel kaydından net bordroya kadar bütün süreci tek uygulamada toplayan Windows masaüstü uygulaması. Giriş-çıkış QR kodla alınır; vardiya, izin ve tatillerle birleşerek puantaja ve bordroya dönüşür.

| Geliştiren | 250542018 Akın Ağaçbacak |
|---|---|
| **Ders** | YMH219 Nesne Tabanlı Programlama |
| **Kurum** | Fırat Üniversitesi, Teknoloji Fakültesi, Yazılım Mühendisliği |
| **Proje raporu** | [PDF olarak aç](teslim/NTP-Rapor-Personel-Takip.pdf), [Word dosyası](teslim/NTP-Rapor-Personel-Takip.docx) |

![Özet paneli](docs/gorseller/ozet.png)

## İçindekiler

1. [Projenin amacı](#projenin-amacı)
2. [Yönerge gereksinimlerinin karşılığı](#yönerge-gereksinimlerinin-karşılığı)
3. [Teknolojiler](#teknolojiler)
4. [Mimari](#mimari)
5. [Veritabanı](#veritabanı)
6. [Nesne tabanlı tasarım](#nesne-tabanlı-tasarım)
7. [Uygulamanın tanıtımı](#uygulamanın-tanıtımı)
8. [Yapay zekâ](#yapay-zekâ)
9. [Kurulum ve çalıştırma](#kurulum-ve-çalıştırma)
10. [Testler](#testler)
11. [Bilinen eksikler](#bilinen-eksikler)
12. [Yapay zekâ kullanımı](#yapay-zekâ-kullanımı)

## Projenin amacı

Küçük ve orta ölçekli işletmelerde giriş-çıkış, vardiya, izin ve bordro çoğu zaman ayrı dosyalarda tutulur. Bu proje bu işleri tek uygulamada birleştirir. Bir giriş-çıkış kaydı aynı veriden puantaja, fazla mesaiye ve bordroya yansır.

Dersin kavramları bu konu üzerinde uygulanmıştır. Tam zamanlı, saatlik ve stajyer personelin ücreti farklı hesaplanır; bu fark kalıtım ve çok biçimlilikle çözülmüştür.

## Yönerge gereksinimlerinin karşılığı

| Yönergede istenen | Projedeki karşılığı |
|---|---|
| C# masaüstü uygulaması | .NET 10, Windows Forms |
| DevExpress arayüzü | Tablo, grafik, takvim, sihirbaz ve rapor bileşenleri |
| Access dışında veritabanı | SQL Server LocalDB, [18 ilişkili tablo](#veritabanı) |
| Ekleme, listeleme, güncelleme, silme | Ortak [`SqlDepo<T>`](PersonelTakip/PersonelTakip.Data/SqlDepo.cs) sınıfı |
| Nesne tabanlı programlama | [Sınıf yapısı ve ilkeler](#nesne-tabanlı-tasarım) |
| Katmanlı yapı | [Arayüz, iş kuralları ve veri erişimi ayrı projelerde](#mimari) |
| Girdi doğrulama ve hata mesajları | `IsKuraliException` ve ekranda Türkçe uyarılar |
| Yapay zekâ | [Asistan, Dönem Analizi ve metin komutları](#yapay-zekâ) |
| Raporlama ve dışa aktarma | PDF ve Excel; [örnek çıktılar](teslim/ciktilar) |
| Yazılı rapor | [PDF olarak aç](teslim/NTP-Rapor-Personel-Takip.pdf), [Word dosyası](teslim/NTP-Rapor-Personel-Takip.docx) |

## Teknolojiler

| Teknoloji | Kullanım amacı |
|---|---|
| C#, .NET 10, Windows Forms | Uygulama |
| DevExpress WinForms 26.1.6 | Arayüz, tablolar, grafikler ve raporlar |
| SQL Server LocalDB, ADO.NET | Veritabanı ve parametreli SQL sorguları |
| Anthropic SDK, Microsoft.Extensions.AI | Yapay zekâ bağlantıları |
| ZXing.Net | QR kod okuma |
| xUnit | Birim testleri |
| Inno Setup 6 | Kurulum dosyası |

## Mimari

```mermaid
flowchart LR
    UI["PersonelTakip.UI<br/>Formlar, ekranlar, raporlar"] --> Core["PersonelTakip.Core<br/>Varlıklar, iş kuralları, yapay zekâ araçları"]
    UI --> Data["PersonelTakip.Data<br/>Veritabanı ve depo sınıfları"]
    Data --> Core
    Data --> DB[("SQL Server LocalDB")]
    Tests["PersonelTakip.Tests<br/>Birim testleri"] --> Core
```

- **UI** yalnızca ekranı yönetir; iş kuralı içermez.
- **Core** varlıkları ve kuralları tutar. Veritabanını tanımaz, yalnızca [`IDepo<T>`](PersonelTakip/PersonelTakip.Core/IDepo.cs) arayüzünü bilir.
- **Data** bu arayüzü SQL Server için uygular.
- **Tests** kuralları veritabanı olmadan dener.

## Veritabanı

Veritabanı ve tablolar ilk açılışta [`Veritabani`](PersonelTakip/PersonelTakip.Data/Veritabani.cs) sınıfı tarafından oluşturulur. 18 tablo, 16 yabancı anahtarla birbirine bağlıdır.

![Veritabanı ER diyagramı](docs/gorseller/er-diyagrami.png)

- Merkezde `Personel` tablosu vardır; izin, giriş-çıkış, mesai, vardiya ve zimmet kayıtları ona bağlanır.
- Üç personel türü tek tabloda tutulur, `Tur` kolonu hangi sınıfın üretileceğini belirler.
- Değerler SQL metnine eklenmez, parametreyle gönderilir. Bu, SQL enjeksiyonunu önler.
- Şifrelerin kendisi değil, PBKDF2 (SHA-256) özeti saklanır.

## Nesne tabanlı tasarım

```mermaid
classDiagram
    class Varlik {
        <<abstract>>
    }
    class Personel {
        <<abstract>>
        +MaasHesapla() decimal*
        +FazlaMesaiUcreti(dakika) decimal
        +YillikIzinHakki(tarih) int
    }
    class PuantajliPersonel {
        <<abstract>>
        #UcretHesapla(miktar) decimal*
    }
    Varlik <|-- Personel
    Personel <|-- TamZamanliPersonel
    Personel <|-- PuantajliPersonel
    PuantajliPersonel <|-- SaatlikPersonel
    PuantajliPersonel <|-- Stajyer
```

| İlke | Projedeki karşılığı |
|---|---|
| **Soyutlama** | `Varlik`, `Personel` ve `Izin` soyut sınıflardır |
| **Kapsülleme** | Doğrulama sınıfın içindedir; boş ad veya negatif ücret nesneye giremez |
| **Kalıtım** | Personel türleri ortak alanları `Personel` sınıfından alır |
| **Çok biçimlilik** | `MaasHesapla()` her personel türünde farklı çalışır |
| **Arayüz ve generic** | Servisler verilere `IDepo<T>` üzerinden erişir |
| **Fabrika deseni** | `PersonelFabrikasi`, türe göre doğru nesneyi üretir |
| **İstisna yönetimi** | İş kuralı ihlali `IsKuraliException` ile bildirilir; ekran bunu anlaşılır bir uyarıya çevirir |
| **Koleksiyonlar** | Kayıtlar `List<T>`, kolon değerleri `Dictionary<string, object?>` ile taşınır |

### Çok biçimliliğe örnek

Bordro, personelin türünü sormaz; her nesne kendi hesabını yapar.

```csharp
// TamZamanliPersonel: aylık ücret sabittir
public override decimal MaasHesapla() => BirimUcret;

// SaatlikPersonel: 180 saatin üstü yüzde 50 zamlı ödenir
protected override decimal UcretHesapla(decimal saat)
{
    var normalSaat = Math.Min(saat, AylikNormalSaat);
    var fazlaSaat = saat - normalSaat;
    return BirimUcret * (normalSaat + fazlaSaat * FazlaMesaiKatsayisi);
}

// Stajyer: çalıştığı gün kadar ücret alır
protected override decimal UcretHesapla(decimal gun) => BirimUcret * gun;
```

## Uygulamanın tanıtımı

### Özellikler

| Alan | Neler yapılır |
|---|---|
| **Personel ve özlük** | Personel kaydı, yedi adımlı yeni personel sihirbazı, özlük bilgileri, belgeler |
| **Çalışma takibi** | QR kodla giriş-çıkış, mola, vardiya planı, izin, izin takvimi, mesai, puantaj |
| **Bordro** | Brütten nete hesap, yasal kesintiler, işveren maliyeti, bordro fişi |
| **Zimmet** | Demirbaş kaydı, teslim, iade, zimmet tutanağı |
| **Güvenlik** | Yedi görev rolü, cihaz onayı, konum denetimi, şüpheli işlem takibi |
| **Raporlama** | Özet paneli, grafikler, PDF ve Excel çıktıları |
| **Entegrasyon** | Yalnızca aynı bilgisayardan erişilen REST API, imzalı webhook |

Uygulamanın ürettiği örnek PDF'ler [teslim/ciktilar](teslim/ciktilar) klasöründedir.

### Ekran görüntüleri

Görüntülerdeki kişiler, uygulamanın ürettiği örnek verilerdir.

| Giriş-çıkış | Vardiya planı |
|---|---|
| ![Giriş-çıkış ekranı](docs/gorseller/giris-cikis.png) | ![Vardiya planı ekranı](docs/gorseller/vardiya-plani.png) |
| **Bordro** | **Raporlar** |
| ![Bordro ekranı](docs/gorseller/bordro.png) | ![Raporlar ekranı](docs/gorseller/raporlar.png) |
| **Şube konumu ve izinli alan** | **Dönem Analizi** |
| ![Şube ayarları ekranı](docs/gorseller/sube-ayarlari.png) | ![Dönem Analizi ekranı](docs/gorseller/donem-analizi.png) |

### Roller ve yetkiler

| Rol | Eriştiği kayıtlar | Başlıca işleri |
|---|---|---|
| Yönetici | Herkes | Bütün işlemler, tanımlar ve ayarlar |
| İnsan kaynakları | Herkes | Personel, özlük, onaylar, zimmet, bordro ve hesaplar |
| Muhasebe | Herkes | Ücret, puantaj ve bordroyu yalnızca okur |
| Şube müdürü | Kendi şubesi | Personel, onaylar, vardiya, zimmet ve bordro |
| Departman müdürü | Kendi departmanı | İzin ve mesai onayı, vardiya, puantaj |
| Vardiya amiri | Kendi şubesi | Giriş-çıkış düzeltme, vardiya, puantaj |
| Personel | Kendisi | Kendi giriş-çıkışı, talepleri ve bordrosu |

Yetki yalnızca ekranda gizlenmez, veri katmanında da uygulanır. Ayrıntılı tablo: [docs/yetki-rolleri.md](docs/yetki-rolleri.md)

## Yapay zekâ

<img src="docs/gorseller/asistan.png" alt="Asistan sohbet penceresi" width="280" align="right">

- **Asistan:** "Bu ay en çok geç kalan 5 kişi kim?" gibi soruları kayıtlara bakarak yanıtlar. Yalnızca okur ve kullanıcının yetkisini aşamaz.
- **Dönem Analizi:** devamsızlık, geç kalma, mola aşımı, şüpheli kayıt ve fazla mesai sınırını kurallarla bulur. Yapay zekâ yalnızca bu bulguları yönetici raporuna dönüştürür.
- **Metin komutları:** metin kutularında düzeltme, kısaltma, özetleme ve çeviri.

Claude, Grok veya bilgisayarda çalışan Ollama kullanılabilir.

**Gizlilik:** Veri bilgisayarın dışına gönderilmeden önce kullanıcıdan onay alınır. TC kimlik numarası ve IBAN gönderilmez.

<br clear="both">

## Kurulum ve çalıştırma

### Gereksinimler

- Windows 10 veya 11
- Visual Studio 2026 ve .NET 10 SDK
- [SQL Server LocalDB](https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb)
- DevExpress 26.1 (lisanslı veya deneme sürümü)

### Çalıştırma

1. Depoyu indirin:

   ```powershell
   git clone https://github.com/AkinAgacbacak/PersonelTakip.git
   ```

2. `PersonelTakip/PersonelTakip.slnx` dosyasını Visual Studio ile açın.
3. `PersonelTakip.UI` projesini başlangıç projesi yapın ve F5 tuşuna basın.
4. Veritabanı otomatik oluşturulur. İlk yönetici hesabını belirleyin.
5. Özet Paneli'ndeki **Örnek Veriyi Tamamla** düğmesiyle örnek kayıtları yükleyin.

<details>
<summary><b>Yapay zekâ ayarı (isteğe bağlı)</b></summary>

Uygulama yapay zekâ olmadan da çalışır. Yönetici, **Yapay Zekâ** ekranından sağlayıcıyı seçer.

| Sağlayıcı | Anahtar dosyası | Ortam değişkeni |
|---|---|---|
| Claude | `%USERPROFILE%\.personel-takip\claude.txt` | `ANTHROPIC_API_KEY` |
| Grok | `%USERPROFILE%\.personel-takip\grok.txt` | `XAI_API_KEY` |
| Ollama (yerel) | gerekmez | gerekmez |

API anahtarını depoya eklemeyin.

</details>

<details>
<summary><b>Kurulum dosyası hazırlama</b></summary>

[kurulum/PersonelTakip.iss](kurulum/PersonelTakip.iss), Inno Setup 6 betiğidir. Depo kökünde şu iki komut çalıştırılır; `ISCC.exe`, Inno Setup klasöründedir:

```powershell
dotnet publish PersonelTakip/PersonelTakip.UI -c Release -r win-x64 --self-contained true -p:DebugType=none -p:SatelliteResourceLanguages=tr -o kurulum/yayin
ISCC.exe kurulum/PersonelTakip.iss
```

Sonuç: `kurulum/cikti/PersonelTakipKurulum.exe`. Dosya .NET çalışma ortamını içerir. Kurulan bilgisayarda SQL Server LocalDB bulunmalıdır. Kaldırma işlemi veritabanını silmez.

</details>

## Testler

```powershell
dotnet test PersonelTakip/PersonelTakip.Tests
```

146 birim testi vardır ve tamamı başarılıdır.

## Bilinen eksikler

- Telefon uygulaması yoktur; kişisel QR kod masaüstü uygulamasında gösterilir.
- Asistan kayıt eklemez, değiştirmez ve onay vermez.
- DevExpress deneme sürümüyle üretilen PDF'lerde uyarı yazısı bulunur.

## Yapay zekâ kullanımı

Kod geliştirme ve raporlama sırasında yapay zekâ yardımcısı olarak Claude Code kullanılmıştır.
