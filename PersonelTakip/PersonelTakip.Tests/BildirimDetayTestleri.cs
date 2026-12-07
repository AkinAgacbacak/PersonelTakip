using PersonelTakip.Core;

namespace PersonelTakip.Tests;

public class BildirimDetayTestleri
{
    private static readonly DateTime Bugun = new(2026, 12, 7);

    private readonly Depolar _d = BellekDeposu.Depolar();

    private Personel Kisi(string ad)
    {
        var p = new TamZamanliPersonel { Ad = ad, Soyad = "Test", BirimUcret = 22500, IseGirisTarihi = new(2020, 1, 1) };
        _d.Personeller.Ekle(p);
        return p;
    }

    [Fact]
    public void Belge_uyarisi_belgeye_baglanir_ve_ayrinti_verir()
    {
        var servis = new OzlukServisi(_d);
        var belge = servis.BelgeEkle(Kisi("İrem"), BelgeTuru.SaglikRaporu, "rapor.pdf", [1, 2], Bugun.AddDays(19));
        servis.BelgeUyarilariniOlustur(Bugun);
        var b = _d.Bildirimler.HepsiniGetir().Single();
        Assert.Equal((BildirimKaynagi.Belge, belge.Id), (b.Kaynak, b.KaynakId));

        var detay = BildirimDetayi.Bul(b, _d, Bugun);
        Assert.Equal(belge.Id, detay.KaynakId);
        Assert.Contains(("Durum", (object?)"19 gün kaldı"), detay.Satirlar);
        Assert.Contains(("Belge türü", (object?)BelgeTuru.SaglikRaporu), detay.Satirlar);
    }

    [Fact]
    public void Kaynagi_olmayan_eski_bildirimler_metinden_bulunur()
    {
        var p = Kisi("Zeynep");
        var k = new GirisCikis(p, Bugun.AddHours(9), Bugun.AddHours(18));
        k.SupheEkle("Konum dışı işlem: Saha çalışması");
        _d.GirisCikislar.Ekle(k);
        _d.GirisCikislar.Ekle(new GirisCikis(p, Bugun.AddDays(-5).AddHours(9), Bugun.AddDays(-5).AddHours(18)));
        var eski = new Bildirim { Tur = BildirimTuru.Suphe, Baslik = "Şüpheli işlem: Zeynep Test", Metin = k.Suphe, Zaman = Bugun.AddHours(9) };

        var detay = BildirimDetayi.Bul(eski, _d, Bugun);
        Assert.Equal((BildirimKaynagi.GirisCikis, k.Id), (detay.Kaynak, detay.KaynakId));
        Assert.Contains(("Şüphe", (object?)k.Suphe), detay.Satirlar);
        Assert.DoesNotContain(detay.Satirlar, s => s.Deger is null or "");

        var belgeUyarisi = new Bildirim { Tur = BildirimTuru.Sistem, Baslik = "Belgenin süresi doldu", Metin = "Silinmiş · yok.pdf" };
        Assert.Equal((BildirimKaynagi.Belge, (int?)null), (BildirimDetayi.Bul(belgeUyarisi, _d, Bugun).Kaynak, BildirimDetayi.Bul(belgeUyarisi, _d, Bugun).KaynakId));
    }

    [Fact]
    public void Duyurunun_gidecegi_kayit_yoktur()
    {
        var detay = BildirimDetayi.Bul(new Bildirim { Tur = BildirimTuru.Duyuru, Baslik = "Tatbikat", Zaman = Bugun }, _d, Bugun);
        Assert.Equal(BildirimKaynagi.Yok, detay.Kaynak);
        Assert.Single(detay.Satirlar);
    }
}
