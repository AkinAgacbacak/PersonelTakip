using PersonelTakip.Core;

namespace PersonelTakip.Tests;

public class PdksTestleri
{
    private static readonly DateTime Pazartesi = new(2026, 12, 7);

    private readonly Depolar _d = BellekDeposu.Depolar();
    private DateTimeOffset _simdi = new(Pazartesi.AddHours(9));
    private PdksServisi Servis => new(_d, () => _simdi);

    private Personel Kisi(string ad, Sube? sube = null)
    {
        var p = new TamZamanliPersonel { Ad = ad, Soyad = "Test", BirimUcret = 22500, IseGirisTarihi = new(2020, 1, 1), Sube = sube };
        _d.Personeller.Ekle(p);
        return p;
    }

    private Sube SubeEkle(string ad, Konum? konum = null)
    {
        var s = new Sube { Ad = ad, Konum = konum };
        _d.Subeler.Ekle(s);
        return s;
    }

    private Vardiya VardiyaVer(Personel p, double bas = 9, double bit = 18)
    {
        var v = new Vardiya { Ad = "V" + bas, Baslangic = TimeSpan.FromHours(bas), Bitis = TimeSpan.FromHours(bit) };
        _d.Vardiyalar.Ekle(v);
        _d.Atamalar.Ekle(new VardiyaAtama(p, v, new(2026, 1, 1)));
        return v;
    }

    private PuantajGunu Gun(DateTime gun) => new PuantajHesabi(_d).Hesapla(gun, gun, gun.AddDays(3)).Single();

    private static void Hata(string icerik, Action islem) =>
        Assert.Contains(icerik, Assert.Throws<IsKuraliException>(islem).Message);

    [Fact]
    public void Puantaj_gec_erken_mola_ve_fazla_mesaiyi_hesaplar()
    {
        var p = Kisi("A");
        VardiyaVer(p);
        _d.GirisCikislar.Ekle(new GirisCikis(p, Pazartesi.AddHours(9.5), Pazartesi.AddHours(17), 75));
        var g = Gun(Pazartesi);
        Assert.Equal((GunDurumu.Calisti, 30, 60, 375, 15, 0),
            (g.Durum, g.GecDakika, g.ErkenDakika, g.CalisilanDakika, g.MolaAsimi, g.FazlaDakika));

        var sali = Pazartesi.AddDays(1);
        _d.GirisCikislar.Ekle(new GirisCikis(p, sali.AddHours(9).AddMinutes(4), sali.AddHours(20).AddMinutes(4), 60));
        Assert.Equal((0, 0, 120), (Gun(sali).GecDakika, Gun(sali).ErkenDakika, Gun(sali).FazlaDakika));
        Assert.Equal(GunDurumu.Devamsiz, Gun(Pazartesi.AddDays(2)).Durum);
        Assert.Equal(GunDurumu.PlanYok, Gun(Pazartesi.AddDays(6)).Durum);
    }

    [Fact]
    public void Gece_vardiyasi_tek_is_gunu_sayilir()
    {
        var p = Kisi("A");
        VardiyaVer(p, 22, 6);
        _d.GirisCikislar.Ekle(new GirisCikis(p, Pazartesi.AddDays(1).AddMinutes(30), Pazartesi.AddDays(1).AddHours(6)));
        var g = Gun(Pazartesi);
        Assert.Equal((GunDurumu.Calisti, 150, 0), (g.Durum, g.GecDakika, g.ErkenDakika));
    }

    [Fact]
    public void Saatlik_izin_gecikmeyi_karsilar_ve_yillik_izinden_dusmez()
    {
        var p = Kisi("A");
        VardiyaVer(p);
        var servis = new IzinServisi(_d.Izinler);
        var once = servis.KalanYillikIzin(p, Pazartesi);
        servis.TalepEt(new SaatlikIzin(p, Pazartesi, TimeSpan.FromHours(9), TimeSpan.FromHours(11)));
        servis.TalepEt(new SaatlikIzin(p, Pazartesi, TimeSpan.FromHours(14), TimeSpan.FromHours(15)));
        Hata("başka izni", () => servis.TalepEt(new SaatlikIzin(p, Pazartesi, TimeSpan.FromHours(10), TimeSpan.FromHours(12))));
        servis.Onayla(_d.Izinler.HepsiniGetir()[0]);
        _d.GirisCikislar.Ekle(new GirisCikis(p, Pazartesi.AddHours(11), Pazartesi.AddHours(18)));
        Assert.Equal(0, Gun(Pazartesi).GecDakika);
        Assert.Equal(once, servis.KalanYillikIzin(p, Pazartesi));
    }

