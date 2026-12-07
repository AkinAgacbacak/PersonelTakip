using PersonelTakip.Core;

namespace PersonelTakip.Tests;

public class KullaniciTestleri
{
    private readonly Depolar _depolar = BellekDeposu.Depolar();

    private KullaniciServisi Servis => new(_depolar.Kullanicilar);

    private Personel PersonelEkle(string ad)
    {
        var p = new TamZamanliPersonel { Ad = ad, Soyad = "Test", BirimUcret = 100, IseGirisTarihi = new(2020, 1, 1) };
        _depolar.Personeller.Ekle(p);
        return p;
    }

    private Kullanici YoneticiEkle()
    {
        var k = new Kullanici("yonetici", Rol.Yonetici);
        Servis.Ekle(k, "dogru-sifre");
        return k;
    }

    [Fact]
    public void Dogru_sifre_girer_yanlis_sifre_girmez()
    {
        Assert.True(Servis.IlkKurulumGerekli);
        YoneticiEkle();
        Assert.False(Servis.IlkKurulumGerekli);
        Assert.Equal("yonetici", Servis.GirisYap(" yonetici ", "dogru-sifre").KullaniciAdi);
        Assert.Throws<IsKuraliException>(() => Servis.GirisYap("yonetici", "yanlis-sifre"));
        Assert.Throws<IsKuraliException>(() => Servis.GirisYap("yok", "dogru-sifre"));
    }

    [Fact]
    public void Sifre_duz_metin_saklanmaz_ve_ayni_sifre_farkli_hash_uretir()
    {
        var a = new Kullanici("a", Rol.Yonetici);
        var b = new Kullanici("b", Rol.Yonetici);
        a.SifreBelirle("ayni-sifre");
        b.SifreBelirle("ayni-sifre");
        Assert.DoesNotContain("ayni-sifre", a.SifreHash);
        Assert.NotEqual(a.SifreHash, b.SifreHash);
    }

    [Fact]
    public void Kisa_sifre_ve_sifresiz_hesap_reddedilir()
    {
        Assert.Throws<IsKuraliException>(() => new Kullanici("a", Rol.Yonetici).SifreBelirle("1234567"));
        Assert.False(new Kullanici("a", Rol.Yonetici).SifreDogruMu(""));
    }

    [Fact]
    public void Son_yonetici_ve_kendi_hesabi_silinemez()
    {
        var y = YoneticiEkle();
        Assert.Throws<IsKuraliException>(() => Servis.Sil(y, y));
        Assert.Throws<IsKuraliException>(() => Servis.Sil(y, new Kullanici("ornek", Rol.Yonetici)));
    }

    [Fact]
    public void Sifre_degistirmek_eski_sifreyi_ister()
    {
        var y = YoneticiEkle();
        Assert.Throws<IsKuraliException>(() => Servis.SifreDegistir(y, "yanlis-sifre", "yeni-sifre"));
        Servis.SifreDegistir(y, "dogru-sifre", "yeni-sifre");
        Assert.True(y.SifreDogruMu("yeni-sifre"));
    }

    [Fact]
    public void Personel_yalnizca_kendi_kayitlarini_gorur_ve_onaylayamaz()
    {
        var ben = PersonelEkle("Ben");
        var baska = PersonelEkle("Başka");
        var gun = new DateTime(2026, 12, 7);
        _depolar.Izinler.Ekle(new YillikIzin(baska, gun, gun));
        var d = _depolar.Yetkili(new Kullanici("ben", Rol.Personel, ben));
        var servis = new IzinServisi(d.Izinler);

        servis.TalepEt(new YillikIzin(ben, gun, gun));
        var izin = Assert.Single(d.Izinler.HepsiniGetir());
        Assert.Same(ben, Assert.Single(d.Personeller.HepsiniGetir()));
        Assert.Same(ben, Assert.Single(new BordroServisi(d).Hesapla(2026, 12)).Personel);

        Assert.Throws<IsKuraliException>(() => servis.TalepEt(new YillikIzin(baska, gun.AddDays(1), gun.AddDays(1))));
        Assert.Throws<IsKuraliException>(() => d.Izinler.Guncelle(izin));
        Assert.Throws<IsKuraliException>(() => d.Izinler.Sil(1));
        Assert.Throws<IsKuraliException>(() => d.Personeller.Guncelle(ben));
        d.Izinler.Sil(izin.Id);
        Assert.Empty(d.Izinler.HepsiniGetir());
    }

    [Fact]
    public void Personel_kendi_giris_cikisini_yapar()
    {
        var ben = PersonelEkle("Ben");
        // Personel depoya doğrudan yazamaz; saat ve denetimler PdksServisi'nden geçer.
        var kisisel = new PuantajServisi(_depolar.Yetkili(new Kullanici("ben", Rol.Personel, ben)).GirisCikislar);
        Assert.Throws<IsKuraliException>(() => { kisisel.GirisYap(ben, new(2026, 12, 7, 9, 0, 0)); });
        new PdksServisi(_depolar).Isle(ben, IslemTuru.Giris, new IslemBilgisi(IslemYontemi.KonumSecimi));
        Assert.Single(_depolar.GirisCikislar.HepsiniGetir());
    }
}
