using PersonelTakip.Core;

namespace PersonelTakip.Tests;

public class NetBordroTestleri
{
    private static readonly BordroParametreleri P2026 = BordroParametreleri.Bul(2026);

    [Fact]
    public void Asgari_ucretli_vergi_odemez_net_resmi_rakamdir()
    {
        var n = P2026.Hesapla(33_030m, 1, 0);
        Assert.Equal((4_624.20m, 330.30m, 0m, 0m, 28_075.50m), (n.SgkIsci, n.IssizlikIsci, n.GelirVergisi, n.DamgaVergisi, n.NetOdenecek));
        Assert.Equal(40_874.63m, n.IsverenMaliyeti); // 33.030 + %21,75 + %2
        // Yıl içinde dilim değişse de asgari ücretli vergi ödemez.
        Assert.Equal(0m, P2026.Hesapla(33_030m, 12, P2026.AsgariMatrah * 11).GelirVergisi);
    }

    [Fact]
    public void Yuksek_ucrette_istisna_dusulur()
    {
        var n = P2026.Hesapla(100_000m, 1, 0);
        Assert.Equal((85_000m, 12_750m, 4_211.33m, 8_538.67m), (n.GelirVergisiMatrahi, n.HesaplananGelirVergisi, n.GelirVergisiIstisnasi, n.GelirVergisi));
        Assert.Equal((759m, 250.70m, 508.30m), (n.HesaplananDamga, n.DamgaIstisnasi, n.DamgaVergisi));
        Assert.Equal(75_953.03m, n.NetOdenecek);
    }

    [Fact]
    public void Kumulatif_matrah_dilim_atlatir()
    {
        // 180.000 TL birikmiş matraha 85.000 eklenince 10.000'i %15, 75.000'i %20'den vergilenir.
        var n = P2026.Hesapla(100_000m, 3, 180_000m);
        Assert.Equal(16_500m, n.HesaplananGelirVergisi);
        Assert.Equal(12_288.67m, n.GelirVergisi);
    }

    [Fact]
    public void Sgk_tavani_asilmaz()
    {
        var n = P2026.Hesapla(400_000m, 1, 0);
        Assert.Equal((297_270m, 41_617.80m, 2_972.70m), (n.SgkMatrahi, n.SgkIsci, n.IssizlikIsci));
    }

    [Theory]
    [InlineData(190_000, 28_500)]
    [InlineData(400_000, 70_500)]
    [InlineData(1_500_000, 367_500)]
    [InlineData(5_300_000, 1_697_500)]
    [InlineData(6_300_000, 2_097_500)]
    public void Tarife_birikimli_tutarlari(decimal matrah, decimal vergi) => Assert.Equal(vergi, P2026.Vergi(matrah));

    [Fact]
    public void Tanimsiz_yilda_en_yakin_yil_kullanilir() => Assert.Equal(2026, BordroParametreleri.Bul(2027).Yil);

    [Fact]
    public void Servis_onceki_aylari_kumulatife_katar()
    {
        var d = BellekDeposu.Depolar();
        d.Personeller.Ekle(new TamZamanliPersonel { Ad = "A", Soyad = "B", BirimUcret = 100_000, IseGirisTarihi = new(2025, 1, 1) });
        var mart = new BordroServisi(d).Hesapla(2026, 3).Single().Net;
        Assert.Equal(170_000m, mart.KumulatifMatrah);
        Assert.Equal(16_000m, mart.HesaplananGelirVergisi); // 20.000 × %15 + 65.000 × %20 (190.000 sınırı martta aşılır)

        var nisan = new BordroServisi(d).Hesapla(2026, 3 + 1).Single().Net;
        Assert.Equal(255_000m, nisan.KumulatifMatrah);
        Assert.Equal(17_000m, nisan.HesaplananGelirVergisi); // 85.000 × %20
    }
}
