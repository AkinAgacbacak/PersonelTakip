using PersonelTakip.Core;

namespace PersonelTakip.Tests;

/// <summary>Görev rollerinin kapsamı ve yetkileri: kim kimin verisini görür, kim neyi değiştirebilir.</summary>
public class YetkiTestleri
{
    private static readonly DateTime Gun = new(2026, 12, 9);

    private readonly Depolar _d = BellekDeposu.Depolar();
    private readonly Sube _merkez = new() { Ad = "Merkez" }, _ankara = new() { Ad = "Ankara" };
    private readonly Departman _satis = new() { Ad = "Satış" }, _depo = new() { Ad = "Depo" };
    private readonly Personel _mudur, _calisan, _uzak, _depocu;

    public YetkiTestleri()
    {
        _d.Subeler.Ekle(_merkez);
        _d.Subeler.Ekle(_ankara);
        _d.Departmanlar.Ekle(_satis);
        _d.Departmanlar.Ekle(_depo);
        _mudur = Kisi("Müdür", _merkez, _satis);
        _calisan = Kisi("Çalışan", _merkez, _satis);
        _depocu = Kisi("Depocu", _merkez, _depo);
        _uzak = Kisi("Uzak", _ankara, _satis);
    }

    private Personel Kisi(string ad, Sube sube, Departman departman)
    {
        var p = new TamZamanliPersonel { Ad = ad, Soyad = "Deneme", Sube = sube, Departman = departman, BirimUcret = 40000, IseGirisTarihi = Gun.AddYears(-1) };
        _d.Personeller.Ekle(p);
        return p;
    }

    private Depolar Olarak(Rol rol, Personel? kim = null) => _d.Yetkili(new Kullanici("oturum", rol, kim ?? _mudur));

    private static string[] Adlar(Depolar d) => d.Personeller.HepsiniGetir().Select(p => p.Ad).Order().ToArray();

    [Fact]
    public void Sube_muduru_kendi_subesini_gorur_ve_personel_ekler()
    {
        var d = Olarak(Rol.SubeYetkilisi);
        Assert.Equal(["Çalışan", "Depocu", "Müdür"], Adlar(d));
        Assert.Equal("Merkez", Assert.Single(d.Subeler.HepsiniGetir()).Ad);

        d.Personeller.Ekle(new TamZamanliPersonel { Ad = "Yeni", Soyad = "Kişi", Sube = _merkez, IseGirisTarihi = Gun });
        Assert.Throws<IsKuraliException>(() =>
            d.Personeller.Ekle(new TamZamanliPersonel { Ad = "Başka", Soyad = "Şube", Sube = _ankara, IseGirisTarihi = Gun }));
        Assert.Throws<IsKuraliException>(() => d.Personeller.Sil(_calisan.Id)); // silme yalnızca yönetici ve İK
        Assert.Throws<IsKuraliException>(() => d.Personeller.Guncelle(_mudur));  // kendi kaydını düzeltemez
    }

    [Fact]
    public void Sube_muduru_subesinin_iznini_onaylar_kendisininkini_onaylayamaz()
    {
        foreach (var p in new[] { _calisan, _mudur, _uzak }) _d.Izinler.Ekle(new YillikIzin(p, Gun, Gun));
        var d = Olarak(Rol.SubeYetkilisi);
        var izinler = d.Izinler.HepsiniGetir();
        Assert.Equal(2, izinler.Count); // Ankara'daki izin görünmez

        d.Izinler.Guncelle(izinler.Single(i => i.Personel == _calisan));
        Assert.Throws<IsKuraliException>(() => d.Izinler.Guncelle(izinler.Single(i => i.Personel == _mudur)));
    }

