using PersonelTakip.Core;
using PersonelTakip.Core.YapayZeka;

namespace PersonelTakip.Tests;

public class YapayZekaTestleri
{
    private static readonly DateTime Pazartesi = new(2026, 11, 30);
    private static readonly DateTime Cuma = Pazartesi.AddDays(4);

    private readonly Depolar _d = BellekDeposu.Depolar();
    private readonly string _klasor = Path.Combine(Path.GetTempPath(), "ptk-test-" + Guid.NewGuid().ToString("N"));
    private readonly Departman _satis = new() { Ad = "Satış" };
    private readonly Departman _depo = new() { Ad = "Depo" };

    public YapayZekaTestleri()
    {
        _d.Departmanlar.Ekle(_satis);
        _d.Departmanlar.Ekle(_depo);
    }

    private Personel Kisi(string ad, Departman departman)
    {
        var p = new TamZamanliPersonel { Ad = ad, Soyad = "Test", BirimUcret = 30000, IseGirisTarihi = new(2020, 1, 1), Departman = departman };
        _d.Personeller.Ekle(p);
        var v = new Vardiya { Ad = "Gündüz" };
        _d.Vardiyalar.Ekle(v);
        _d.Atamalar.Ekle(new VardiyaAtama(p, v, new(2026, 1, 1)));
        return p;
    }

    private void Calisti(Personel p, DateTime gun) => _d.GirisCikislar.Ekle(new GirisCikis(p, gun.AddHours(9), gun.AddHours(18), 60));

    private AsistanAraclari Araclar(Kullanici k) => new(_d.Yetkili(k), k, () => Cuma.AddDays(3));

    [Fact]
    public void Pazartesi_ve_cuma_devamsizligi_oruntu_olarak_isaretlenir()
    {
        var p = Kisi("Ali", _satis);
        for (var g = Pazartesi.AddDays(1); g < Cuma; g = g.AddDays(1)) Calisti(p, g);

        var yonetici = new Kullanici("admin", Rol.Yonetici);
        var bulgular = Araclar(yonetici).Bul(Pazartesi, Cuma);

        var devamsizlik = Assert.Single(bulgular, a => a.Tur == "Devamsızlık");
        Assert.Equal(AnomaliOnemi.Dikkat, devamsizlik.Onem);
        Assert.Contains("2 gün", devamsizlik.Aciklama);
        Assert.Contains(bulgular, a => a.Tur == "Devamsızlık örüntüsü" && a.AdSoyad == "Ali Test");
    }

    [Fact]
    public void Tam_devam_eden_icin_bulgu_cikmaz()
    {
        var p = Kisi("Ayşe", _satis);
        for (var g = Pazartesi; g <= Cuma; g = g.AddDays(1)) Calisti(p, g);
        Assert.Empty(Araclar(new Kullanici("admin", Rol.Yonetici)).Bul(Pazartesi, Cuma));
    }

    [Theory]
    [InlineData(2, null)]
    [InlineData(3, AnomaliOnemi.Dikkat)]
    [InlineData(4, AnomaliOnemi.Dikkat)]
    [InlineData(5, AnomaliOnemi.Kritik)]
    public void Gec_kalma_uc_gunde_dikkat_bes_gunde_kritik(int gecGun, AnomaliOnemi? beklenen)
    {
        var p = Kisi("Ece", _satis);
        for (var i = 0; i < 5; i++)
        {
            var gun = Pazartesi.AddDays(i);
            _d.GirisCikislar.Ekle(new GirisCikis(p, gun.AddHours(i < gecGun ? 10 : 9), gun.AddHours(18), 60));
        }

        var gec = Araclar(new Kullanici("admin", Rol.Yonetici)).Bul(Pazartesi, Cuma).SingleOrDefault(a => a.Tur == "Geç kalma");

        Assert.Equal(beklenen, gec?.Onem);
        if (gec is null) return;
        Assert.Equal("Ece Test", gec.AdSoyad);
        Assert.Contains($"5 günün {gecGun} gününde", gec.Aciklama);
    }

    [Fact]
    public void Supheli_kayit_bulgu_olur()
    {
        var p = Kisi("Can", _satis);
        for (var g = Pazartesi; g <= Cuma; g = g.AddDays(1)) Calisti(p, g);
        var kayit = _d.GirisCikislar.HepsiniGetir().First();
        kayit.SupheEkle("Konum dışı");

        var bulgu = Assert.Single(Araclar(new Kullanici("admin", Rol.Yonetici)).Bul(Pazartesi, Cuma));
        Assert.Equal("Şüpheli giriş-çıkış", bulgu.Tur);
    }

    [Fact]
    public void Departman_muduru_baska_departmani_ve_ucreti_goremez()
    {
        var mudur = Kisi("Mert", _satis);
        Kisi("Selin", _satis);
        Kisi("Deniz", _depo);
        var araclar = Araclar(new Kullanici("mert", Rol.DepartmanYoneticisi, mudur));

        var json = System.Text.Json.JsonSerializer.Serialize(araclar.PersonelAra());
        Assert.Contains("Selin", json);
        Assert.DoesNotContain("Deniz", json);
        // Bordro yetkisi yok: yalnızca kendi ücreti görünür.
        Assert.Single(System.Text.Json.JsonDocument.Parse(json).RootElement.EnumerateArray(),
            e => e.GetProperty("AylikBrut").ValueKind == System.Text.Json.JsonValueKind.Number);
    }

