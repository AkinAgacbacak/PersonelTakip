# Personel Takip Uygulaması

Personel kaydı, giriş-çıkış, izin, mesai, vardiya, özlük, zimmet ve bordro işlemlerini tek uygulamada toplayan bir Windows masaüstü uygulamasıdır. Fırat Üniversitesi Yazılım Mühendisliği Bölümü, YMH219 Nesne Tabanlı Programlama dersi için geliştirilmiştir.

**Geliştiren:** 250542018 Akın Ağaçbacak

![Özet paneli](docs/gorseller/ozet.png)

## Özellikler

- **Personel ve özlük:** personel kaydı, yeni personel sihirbazı, özlük bilgileri ve belgeler
- **Çalışma takibi:** QR kodla giriş-çıkış, mola, vardiya planı, izin, izin takvimi, mesai ve puantaj
- **Bordro:** brütten nete hesap, yasal kesintiler, işveren maliyeti ve bordro fişi
- **Zimmet:** demirbaş kaydı, teslim, iade ve zimmet tutanağı
- **Güvenlik:** yedi görev rolü, cihaz onayı, konum denetimi ve şüpheli işlem takibi
- **Raporlama:** özet paneli, grafikler, PDF ve Excel çıktıları
- **Entegrasyon:** yalnızca aynı bilgisayardan erişilen REST API ve imzalı webhook

### Yapay zekâ

- **Asistan:** kayıtlarla ilgili soruları yanıtlar. Yalnızca okur ve kullanıcının yetkisini aşamaz.
- **Dönem Analizi:** devamsızlık, geç kalma, mola aşımı, şüpheli kayıt ve fazla mesai sınırını kurallarla bulur. Yapay zekâ yalnızca bu bulguları rapora dönüştürür.
- **Metin komutları:** metin kutularında düzeltme, kısaltma, özetleme ve çeviri.

Claude, Grok veya bilgisayarda çalışan Ollama kullanılabilir. Veri bilgisayarın dışına gönderilmeden önce kullanıcıdan onay alınır. TC kimlik numarası ve IBAN gönderilmez.

| Dönem Analizi | Asistan |
|---|---|
| ![Dönem Analizi](docs/gorseller/donem-analizi.png) | ![Asistan](docs/gorseller/asistan.png) |

Ekran görüntülerindeki kişiler örnek veridir.

## Teknolojiler

| Teknoloji | Kullanım amacı |
|---|---|
| C#, .NET 10, Windows Forms | Uygulama |
| DevExpress WinForms 26.1.6 | Arayüz, tablolar, grafikler ve raporlar |
| SQL Server LocalDB, ADO.NET | Veritabanı ve parametreli SQL sorguları |
| Anthropic SDK, Microsoft.Extensions.AI | Yapay zekâ bağlantıları |
| ZXing.Net | QR kod üretme ve okuma |
| xUnit | Birim testleri |

## Kurulum ve çalıştırma

Gereksinimler:

- Windows 10 veya 11
- Visual Studio 2026 ve .NET 10 SDK
- SQL Server LocalDB
- DevExpress 26.1 (lisanslı veya deneme sürümü)

Adımlar:

1. Depoyu indirin.
2. `PersonelTakip/PersonelTakip.slnx` dosyasını Visual Studio ile açın.
3. `PersonelTakip.UI` projesini başlangıç projesi yapın ve F5 tuşuna basın.
4. İlk açılışta veritabanı otomatik oluşturulur ve ilk yönetici hesabı istenir.
5. Denemek için Özet Paneli'ndeki "Örnek Veriyi Tamamla" düğmesiyle örnek kayıtlar yüklenebilir.

### Kurulum dosyası hazırlama

`kurulum/PersonelTakip.iss`, Inno Setup 6 betiğidir. Depo kökünde şu iki komut çalıştırılır; `ISCC.exe`, Inno Setup klasöründedir:

```powershell
dotnet publish PersonelTakip/PersonelTakip.UI -c Release -r win-x64 --self-contained true -p:DebugType=none -p:SatelliteResourceLanguages=tr -o kurulum/yayin
ISCC.exe kurulum/PersonelTakip.iss
```

Sonuç: `kurulum/cikti/PersonelTakipKurulum.exe`. Dosya .NET çalışma ortamını içerir. Kurulan bilgisayarda SQL Server LocalDB bulunmalıdır. Kaldırma işlemi veritabanını silmez.

### Yapay zekâ ayarı (isteğe bağlı)

Uygulama yapay zekâ olmadan da çalışır. Yönetici, "Yapay Zekâ" ekranından sağlayıcıyı seçer.

| Sağlayıcı | Anahtar dosyası | Ortam değişkeni |
|---|---|---|
| Claude | `%USERPROFILE%\.personel-takip\claude.txt` | `ANTHROPIC_API_KEY` |
| Grok | `%USERPROFILE%\.personel-takip\grok.txt` | `XAI_API_KEY` |
| Ollama (yerel) | gerekmez | gerekmez |

API anahtarını depoya eklemeyin.

## Testler

```powershell
dotnet test PersonelTakip/PersonelTakip.Tests
```

146 birim testi vardır.

## Proje yapısı

| Proje | İçerik |
|---|---|
| `PersonelTakip.Core` | Varlıklar, iş kuralları, servisler ve yapay zekâ araçları |
| `PersonelTakip.Data` | Veritabanı oluşturma ve depo sınıfları |
| `PersonelTakip.UI` | Formlar, ekranlar ve raporlar |
| `PersonelTakip.Tests` | Birim testleri |

Soyut `Personel` sınıfından türeyen personel türleri maaşı kendi kuralına göre hesaplar. Servisler veritabanına doğrudan değil, `IDepo<T>` arayüzü üzerinden erişir.

## Bilinen eksikler

- Telefon uygulaması yoktur; kişisel QR kod masaüstü uygulamasında gösterilir.
- Asistan kayıt eklemez, değiştirmez ve onay vermez.
- DevExpress deneme sürümüyle üretilen PDF'lerde uyarı yazısı bulunur.

## Yapay zekâ kullanımı

Kod geliştirme ve raporlama sırasında yapay zekâ yardımcısı olarak Claude Code kullanılmıştır.