    [Fact]
    public void Departman_muduru_ekibini_gorur_ama_kayit_acamaz_ve_maasi_goremez()
    {
        _d.Izinler.Ekle(new YillikIzin(_calisan, Gun, Gun));
        _d.Izinler.Ekle(new YillikIzin(_depocu, Gun, Gun));
        var k = new Kullanici("dm", Rol.DepartmanYoneticisi, _mudur);
        var d = _d.Yetkili(k);

        Assert.Equal(["Çalışan", "Müdür", "Uzak"], Adlar(d)); // Satış: iki şubeden
        Assert.Equal("Satış", Assert.Single(d.Departmanlar.HepsiniGetir()).Ad);
        d.Izinler.Guncelle(Assert.Single(d.Izinler.HepsiniGetir()));
        Assert.Throws<IsKuraliException>(() => d.Personeller.Ekle(new TamZamanliPersonel { Ad = "X", Soyad = "Y", Departman = _satis }));
        Assert.False(k.Var(Yetki.BordroGor));
        Assert.Empty(d.Ozlukler.HepsiniGetir());
    }

    [Fact]
    public void Insan_kaynaklari_herkesi_yonetir_ama_ayar_ve_yonetici_hesabina_dokunamaz()
    {
        new KullaniciServisi(_d.Kullanicilar).Ekle(new Kullanici("admin", Rol.Yonetici), "Sifre12345");
        var k = new Kullanici("ik", Rol.InsanKaynaklari, _mudur);
        var d = _d.Yetkili(k);

        Assert.Equal(4, d.Personeller.HepsiniGetir().Count);
        d.Personeller.Sil(_uzak.Id);
        Assert.Empty(d.Ayarlar.HepsiniGetir());
        Assert.DoesNotContain(d.Kullanicilar.HepsiniGetir(), x => x.Rol == Rol.Yonetici);
        var servis = new KullaniciServisi(d.Kullanicilar);
        servis.Ekle(new Kullanici("satis.muduru", Rol.SubeYetkilisi, _calisan), "Sifre12345");
        Assert.Throws<IsKuraliException>(() => servis.Ekle(new Kullanici("yeni.admin", Rol.Yonetici), "Sifre12345"));
    }

    [Fact]
    public void Muhasebe_her_seyi_okur_hicbir_seyi_degistiremez()
    {
        _d.Izinler.Ekle(new YillikIzin(_calisan, Gun, Gun));
        _d.Ozlukler.Ekle(new Ozluk { Personel = _uzak, Iban = "TR330006100519786457841326" });
        var d = Olarak(Rol.Muhasebe);

        Assert.Equal(4, d.Personeller.HepsiniGetir().Count);
        Assert.Single(d.Ozlukler.HepsiniGetir()); // IBAN için
        Assert.Throws<IsKuraliException>(() => d.Personeller.Guncelle(_calisan));
        Assert.Throws<IsKuraliException>(() => d.Ozlukler.Guncelle(d.Ozlukler.HepsiniGetir()[0]));
        Assert.Empty(d.Izinler.HepsiniGetir()); // izin onay yetkisi yok: başkalarının izinlerini görmez
    }

    [Fact]
    public void Vardiya_amiri_giris_cikis_duzeltir_izin_onaylayamaz()
    {
        var kayit = new GirisCikis(_calisan, Gun.AddHours(9), Gun.AddHours(18));
        _d.GirisCikislar.Ekle(kayit);
        _d.Izinler.Ekle(new YillikIzin(_calisan, Gun, Gun));
        var d = Olarak(Rol.VardiyaAmiri);

        d.GirisCikislar.Guncelle(kayit);
        Assert.Empty(d.Izinler.HepsiniGetir());
        Assert.Throws<IsKuraliException>(() => d.Izinler.Guncelle(_d.Izinler.HepsiniGetir()[0]));
    }

    [Fact]
    public void Benzersizlik_kapsam_disindaki_kayitlara_da_bakar()
    {
        new KullaniciServisi(_d.Kullanicilar).Ekle(new Kullanici("uzak.deneme", Rol.Personel, _uzak), "Sifre12345");
        var d = Olarak(Rol.SubeYetkilisi);

        // Şube müdürü Ankara'daki hesabı göremez ama aynı adla hesap da açamaz.
        Assert.DoesNotContain(d.Kullanicilar.HepsiniGetir(), k => k.KullaniciAdi == "uzak.deneme");
        Assert.Contains("uzak.deneme", d.Kullanicilar.AlinmisKullaniciAdlari());
        Assert.Throws<IsKuraliException>(() =>
            new KullaniciServisi(d.Kullanicilar).Ekle(new Kullanici("uzak.deneme", Rol.Personel, _calisan), "Sifre12345"));
    }