    [Fact]
    public void Personel_baskasinin_iznini_ve_anomalileri_goremez()
    {
        var ben = Kisi("Ece", _satis);
        Kisi("Ece2 Komşu", _satis);
        var araclar = Araclar(new Kullanici("ece", Rol.Personel, ben));

        Assert.IsType<string>(araclar.Anomaliler("30.11.2026", "04.12.2026"));
        Assert.IsType<string>(araclar.BekleyenTalepler());
        Assert.IsNotType<string>(araclar.IzinDurumu());
        // Personel rolü başkasını hiç göremez: ne izni ne de adının var olduğu söylenir.
        var yanit = System.Text.Json.JsonSerializer.Serialize(araclar.IzinDurumu("Komşu"));
        Assert.DoesNotContain("KalanYillik", yanit);
        Assert.DoesNotContain("Ece2", yanit);
    }

    [Fact]
    public void Puantaj_yetkisi_olmayan_yalnizca_kendi_gunlerini_alir()
    {
        var ben = Kisi("Efe", _satis);
        Kisi("Ada", _satis);
        var gunler = Araclar(new Kullanici("efe", Rol.Personel, ben)).PuantajGunleri(Pazartesi, Cuma);
        Assert.All(gunler, g => Assert.Equal(ben.Id, g.Personel.Id));
    }

    [Theory]
    [InlineData("2026/12/01")]
    [InlineData("dün")]
    public void Anlasilmayan_tarih_modele_acik_hata_doner(string tarih)
    {
        var araclar = Araclar(new Kullanici("admin", Rol.Yonetici));
        Assert.Contains("gg.aa.yyyy", Assert.Throws<ArgumentException>(() => araclar.PuantajOzeti(tarih, "04.12.2026")).Message);
    }

    [Fact]
    public void Uc_aydan_uzun_aralik_reddedilir()
    {
        var araclar = Araclar(new Kullanici("admin", Rol.Yonetici));
        Assert.Throws<ArgumentException>(() => araclar.PuantajOzeti("01.01.2026", "01.06.2026"));
    }

    [Theory]
    [InlineData(YzSaglayici.Grok, "http://api.x.ai/v1", false)]
    [InlineData(YzSaglayici.Grok, "https://api.x.ai/v1", true)]
    [InlineData(YzSaglayici.Claude, "http://api.anthropic.com", false)]
    [InlineData(YzSaglayici.Claude, "https://api.anthropic.com", true)]
    [InlineData(YzSaglayici.Ollama, "http://localhost:11434/v1", true)]
    [InlineData(YzSaglayici.Ollama, "http://10.0.0.5:11434/v1", false)]
    public void Sifresiz_uzak_adres_kaydedilmez(YzSaglayici s, string adres, bool gecerli)
    {
        var ayarlar = new AyarServisi(_d.Ayarlar);
        var ayar = YapayZekaAyarlari.Varsayilan(s) with { Adres = adres };
        if (gecerli)
        {
            ayar.Yaz(ayarlar);
            Assert.Equal(ayar, YapayZekaAyarlari.Oku(ayarlar, _klasor));
        }
        else Assert.Throws<IsKuraliException>(() => ayar.Yaz(ayarlar));
    }

    [Fact]
    public void Yerel_ollama_veriyi_disari_gondermez()
    {
        Assert.False(YapayZekaAyarlari.Varsayilan(YzSaglayici.Ollama).DisaGider);
        Assert.True(YapayZekaAyarlari.Varsayilan(YzSaglayici.Grok).DisaGider);
        Assert.False(YapayZekaAyarlari.Varsayilan(YzSaglayici.Grok).Hazir || Environment.GetEnvironmentVariable(YapayZekaAyarlari.GrokOrtamDegiskeni) is not null);
    }

    [Fact]
    public void Anahtar_dosyadan_okunur_ve_veritabanina_yazilmaz()
    {
        Directory.CreateDirectory(_klasor);
        try
        {
            var ayarlar = new AyarServisi(_d.Ayarlar);
            Assert.Equal(YzSaglayici.Kapali, YapayZekaAyarlari.Oku(ayarlar, _klasor).Saglayici);

            File.WriteAllText(AnahtarDosyasi.Yol(YzSaglayici.Claude, _klasor), "# açıklama\r\n\r\n  test-anahtar  \r\n");
            // Sağlayıcı seçilmemişken anahtar dosyası Claude'u kendiliğinden açar.
            var ayar = YapayZekaAyarlari.Oku(ayarlar, _klasor);
            Assert.Equal((YzSaglayici.Claude, "test-anahtar", true), (ayar.Saglayici, ayar.Anahtar, ayar.Hazir));

            ayar.Yaz(ayarlar);
            Assert.DoesNotContain(_d.Ayarlar.HepsiniGetir(), a => a.Deger.Contains("test-anahtar"));

            YapayZekaAyarlari.Kapali.Yaz(ayarlar);
            Assert.Equal(YzSaglayici.Kapali, YapayZekaAyarlari.Oku(ayarlar, _klasor).Saglayici);
        }
        finally
        {
            Directory.Delete(_klasor, true);
        }
    }
}
