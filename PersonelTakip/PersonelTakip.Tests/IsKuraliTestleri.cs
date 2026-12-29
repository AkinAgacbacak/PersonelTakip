using PersonelTakip.Core;

namespace PersonelTakip.Tests;

/// <summary>Veritabanı yerine bellekte çalışan depo. IDepo arayüzü sayesinde servisler farkı bilmez.</summary>
class BellekDeposu<T> : IDepo<T> where T : Varlik
{
    private readonly List<T> _liste = [];
    public List<T> HepsiniGetir() => [.. _liste];
    public void Ekle(T varlik) { varlik.Id = _liste.Count + 1; _liste.Add(varlik); }
    // Veritabanı gibi: aynı Id'li kaydın yerine yenisi yazılır (değişmez nesneler için gerekli).
    public void Guncelle(T varlik)
    {
        var sira = _liste.FindIndex(v => v.Id == varlik.Id);
        if (sira >= 0) _liste[sira] = varlik;
    }
    public void Sil(int id) => _liste.RemoveAll(v => v.Id == id);
}

static class BellekDeposu
{
    public static Depolar Depolar() => new(new BellekDeposu<Departman>(), new BellekDeposu<Personel>(),
        new BellekDeposu<Izin>(), new BellekDeposu<GirisCikis>(), new BellekDeposu<Kullanici>(), new BellekDeposu<Sube>(),
        new BellekDeposu<Vardiya>(), new BellekDeposu<VardiyaAtama>(), new BellekDeposu<Mesai>(),
        new BellekDeposu<Bildirim>(), new BellekDeposu<Cihaz>(), new BellekDeposu<Ayar>(), new BellekDeposu<Tatil>(),
        new BellekDeposu<Demirbas>(), new BellekDeposu<Zimmet>(),
        new BellekDeposu<Ozluk>(), new BellekDeposu<PersonelBelgesi>(), new BellekDeposu<PersonelTakip.Core.YapayZeka.Sohbet>());
}

public class IsKuraliTestleri
{
    private static readonly DateTime Pazartesi = new(2026, 12, 7);

    private readonly Depolar _depolar = BellekDeposu.Depolar();

    private T Kaydet<T>(T p) where T : Personel
    {
        p.Ad = "Test";
        p.Soyad = "Kişi";
        _depolar.Personeller.Ekle(p);
        return p;
    }

    [Theory]
    [InlineData(180, 36000)]
    [InlineData(200, 42000)]
    public void Saatlik_fazla_mesai_yuzde_elli_zamlidir(int saat, int beklenen) =>
        Assert.Equal(beklenen, new SaatlikPersonel { BirimUcret = 200, Miktar = saat }.MaasHesapla());

    [Theory]
    [InlineData("2026-06-01", 0)]
    [InlineData("2025-12-07", 14)]
    [InlineData("2021-12-07", 14)]
    [InlineData("2020-12-07", 20)]
    [InlineData("2011-12-08", 20)]
    [InlineData("2011-12-07", 26)]
    public void Yillik_izin_hakki_kideme_gore_artar(string giris, int beklenen) =>
        Assert.Equal(beklenen, new TamZamanliPersonel { IseGirisTarihi = DateTime.Parse(giris) }.YillikIzinHakki(Pazartesi));

    [Fact]
    public void Subat_29_girisli_personelin_yil_donumu_hata_vermez() =>
        Assert.Equal(new DateTime(2026, 2, 28),
            new TamZamanliPersonel { IseGirisTarihi = new(2024, 2, 29) }.SonYilDonumu(Pazartesi));

    [Fact]
    public void Yillik_izin_pazari_saymaz_rapor_sayar()
    {
        var p = new TamZamanliPersonel();
        Assert.Equal(6, new YillikIzin(p, Pazartesi, Pazartesi.AddDays(6)).GunSayisi);
        Assert.Equal(7, new RaporluIzin(p, Pazartesi, Pazartesi.AddDays(6)).GunSayisi);
    }

    [Fact]
    public void Yetersiz_bakiye_ve_cakisan_izin_reddedilir()
    {
        var servis = new IzinServisi(_depolar.Izinler);
        var p = Kaydet(new TamZamanliPersonel { IseGirisTarihi = new(2024, 6, 1) });
        servis.TalepEt(new YillikIzin(p, Pazartesi, Pazartesi.AddDays(5)));

        Assert.Equal(8, servis.KalanYillikIzin(p, Pazartesi));
        Assert.Throws<IsKuraliException>(() => servis.TalepEt(new RaporluIzin(p, Pazartesi, Pazartesi)));
        Assert.Throws<IsKuraliException>(() =>
            servis.TalepEt(new YillikIzin(p, Pazartesi.AddDays(14), Pazartesi.AddDays(24))));
    }

    [Fact]
    public void Sonuclanan_izin_degistirilemez()
    {
        var izin = new YillikIzin(new TamZamanliPersonel(), Pazartesi, Pazartesi);
        izin.Onayla();
        Assert.Throws<IsKuraliException>(izin.Reddet);
    }

    [Fact]
    public void Iki_kez_giris_yapilamaz_ve_giris_yapmadan_cikilamaz()
    {
        var servis = new PuantajServisi(_depolar.GirisCikislar);
        var p = Kaydet(new SaatlikPersonel());
        Assert.Throws<IsKuraliException>(() => servis.CikisYap(p, Pazartesi));
        servis.GirisYap(p, Pazartesi.AddHours(9));
        Assert.Throws<IsKuraliException>(() => servis.GirisYap(p, Pazartesi.AddHours(10)));
        servis.CikisYap(p, Pazartesi.AddHours(18));
        Assert.Equal(9, _depolar.GirisCikislar.HepsiniGetir().Single().Saat);
    }

    [Fact]
    public void Bordro_kayitlari_ve_ucretsiz_izni_hesaba_katar()
    {
        var tam = Kaydet(new TamZamanliPersonel { BirimUcret = 30000, IseGirisTarihi = new(2024, 1, 1) });
        var saatlik = Kaydet(new SaatlikPersonel { BirimUcret = 100, Miktar = 50, IseGirisTarihi = new(2024, 1, 1) });
        Kaydet(new Stajyer { BirimUcret = 500, Miktar = 3, IseGirisTarihi = new(2027, 1, 5) });
        // Ay sınırını aşan izin: aralığa düşen yalnızca 2 gün (30-31 Aralık).
        _depolar.Izinler.Ekle(new UcretsizIzin(tam, new(2026, 12, 30), new(2027, 1, 3), OnayDurumu.Onaylandi));
        _depolar.GirisCikislar.Ekle(new GirisCikis(saatlik, Pazartesi.AddHours(9), Pazartesi.AddHours(17)));

        var bordro = new BordroServisi(_depolar).Hesapla(2026, 12);

        Assert.Equal(2, bordro.Count); // Ocakta başlayan stajyer aralık bordrosunda yok.
        Assert.Equal(28000, bordro[0].Odenecek);
        Assert.Equal(800, bordro[1].Odenecek);
    }
}
