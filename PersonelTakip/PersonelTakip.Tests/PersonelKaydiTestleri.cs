using PersonelTakip.Core;

namespace PersonelTakip.Tests;

public class PersonelKaydiTestleri
{
    private static readonly DateTime Simdi = new(2026, 12, 8, 10, 0, 0);

    private readonly Depolar _d = BellekDeposu.Depolar();
    private PersonelKayitServisi Servis => new(_d);

    private YeniPersonelTalebi Talep(string ad = "Ayşe", string tc = "", bool hesap = true, string kullaniciAdi = "",
        IseGirisEvraki evrak = IseGirisEvraki.Zorunlu, DateTime? giris = null)
    {
        var p = new TamZamanliPersonel { Ad = ad, Soyad = "Öztürk", BirimUcret = 40000, IseGirisTarihi = giris ?? Simdi.Date.AddDays(3) };
        var o = new Ozluk
        {
            Personel = p, TcKimlikNo = tc, DogumTarihi = new DateTime(1995, 5, 5), Iban = "TR33 0006 1005 1978 6457 8413 26",
            Evraklar = evrak
        };
        return new YeniPersonelTalebi(p, o, null, hesap, Rol.Personel,
            kullaniciAdi != "" ? kullaniciAdi : HesapBilgisi.KullaniciAdiOner(p.Ad, p.Soyad, _d.Kullanicilar.HepsiniGetir().Select(k => k.KullaniciAdi)));
    }

    [Theory]
    [InlineData("TR33 0006 1005 1978 6457 8413 26", true)]
    [InlineData("tr330006100519786457841326", true)]
    [InlineData("TR340006100519786457841326", false)] // kontrol hanesi bozuk
    [InlineData("TR33000610051978645784132", false)]  // 25 karakter
    [InlineData("DE89370400440532013000", false)]     // Türkiye dışı
    public void Iban_dogrulanir(string iban, bool gecerli) => Assert.Equal(gecerli, Iban.Gecerli(iban));

    [Fact]
    public void Iban_olusturulan_gecerlidir_ve_dortlu_yazilir()
    {
        var iban = Iban.Olustur("0001200012345678901234");
        Assert.True(Iban.Gecerli(iban));
        Assert.Equal(26 + 6, Iban.Bicimle(iban).Length);
    }

    [Fact]
    public void Kullanici_adi_turkce_harfsiz_ve_tekil_onerilir()
    {
        Assert.Equal("ayse.ozturk", HesapBilgisi.KullaniciAdiOner("Ayşe", "Öztürk", []));
        Assert.Equal("ismail.iscan", HesapBilgisi.KullaniciAdiOner("İsmail Hakkı", "Işcan", []));
        Assert.Equal("ayse.ozturk3", HesapBilgisi.KullaniciAdiOner("Ayşe", "Öztürk", ["Ayse.Ozturk", "ayse.ozturk2"]));
    }

    [Fact]
    public void Gecici_sifre_okunakli_ve_rakam_icerir()
    {
        for (var i = 0; i < 50; i++)
        {
            var s = HesapBilgisi.GeciciSifre();
            Assert.Equal(10, s.Length);
            Assert.True(s.Count(char.IsAsciiDigit) >= 2);
            Assert.DoesNotContain(s, c => "0O1lI".Contains(c));
        }
    }

    [Fact]
    public void Kayit_personel_ozluk_hesap_ve_hatirlatmalari_birlikte_yazar()
    {
        var sonuc = Servis.Kaydet(Talep(evrak: IseGirisEvraki.Zorunlu & ~IseGirisEvraki.Diploma), Simdi);

        Assert.Single(_d.Personeller.HepsiniGetir());
        Assert.Equal("TR330006100519786457841326", _d.Ozlukler.HepsiniGetir().Single().Iban);
        var hesap = _d.Kullanicilar.HepsiniGetir().Single();
        Assert.Equal(("ayse.ozturk", true), (hesap.KullaniciAdi, hesap.SifreDegistirmeli));
        Assert.True(hesap.SifreDogruMu(sonuc.GeciciSifre!));
        Assert.Contains(sonuc.Hatirlatmalar, h => h.EndsWith("evrakı: diploma."));
        Assert.Contains(sonuc.Hatirlatmalar, h => h.Contains("SGK") && h.Contains("11.12.2026"));
        Assert.Contains("bugün", PersonelKayitServisi.Hatirlatmalar(Talep(giris: Simdi.Date), Simdi)[0]);
        Assert.Equal(sonuc.Hatirlatmalar.Count, _d.Bildirimler.HepsiniGetir().Count);
    }

    [Fact]
    public void Hata_varsa_hicbir_sey_yazilmaz()
    {
        var tc = TcKimlik.Tamamla("100000009");
        Servis.Kaydet(Talep(tc: tc), Simdi);
        var personelSayisi = _d.Personeller.HepsiniGetir().Count;

        // Aynı TC ile ikinci kayıt reddedilir; personel listesi değişmez.
        Assert.Throws<IsKuraliException>(() => Servis.Kaydet(Talep("Ali", tc: tc), Simdi));
        // Alınmış kullanıcı adı da reddedilir.
        Assert.Throws<IsKuraliException>(() => Servis.Kaydet(Talep("Ali", kullaniciAdi: "AYSE.OZTURK"), Simdi));
        Assert.Equal(personelSayisi, _d.Personeller.HepsiniGetir().Count);
    }

    [Fact]
    public void On_bes_yas_alti_kaydedilmez()
    {
        var talep = Talep();
        talep.Ozluk.DogumTarihi = Simdi.Date.AddYears(-14);
        Assert.Contains("15 yaş", Assert.Throws<IsKuraliException>(() => Servis.Kaydet(talep, Simdi)).Message);
    }

    [Fact]
    public void Gecici_sifreli_hesap_sifre_degisince_normal_olur()
    {
        var sonuc = Servis.Kaydet(Talep(), Simdi);
        var servis = new KullaniciServisi(_d.Kullanicilar);
        var k = servis.GirisYap("ayse.ozturk", sonuc.GeciciSifre!);
        Assert.True(k.SifreDegistirmeli);
        Assert.Throws<IsKuraliException>(() => servis.SifreDegistir(k, sonuc.GeciciSifre!, sonuc.GeciciSifre!));
        servis.SifreDegistir(k, sonuc.GeciciSifre!, "YeniSifre42");
        Assert.False(k.SifreDegistirmeli);
        Assert.Throws<IsKuraliException>(() => servis.Ekle(new Kullanici("baska", Rol.Personel, k.Personel), "Sifre12345"));
    }

    [Fact]
    public void Ornek_veri_ise_giris_bilgilerini_gecerli_doldurur()
    {
        OrnekVeri.Yukle(_d, Simdi);
        var ozlukler = _d.Ozlukler.HepsiniGetir();
        Assert.All(ozlukler, o => Assert.NotEqual("", o.Unvan));
        Assert.All(ozlukler.Where(o => o.Iban != ""), o => Assert.True(Iban.Gecerli(o.Iban)));
        Assert.Contains(ozlukler, o => o.Iban == "");               // bazılarında IBAN bilerek eksik
        Assert.Contains(ozlukler, o => o.EksikEvraklar.Any());      // bazılarında evrak eksik
        Assert.Contains(ozlukler, o => !o.EksikEvraklar.Any());
    }

    [Fact]
    public void Gecersiz_meslek_kodu_reddedilir()
    {
        var o = Talep().Ozluk;
        o.SgkMeslekKodu = "2411.08";
        Assert.Throws<ArgumentException>(() => o.SgkMeslekKodu = "24110");
    }
}
