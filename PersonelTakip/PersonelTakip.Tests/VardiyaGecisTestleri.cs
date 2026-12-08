using PersonelTakip.Core;

namespace PersonelTakip.Tests;

public class VardiyaGecisTestleri
{
    private static readonly DateTime Bugun = new(2026, 12, 7);

    private readonly Depolar _d = BellekDeposu.Depolar();
    private VardiyaServisi Servis => new(_d);
    private readonly Personel _kisi;
    private readonly Vardiya _gunduz;
    private readonly Vardiya _aksam;

    public VardiyaGecisTestleri()
    {
        _kisi = new TamZamanliPersonel { Ad = "A", Soyad = "Test", BirimUcret = 40000 };
        _d.Personeller.Ekle(_kisi);
        _gunduz = new Vardiya { Ad = "Gündüz", Baslangic = TimeSpan.FromHours(8), Bitis = TimeSpan.FromHours(17) };
        _aksam = new Vardiya { Ad = "Akşam", Baslangic = TimeSpan.FromHours(16), Bitis = TimeSpan.FromHours(24) };
        _d.Vardiyalar.Ekle(_gunduz);
        _d.Vardiyalar.Ekle(_aksam);
    }

    [Fact]
    public void Gecis_eski_atamayi_bir_gun_once_kapatir()
    {
        Servis.Ata(new VardiyaAtama(_kisi, _gunduz, Bugun.AddMonths(-2)));
        Assert.Throws<IsKuraliException>(() => Servis.Ata(new VardiyaAtama(_kisi, _aksam, Bugun)));

        Servis.Gecir(new VardiyaAtama(_kisi, _aksam, Bugun));

        var atamalar = _d.Atamalar.HepsiniGetir();
        Assert.Equal(Bugun.AddDays(-1), atamalar.Single(a => a.Vardiya == _gunduz).Bitis);
        Assert.Equal(_aksam, Servis.Bul(_kisi, Bugun));
        Assert.Equal(_gunduz, Servis.Bul(_kisi, Bugun.AddDays(-3))); // cuma; 6 Aralık pazar
    }

    [Fact]
    public void Ileride_baslayan_atama_varsa_gecis_yapilmaz()
    {
        Servis.Ata(new VardiyaAtama(_kisi, _gunduz, Bugun.AddDays(5)));
        var hata = Assert.Throws<IsKuraliException>(() => Servis.Gecir(new VardiyaAtama(_kisi, _aksam, Bugun)));
        Assert.Contains("12.12.2026", hata.Message);
        Assert.Single(_d.Atamalar.HepsiniGetir());
    }

    [Fact]
    public void Bitis_baslangictan_once_olamaz()
    {
        var a = new VardiyaAtama(_kisi, _gunduz, Bugun);
        Servis.Ata(a);
        Assert.Throws<IsKuraliException>(() => Servis.Bitir(a, Bugun.AddDays(-1)));
        Servis.Bitir(a, Bugun.AddDays(3));
        Assert.Equal(Bugun.AddDays(3), _d.Atamalar.HepsiniGetir().Single().Bitis);
    }

    [Fact]
    public void Atama_durumu_ve_haftalik_saat_hesaplanir()
    {
        var a = new VardiyaAtama(_kisi, _gunduz, Bugun, Bugun.AddDays(9));
        Assert.Equal(("Başlayacak", "Sürüyor", "Bitti"), (a.DurumMetni(Bugun.AddDays(-1)), a.DurumMetni(Bugun.AddDays(9)), a.DurumMetni(Bugun.AddDays(10))));
        Assert.Equal(10, a.GunSayisi);
        Assert.Null(new VardiyaAtama(_kisi, _gunduz, Bugun).GunSayisi);
        // 08-17, varsayılan mola düşülür; hafta içi 5 gün.
        Assert.Equal(5, _gunduz.HaftalikGun);
        Assert.Equal(Math.Round(_gunduz.NetDakika * 5 / 60m, 1), _gunduz.HaftalikSaat);
    }
}