    [Fact]
    public void Mola_calisma_suresinden_duser_ve_cikista_kapanir()
    {
        var k = new GirisCikis(Kisi("A"), Pazartesi.AddHours(9));
        k.MolaBasla(Pazartesi.AddHours(12));
        Assert.Throws<IsKuraliException>(() => k.MolaBasla(Pazartesi.AddHours(12.5)));
        k.MolaBitir(Pazartesi.AddHours(13));
        k.MolaBasla(Pazartesi.AddHours(17.5));
        k.CikisYap(Pazartesi.AddHours(18));
        Assert.Equal((90, 7.5m, null), (k.MolaDakika, k.Saat, k.MolaBaslangic));
    }

    [Fact]
    public void Dinamik_qr_suresi_dolunca_ve_degistirilince_reddedilir()
    {
        var p = Kisi("A");
        var qr = QrKod.Uret(QrTuru.Kisisel, p.Id, p.QrAnahtar, _simdi);
        QrKod.Coz(qr).Dogrula(p.QrAnahtar, _simdi.AddSeconds(35));
        Hata("süresi dolmuş", () => QrKod.Coz(qr).Dogrula(p.QrAnahtar, _simdi.AddSeconds(90)));
        Hata("geçersiz", () => (QrKod.Coz(qr) with { Id = 99 }).Dogrula(p.QrAnahtar, _simdi));
        Hata("ait değil", () => QrKod.Coz("https://ornek.com"));

        var kart = QrKod.Uret(QrTuru.Kart, p.Id, p.QrAnahtar, _simdi);
        QrKod.Coz(kart).Dogrula(p.QrAnahtar, _simdi.AddYears(1));
        p.QrAnahtar = new byte[20];
        Hata("geçersiz", () => QrKod.Coz(kart).Dogrula(p.QrAnahtar, _simdi));
    }

    [Fact]
    public void Okuyucu_girisi_ve_cikisi_ayirir_tekrar_okutmayi_engeller()
    {
        var p = Kisi("A");
        string Qr() => QrKod.Uret(QrTuru.Kisisel, p.Id, p.QrAnahtar, _simdi);
        Assert.Equal(IslemTuru.Giris, Servis.KisiselQrIsle(Qr(), null).Tur);
        _simdi = _simdi.AddSeconds(20);
        Hata("az önce", () => Servis.KisiselQrIsle(Qr(), null));
        _simdi = _simdi.AddHours(8);
        Assert.Equal(IslemTuru.Cikis, Servis.KisiselQrIsle(Qr(), null).Tur);
    }

    [Fact]
    public void Konum_uzaksa_reddeder_bilinmiyorsa_isaretler_konum_disi_onay_bekler()
    {
        var sube = SubeEkle("Merkez", new Konum(41.0082, 28.9784));
        var p = Kisi("A");
        Hata("uzaktasınız", () => Servis.Isle(p, IslemTuru.Giris,
            new IslemBilgisi(IslemYontemi.KonumSecimi, sube, Konum: new Konum(39.9334, 32.8597))));
        var k = Servis.Isle(p, IslemTuru.Giris, new IslemBilgisi(IslemYontemi.SubeQr, sube));
        Assert.Contains("Konum doğrulanamadı", k.Suphe);

        var dis = Servis.Isle(Kisi("B"), IslemTuru.Giris, new IslemBilgisi(IslemYontemi.KonumSecimi, sube, KonumDisiNedeni: "Müşteri"));
        Assert.Equal(OnayDurumu.Bekliyor, dis.Durum);
        Assert.Null(dis.Sube);
    }

    [Fact]
    public void Konum_uzakligi_dogru() => // İstanbul - Ankara yaklaşık 350 km.
        Assert.InRange(new Konum(41.0082, 28.9784).MetreUzaklik(new Konum(39.9334, 32.8597)), 345_000, 355_000);

