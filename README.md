# Personel Takip Uygulaması

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![C#](https://img.shields.io/badge/C%23-Windows%20Forms-239120) ![DevExpress](https://img.shields.io/badge/DevExpress-26.1-FF7200)
![SQL Server LocalDB](https://img.shields.io/badge/SQL%20Server-LocalDB-CC2927) ![Testler](https://img.shields.io/badge/birim%20testi-146-2E7D32)

Personel kaydından net bordroya kadar bütün süreci tek uygulamada toplayan Windows masaüstü uygulaması. Giriş-çıkış QR kodla alınır; vardiya, izin ve tatillerle birleşerek puantaja ve bordroya dönüşür.

| Geliştiren | 250542018 Akın Ağaçbacak |
|---|---|
| **Ders** | YMH219 Nesne Tabanlı Programlama |
| **Kurum** | Fırat Üniversitesi, Teknoloji Fakültesi, Yazılım Mühendisliği |
| **Proje raporu** | [NTP-Rapor-Personel-Takip.docx](teslim/NTP-Rapor-Personel-Takip.docx) |

![Özet paneli](docs/gorseller/ozet.png)

## İçindekiler

- [Özellikler](#özellikler)
- [Ekran görüntüleri](#ekran-görüntüleri)
- [Yapay zekâ](#yapay-zekâ)
- [Roller ve yetkiler](#roller-ve-yetkiler)
- [Nesne tabanlı tasarım](#nesne-tabanlı-tasarım)
- [Mimari ve veritabanı](#mimari-ve-veritabanı)
- [Kurulum ve çalıştırma](#kurulum-ve-çalıştırma)
- [Testler](#testler)
- [Bilinen eksikler](#bilinen-eksikler)

## Özellikler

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

## Ekran görüntüleri

Görüntülerdeki kişiler, uygulamanın ürettiği örnek verilerdir.

| Giriş-çıkış | Vardiya planı |
|---|---|
| ![Giriş-çıkış ekranı](docs/gorseller/giris-cikis.png) | ![Vardiya planı ekranı](docs/gorseller/vardiya-plani.png) |
| **Bordro** | **Raporlar** |
| ![Bordro ekranı](docs/gorseller/bordro.png) | ![Raporlar ekranı](docs/gorseller/raporlar.png) |
| **Şube konumu ve izinli alan** | **Dönem Analizi** |
| ![Şube ayarları ekranı](docs/gorseller/sube-ayarlari.png) | ![Dönem Analizi ekranı](docs/gorseller/donem-analizi.png) |

## Yapay zekâ

<img src="docs/gorseller/asistan.png" alt="Asistan sohbet penceresi" width="280" align="right">

- **Asistan:** "Bu ay en çok geç kalan 5 kişi kim?" gibi soruları kayıtlara bakarak yanıtlar. Yalnızca okur ve kullanıcının yetkisini aşamaz.
- **Dönem Analizi:** devamsızlık, geç kalma, mola aşımı, şüpheli kayıt ve fazla mesai sınırını kurallarla bulur. Yapay zekâ yalnızca bu bulguları yönetici raporuna dönüştürür.
- **Metin komutları:** metin kutularında düzeltme, kısaltma, özetleme ve çeviri.

Claude, Grok veya bilgisayarda çalışan Ollama kullanılabilir.

**Gizlilik:** Veri bilgisayarın dışına gönderilmeden önce kullanıcıdan onay alınır. TC kimlik numarası ve IBAN gönderilmez.

<br clear="both">

## Roller ve yetkiler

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
| **Kapsülleme** | Kurallar sınıfın içindedir; hatalı değer `IsKuraliException` ile reddedilir |
| **Kalıtım** | Personel türleri ortak alanları `Personel` sınıfından alır |
| **Çok biçimlilik** | `MaasHesapla()` her personel türünde farklı çalışır |
| **Arayüz ve generic** | Servisler verilere `IDepo<T>` üzerinden erişir |
| **Fabrika deseni** | `PersonelFabrikasi`, türe göre doğru nesneyi üretir |

Çok biçimliliğe örnek:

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

## Mimari ve veritabanı

```mermaid
flowchart LR
    UI["PersonelTakip.UI<br/>Formlar, ekranlar, raporlar"] --> Core["PersonelTakip.Core<br/>Varlıklar, iş kuralları, yapay zekâ araçları"]
    UI --> Data["PersonelTakip.Data<br/>Veritabanı ve depo sınıfları"]
    Data --> Core
    Data --> DB[("SQL Server LocalDB")]
    Tests["PersonelTakip.Tests<br/>Birim testleri"] --> Core
```

| Teknoloji | Kullanım amacı |
|---|---|
| C#, .NET 10, Windows Forms | Uygulama |
| DevExpress WinForms 26.1.6 | Arayüz, tablolar, grafikler ve raporlar |
| SQL Server LocalDB, ADO.NET | Veritabanı ve parametreli SQL sorguları |
| Anthropic SDK, Microsoft.Extensions.AI | Yapay zekâ bağlantıları |
| ZXing.Net | QR kod okuma |
| xUnit | Birim testleri |
| Inno Setup 6 | Kurulum dosyası |

<details>
<summary><b>Veritabanı ER diyagramı (18 tablo)</b></summary>

![Veritabanı ER diyagramı](docs/gorseller/er-diyagrami.png)

</details>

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
