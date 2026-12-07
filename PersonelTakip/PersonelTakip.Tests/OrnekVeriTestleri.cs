using PersonelTakip.Core;

namespace PersonelTakip.Tests;

public class OrnekVeriTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 3, 11, 0, 0);

    private readonly Depolar _depolar = BellekDeposu.Depolar();

    [Fact]
    public void Her_ekrana_tutarli_kayit_ekler()
    {
        OrnekVeri.Yukle(_depolar, Simdi);

        Assert.Equal(20, _depolar.Personeller.HepsiniGetir().Count);
        Assert.Equal(20, _depolar.Atamalar.HepsiniGetir().Count);
        Assert.Contains(_depolar.Izinler.HepsiniGetir(), i => i.Durum == OnayDurumu.Bekliyor);
        Assert.Contains(_depolar.Mesailer.HepsiniGetir(), m => m.Durum == OnayDurumu.Onaylandi);
        Assert.NotEmpty(_depolar.Bildirimler.HepsiniGetir());
        Assert.NotEmpty(_depolar.Cihazlar.HepsiniGetir());

        var kayitlar = _depolar.GirisCikislar.HepsiniGetir();
        Assert.Contains(kayitlar, k => k.Cikis is null);
        Assert.All(kayitlar, k => Assert.True(k.Giris <= Simdi && !(k.Cikis > Simdi)));
        foreach (var kisi in kayitlar.GroupBy(k => k.Personel.Id))
        {
            var sirali = kisi.OrderBy(k => k.Giris).ToList();
            Assert.All(sirali.Zip(sirali.Skip(1)), c => Assert.True(c.First.Cikis <= c.Second.Giris));
        }
        foreach (var izin in _depolar.Izinler.HepsiniGetir().OfType<YillikIzin>())
            Assert.True(new IzinServisi(_depolar.Izinler).KalanYillikIzin(izin.Personel, izin.Baslangic) >= 0);
    }

    [Fact]
    public void Tekrar_yukleme_kopya_olusturmaz()
    {
        OrnekVeri.Yukle(_depolar, Simdi);
        var once = Sayilar();
        OrnekVeri.Yukle(_depolar, Simdi);
        Assert.Equal(once, Sayilar());

        int[] Sayilar() =>
        [
            _depolar.Departmanlar.HepsiniGetir().Count, _depolar.Subeler.HepsiniGetir().Count, _depolar.Vardiyalar.HepsiniGetir().Count,
            _depolar.Personeller.HepsiniGetir().Count, _depolar.Atamalar.HepsiniGetir().Count, _depolar.Izinler.HepsiniGetir().Count,
            _depolar.GirisCikislar.HepsiniGetir().Count, _depolar.Mesailer.HepsiniGetir().Count,
            _depolar.Bildirimler.HepsiniGetir().Count, _depolar.Cihazlar.HepsiniGetir().Count
        ];
    }

    [Fact]
    public void Sonraki_gunlerde_acik_kayitlari_kapatip_devam_eder()
    {
        OrnekVeri.Yukle(_depolar, Simdi);
        OrnekVeri.Yukle(_depolar, Simdi.AddDays(5));
        Assert.DoesNotContain(_depolar.GirisCikislar.HepsiniGetir(), k => k.Cikis is null && k.Giris < Simdi.AddDays(4));
        Assert.Contains(_depolar.GirisCikislar.HepsiniGetir(), k => k.Giris.Date == Simdi.Date.AddDays(5));
    }

    [Fact]
    public void Gercek_personel_varken_yuklenmez()
    {
        _depolar.Personeller.Ekle(new Stajyer { Ad = "Gerçek", Soyad = "Kişi" });
        Assert.False(OrnekVeri.Yuklenebilir(_depolar));
        Assert.Throws<IsKuraliException>(() => OrnekVeri.Yukle(_depolar, Simdi));
        Assert.Single(_depolar.Personeller.HepsiniGetir());
    }
}
