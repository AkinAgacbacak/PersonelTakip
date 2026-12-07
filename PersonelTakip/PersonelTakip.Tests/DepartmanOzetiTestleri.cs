using PersonelTakip.Core;

namespace PersonelTakip.Tests;

public class DepartmanOzetiTestleri
{
    private static readonly DateTime Bugun = new(2026, 12, 7);

    private readonly Depolar _d = BellekDeposu.Depolar();

    private Personel Kisi(string ad, Departman? departman, int girisYili = 2020)
    {
        var p = new TamZamanliPersonel
        {
            Ad = ad, Soyad = "Test", BirimUcret = 40000, IseGirisTarihi = new(girisYili, 12, 7), Departman = departman
        };
        _d.Personeller.Ekle(p);
        return p;
    }

    [Fact]
    public void Kadro_maas_ve_bugunku_devam_hesaplanir()
    {
        var satis = new Departman { Ad = "Satış" };
        var bos = new Departman { Ad = "Arşiv" };
        _d.Departmanlar.Ekle(satis);
        _d.Departmanlar.Ekle(bos);
        var a = Kisi("A", satis, 2016);
        var b = Kisi("B", satis, 2026);
        var c = Kisi("C", satis);
        Kisi("Departmansız", null);

        _d.GirisCikislar.Ekle(new GirisCikis(a, Bugun.AddHours(8)));                     // içeride
        _d.GirisCikislar.Ekle(new GirisCikis(a, Bugun.AddDays(-1).AddHours(8), Bugun.AddDays(-1).AddHours(17)));
        _d.Izinler.Ekle(new YillikIzin(b, Bugun, Bugun, OnayDurumu.Onaylandi));          // izinli
        _d.Izinler.Ekle(new YillikIzin(c, Bugun.AddDays(10), Bugun.AddDays(11)));         // bekleyen
        _d.Mesailer.Ekle(new Mesai(a, Bugun.AddDays(-2), 90, durum: OnayDurumu.Onaylandi));
        _d.Mesailer.Ekle(new Mesai(a, Bugun.AddMonths(-1), 600, durum: OnayDurumu.Onaylandi)); // geçen ay sayılmaz

        var ozetler = new DepartmanServisi(_d).Ozetler(Bugun);

        Assert.Equal(["Arşiv", "Satış"], ozetler.Select(o => o.Ad));
        var s = ozetler[1];
        Assert.Equal((3, 3, 120_000m, 40_000m), (s.PersonelSayisi, s.TamZamanli, s.AylikMaas, s.OrtalamaMaas));
        Assert.Equal((1, 1, 1, 1), (s.BugunGelen, s.Icerde, s.Izinli, s.BekleyenIzin));
        Assert.Equal(50m, s.DevamOrani);            // izinli olmayan 2 kişiden 1'i geldi
        Assert.Equal(1.5m, s.AylikMesaiSaati);
        Assert.Equal(5.3m, s.OrtalamaKidem);        // (10 + 0 + 6) / 3 yıl

        Assert.Equal(0, ozetler[0].PersonelSayisi);
        Assert.Null(ozetler[0].DevamOrani);
    }
}