    [Fact]
    public void Sube_muduru_sihirbazla_kayit_acar_hatirlatma_ik_ye_gider()
    {
        var oturum = new Kullanici("sm", Rol.SubeYetkilisi, _mudur);
        var d = _d.Yetkili(oturum);
        var p = new TamZamanliPersonel { Ad = "Ece", Soyad = "Yeni", Sube = _merkez, IseGirisTarihi = Gun.AddDays(2) };
        var talep = new YeniPersonelTalebi(p, new Ozluk { Personel = p }, null, true, Rol.VardiyaAmiri, "ece.yeni");

        var sonuc = new PersonelKayitServisi(d, oturum).Kaydet(talep, Gun);

        Assert.NotNull(sonuc.Kullanici);
        Assert.Empty(d.Bildirimler.HepsiniGetir());                           // şube müdürü genel bildirimi görmez
        Assert.NotEmpty(Olarak(Rol.InsanKaynaklari).Bildirimler.HepsiniGetir()); // İK görür
        // Şube müdürü kendinden yetkili rol veremez.
        var p2 = new TamZamanliPersonel { Ad = "Can", Soyad = "Yeni", Sube = _merkez, IseGirisTarihi = Gun };
        var oncekiSayi = _d.Personeller.HepsiniGetir().Count;
        Assert.Throws<IsKuraliException>(() => new PersonelKayitServisi(d, oturum).Kaydet(
            new YeniPersonelTalebi(p2, new Ozluk { Personel = p2 }, null, true, Rol.InsanKaynaklari, "can.yeni"), Gun));
        Assert.Equal(oncekiSayi, _d.Personeller.HepsiniGetir().Count); // reddedilen kayıt yarım kalmaz
    }

    [Fact]
    public void Personel_yalnizca_kendini_gorur()
    {
        _d.Ozlukler.Ekle(new Ozluk { Personel = _calisan });
        var d = Olarak(Rol.Personel, _calisan);
        Assert.Equal(["Çalışan"], Adlar(d));
        Assert.Empty(d.Ozlukler.HepsiniGetir());
        Assert.DoesNotContain(d.Kullanicilar.HepsiniGetir(), k => k.Personel?.Id != _calisan.Id);
    }

    [Theory]
    [InlineData("Şube Müdürü", null, Rol.SubeYetkilisi)]
    [InlineData("İnsan Kaynakları Uzmanı", null, Rol.InsanKaynaklari)]
    [InlineData("Uzman", "İnsan Kaynakları", Rol.InsanKaynaklari)]
    [InlineData("Muhasebe Uzmanı", null, Rol.Muhasebe)]
    [InlineData("Satış Müdürü", "Satış", Rol.DepartmanYoneticisi)]
    [InlineData("Vardiya Amiri", "Üretim", Rol.VardiyaAmiri)]
    [InlineData("Depo Şefi", "Depo", Rol.VardiyaAmiri)]
    [InlineData("Genel Müdür", null, Rol.Yonetici)]
    [InlineData("Yazılım Uzmanı", "Yazılım", Rol.Personel)]
    public void Unvandan_rol_onerilir(string unvan, string? departman, Rol beklenen) =>
        Assert.Equal(beklenen, YetkiProfili.Oner(unvan, departman));

    [Fact]
    public void Kapsam_icin_sube_ve_departman_gerekir()
    {
        var sahipsiz = new TamZamanliPersonel { Ad = "A", Soyad = "B" };
        Assert.Throws<IsKuraliException>(() => YetkiProfili.Denetle(Rol.VardiyaAmiri, sahipsiz));
        Assert.Throws<IsKuraliException>(() => YetkiProfili.Denetle(Rol.DepartmanYoneticisi, sahipsiz));
        YetkiProfili.Denetle(Rol.Muhasebe, sahipsiz);
    }
}