    [Fact]
    public void Yabanci_ve_ortak_cihaz_suphelidir_engelli_cihaz_calismaz()
    {
        Personel a = Kisi("A"), b = Kisi("B");
        IslemBilgisi Cihazdan(string id) => new(IslemYontemi.KonumSecimi, CihazKimligi: id, CihazAdi: id);
        Assert.Equal("", Servis.Isle(a, IslemTuru.Giris, Cihazdan("pc1")).Suphe);
        Assert.Contains("başka personel", Servis.Isle(b, IslemTuru.Giris, Cihazdan("pc1")).Suphe);
        _simdi = _simdi.AddHours(1);
        Assert.Contains("Tanınmayan", Servis.Isle(a, IslemTuru.Cikis, Cihazdan("pc2")).Suphe);
        _d.Cihazlar.HepsiniGetir().Single(c => c.Kimlik == "pc2").Durum = OnayDurumu.Reddedildi;
        Hata("engellenmiş", () => Servis.Isle(a, IslemTuru.Giris, Cihazdan("pc2")));
        Assert.Equal(2, _d.Bildirimler.HepsiniGetir().Count(x => x.Tur == BildirimTuru.Suphe));
    }

    [Fact]
    public void Onaylanan_mesai_bordroya_girer_sinir_asilamaz()
    {
        var p = Kisi("A");
        VardiyaVer(p);
        _d.GirisCikislar.Ekle(new GirisCikis(p, Pazartesi.AddHours(9), Pazartesi.AddHours(20), 60));
        var servis = new MesaiServisi(_d);
        Assert.Equal(1, servis.PuantajdanAktar(Pazartesi, Pazartesi, Pazartesi.AddDays(1)));
        Assert.Equal(0, servis.PuantajdanAktar(Pazartesi, Pazartesi, Pazartesi.AddDays(1)));
        Assert.Equal(0, new BordroServisi(_d).Hesapla(2026, 12).Single().Mesai);
        servis.Onayla(_d.Mesailer.HepsiniGetir().Single());
        Assert.Equal(300, new BordroServisi(_d).Hesapla(2026, 12).Single().Mesai); // 22500/225 × 1,5 × 2 saat

        for (var i = 1; i <= 11; i++) _d.Mesailer.Ekle(new Mesai(p, Pazartesi.AddDays(-i), 1440, "", OnayDurumu.Onaylandi));
        var son = new Mesai(p, Pazartesi.AddDays(1), 300);
        servis.Ekle(son);
        Hata("270", () => servis.Onayla(son));
    }

    [Fact]
    public void Hatirlatici_bir_kez_yazilir_izinliye_yazilmaz()
    {
        Personel a = Kisi("A"), b = Kisi("B");
        VardiyaVer(a);
        VardiyaVer(b);
        _d.Izinler.Ekle(new RaporluIzin(b, Pazartesi, Pazartesi, OnayDurumu.Onaylandi));
        var servis = new BildirimServisi(_d);
        servis.HatirlaticilariOlustur(Pazartesi.AddHours(9.1));
        Assert.Empty(_d.Bildirimler.HepsiniGetir());
        servis.HatirlaticilariOlustur(Pazartesi.AddHours(10));
        servis.HatirlaticilariOlustur(Pazartesi.AddHours(11));
        Assert.Same(a, Assert.Single(_d.Bildirimler.HepsiniGetir()).Alici);
    }

    [Fact]
    public void Sube_yetkilisi_yalniz_kendi_subesini_yonetir_kendini_onaylayamaz()
    {
        Sube s1 = SubeEkle("1"), s2 = SubeEkle("2");
        Personel yetkili = Kisi("Y", s1), ekip = Kisi("E", s1), baska = Kisi("B", s2);
        foreach (var p in new[] { yetkili, ekip, baska }) _d.Izinler.Ekle(new YillikIzin(p, Pazartesi, Pazartesi));
        var d = _d.Yetkili(new Kullanici("y", Rol.SubeYetkilisi, yetkili));
        Assert.Equal(2, d.Personeller.HepsiniGetir().Count);
        var izinler = d.Izinler.HepsiniGetir();
        Assert.DoesNotContain(izinler, i => i.Personel == baska);
        new IzinServisi(d.Izinler).Onayla(izinler.Single(i => i.Personel == ekip));
        Hata("yetkiniz yok", () => d.Izinler.Guncelle(izinler.Single(i => i.Personel == yetkili)));
        Hata("şubesi olmalı", () => new KullaniciServisi(_d.Kullanicilar).Ekle(new Kullanici("z", Rol.SubeYetkilisi, Kisi("Z")), "12345678"));
    }

    [Fact]
    public void Duyuru_yalniz_secilen_subeye_gider()
    {
        Sube s1 = SubeEkle("1");
        Kisi("A", s1);
        Kisi("B");
        Assert.Equal(1, new BildirimServisi(_d).DuyuruGonder("Toplantı", "", s1));
        Assert.Equal(2, new BildirimServisi(_d).DuyuruGonder("Toplantı", "", null));
    }
}
