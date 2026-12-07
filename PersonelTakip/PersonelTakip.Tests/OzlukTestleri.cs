using PersonelTakip.Core;

namespace PersonelTakip.Tests;

public class OzlukTestleri
{
    private static readonly DateTime Bugun = new(2026, 12, 7);

    private readonly Depolar _d = BellekDeposu.Depolar();
    private OzlukServisi Servis => new(_d);

    private Personel Kisi(string ad)
    {
        var p = new TamZamanliPersonel { Ad = ad, Soyad = "Test", BirimUcret = 22500, IseGirisTarihi = new(2020, 1, 1) };
        _d.Personeller.Ekle(p);
        return p;
    }

    [Theory]
    [InlineData("10000000146", true)] // Bilinen test numarası.
    [InlineData("10000000147", false)] // Son hane yanlış.
    [InlineData("00000000146", false)] // İlk hane sıfır.
    [InlineData("1000000014", false)] // On hane.
    [InlineData("1000000014a", false)]
    public void Tc_kimlik_algoritmasi(string no, bool gecerli) => Assert.Equal(gecerli, TcKimlik.Gecerli(no));

    [Fact]
    public void Tamamlanan_numara_gecerlidir_gecersiz_numara_kaydedilmez()
    {
        Assert.Equal("10000000146", TcKimlik.Tamamla("100000001"));
        Assert.Throws<ArgumentException>(() => new Ozluk { Personel = Kisi("A"), TcKimlikNo = "12345678901" });
        Assert.Equal("", new Ozluk { Personel = Kisi("B"), TcKimlikNo = "  " }.TcKimlikNo);
    }

    [Fact]
    public void Ozluk_kisi_basina_tektir_ve_ayni_tc_iki_kiside_olamaz()
    {
        var a = Kisi("A");
        Servis.Kaydet(new Ozluk { Personel = a, TcKimlikNo = "10000000146", Telefon = "1" });
        Servis.Kaydet(new Ozluk { Personel = a, TcKimlikNo = "10000000146", Telefon = "2" });
        Assert.Single(_d.Ozlukler.HepsiniGetir()); // İkinci kayıt yeni satır değil, güncellemedir.

        var hata = Assert.Throws<IsKuraliException>(() => Servis.Kaydet(new Ozluk { Personel = Kisi("B"), TcKimlikNo = "10000000146" }));
        Assert.Contains("başka bir personelde", hata.Message);
    }

    [Fact]
    public void Belge_boyut_siniri_ve_bitis_uyarisi_bir_kez_duser()
    {
        var p = Kisi("A");
        Assert.Throws<IsKuraliException>(() => Servis.BelgeEkle(p, BelgeTuru.Diger, "bos.pdf", [], null));
        Assert.Throws<IsKuraliException>(() =>
            Servis.BelgeEkle(p, BelgeTuru.Diger, "buyuk.pdf", new byte[PersonelBelgesi.EnBuyukBoyut + 1], null));

        Servis.BelgeEkle(p, BelgeTuru.SaglikRaporu, @"C:\x\rapor.pdf", [1, 2, 3], Bugun.AddDays(20));
        Servis.BelgeEkle(p, BelgeTuru.Kimlik, "kimlik.jpg", [1], Bugun.AddDays(-1));
        Servis.BelgeEkle(p, BelgeTuru.Sozlesme, "sozlesme.pdf", [1], null);
        Servis.BelgeEkle(p, BelgeTuru.Diploma, "uzak.pdf", [1], Bugun.AddDays(31));

        Assert.Equal(["kimlik.jpg", "rapor.pdf"], Servis.SuresiDolanlar(Bugun).Select(b => b.DosyaAdi));
        Assert.Equal(2, Servis.BelgeUyarilariniOlustur(Bugun));
        // Ertesi gün eskiler tekrar düşmez; yalnızca 30 gün penceresine yeni giren uzak.pdf düşer.
        Assert.Equal(1, Servis.BelgeUyarilariniOlustur(Bugun.AddDays(1)));
        Assert.Equal(0, Servis.BelgeUyarilariniOlustur(Bugun.AddDays(1)));
        var bildirimler = _d.Bildirimler.HepsiniGetir();
        Assert.All(bildirimler, b => Assert.Null(b.Alici)); // Yöneticiye gider.
        Assert.Contains(bildirimler, b => b.Baslik == "Belgenin süresi doldu");
        Assert.Contains(bildirimler, b => b.Baslik == "Belgenin süresi 20 gün sonra doluyor");
        Assert.Equal(3, bildirimler.Count);
    }

    [Fact]
    public void Personel_ozluk_ve_belge_goremez()
    {
        var p = Kisi("A");
        Servis.Kaydet(new Ozluk { Personel = p, TcKimlikNo = "10000000146" });
        Servis.BelgeEkle(p, BelgeTuru.Kimlik, "kimlik.jpg", [1], null);
        var kendi = _d.Yetkili(new Kullanici("a", Rol.Personel, p));
        Assert.Empty(kendi.Ozlukler.HepsiniGetir());
        Assert.Empty(kendi.Belgeler.HepsiniGetir());
    }

    [Fact]
    public void Yas_dogum_gunune_gore_hesaplanir()
    {
        var o = new Ozluk { Personel = Kisi("A"), DogumTarihi = new DateTime(1990, 12, 8) };
        Assert.Equal(35, o.Yas(Bugun));
        Assert.Equal(36, o.Yas(Bugun.AddDays(1)));
    }
}
