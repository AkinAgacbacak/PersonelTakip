using PersonelTakip.Core;

namespace PersonelTakip.Tests;

public class ZimmetTestleri
{
    private static readonly DateTime Bugun = new(2026, 12, 7);

    private readonly Depolar _d = BellekDeposu.Depolar();
    private ZimmetServisi Servis => new(_d);

    private Personel Kisi(string ad)
    {
        var p = new TamZamanliPersonel { Ad = ad, Soyad = "Test", BirimUcret = 22500, IseGirisTarihi = new(2020, 1, 1) };
        _d.Personeller.Ekle(p);
        return p;
    }

    private Demirbas Esya(string ad = "Dizüstü")
    {
        var d = new Demirbas { Ad = ad, Tur = DemirbasTuru.Bilgisayar, SeriNo = "S1", Deger = 1000 };
        _d.Demirbaslar.Ekle(d);
        return d;
    }

    [Fact]
    public void Demirbas_ayni_anda_tek_kiside_olur()
    {
        var esya = Esya();
        var z = Servis.Ver(esya, Kisi("A"), Bugun);
        Assert.Equal(DemirbasDurumu.Zimmetli, esya.Durum);
        Assert.Contains("yalnızca depodaki", Assert.Throws<IsKuraliException>(() => Servis.Ver(esya, Kisi("B"), Bugun)).Message);

        Servis.IadeAl(z, Bugun.AddDays(3));
        Assert.Equal((DemirbasDurumu.Depoda, false), (esya.Durum, z.Acik));
        Servis.Ver(esya, Kisi("C"), Bugun.AddDays(4));
        Assert.Single(_d.Zimmetler.HepsiniGetir(), x => x.Acik);
    }

    [Fact]
    public void Arizali_iade_depoya_donmez_ve_tekrar_verilemez()
    {
        var esya = Esya();
        Servis.IadeAl(Servis.Ver(esya, Kisi("A"), Bugun), Bugun, arizali: true);
        Assert.Equal(DemirbasDurumu.Arizali, esya.Durum);
        Assert.Throws<IsKuraliException>(() => Servis.Ver(esya, Kisi("B"), Bugun));
    }

    [Fact]
    public void Tarih_kurallari_ve_cift_iade_engellenir()
    {
        var p = Kisi("A");
        Assert.Throws<IsKuraliException>(() => Servis.Ver(Esya(), p, new DateTime(2019, 1, 1)));
        var z = Servis.Ver(Esya("Telefon"), p, Bugun);
        Assert.Throws<IsKuraliException>(() => Servis.IadeAl(z, Bugun.AddDays(-1)));
        Servis.IadeAl(z, Bugun);
        Assert.Throws<IsKuraliException>(() => Servis.IadeAl(z, Bugun));
    }

    [Fact]
    public void Uzerinde_zimmet_olan_ayrilamaz_gecmisi_olan_demirbas_silinemez()
    {
        var p = Kisi("A");
        var esya = Esya();
        var z = Servis.Ver(esya, p, Bugun);
        Assert.Contains("Dizüstü", Assert.Throws<IsKuraliException>(() => Servis.AyrilabilirMi(p)).Message);
        Servis.IadeAl(z, Bugun);
        Servis.AyrilabilirMi(p);
        Assert.Throws<IsKuraliException>(() => Servis.SilinebilirMi(esya));
        Servis.SilinebilirMi(Esya("Yeni"));
    }

    [Fact]
    public void Personel_yalnizca_kendi_zimmetini_gorur_ve_yazamaz()
    {
        var ben = Kisi("Ben");
        Servis.Ver(Esya(), ben, Bugun);
        Servis.Ver(Esya("Telefon"), Kisi("Öteki"), Bugun);
        var kendi = _d.Yetkili(new Kullanici("ben", Rol.Personel, ben));
        Assert.Single(kendi.Zimmetler.HepsiniGetir());
        Assert.Throws<IsKuraliException>(() => new ZimmetServisi(kendi).Ver(Esya("Kart"), ben, Bugun));
    }
}
