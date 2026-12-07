namespace PersonelTakip.Core;

/// <summary>Bir günün fazla mesaisi. Yalnızca onaylanan mesai bordroya girer.</summary>
public class Mesai : Varlik
{
    public Mesai(Personel personel, DateTime gun, int dakika, string aciklama = "", OnayDurumu durum = OnayDurumu.Bekliyor)
    {
        if (dakika is <= 0 or > 24 * 60) throw new IsKuraliException("Mesai süresi 1 dakika ile 24 saat arasında olmalı.");
        Personel = personel;
        Gun = gun.Date;
        Dakika = dakika;
        Aciklama = aciklama;
        Durum = durum;
    }

    public Personel Personel { get; }
    public DateTime Gun { get; }
    public int Dakika { get; }
    public decimal Saat => Math.Round(Dakika / 60m, 2);
    public string Aciklama { get; }
    public OnayDurumu Durum { get; private set; }

    public void Sonuclandir(bool onay)
    {
        if (Durum != OnayDurumu.Bekliyor) throw new IsKuraliException("Yalnızca bekleyen mesai sonuçlandırılabilir.");
        Durum = onay ? OnayDurumu.Onaylandi : OnayDurumu.Reddedildi;
    }
}

public class MesaiServisi(Depolar depolar)
{
    /// <summary>Yıllık fazla çalışma sınırı (4857, madde 41).</summary>
    public const int YillikSinirDakika = 270 * 60;

    public void Ekle(Mesai mesai)
    {
        if (depolar.Mesailer.HepsiniGetir().Any(m => m.Personel.Id == mesai.Personel.Id && m.Gun == mesai.Gun))
            throw new IsKuraliException("Bu personelin o gün için mesai kaydı var.");
        depolar.Mesailer.Ekle(mesai);
    }

    /// <summary>Puantajda görünen fazla çalışmaları onay bekleyen mesaiye çevirir. Eklenen sayısını döndürür.</summary>
    public int PuantajdanAktar(DateTime bas, DateTime son, DateTime simdi)
    {
        var varOlanlar = depolar.Mesailer.HepsiniGetir().Select(m => (m.Personel.Id, m.Gun)).ToHashSet();
        var yeniler = new PuantajHesabi(depolar).Hesapla(bas, son, simdi)
            .Where(g => g.FazlaDakika > 0 && !varOlanlar.Contains((g.Personel.Id, g.Gun))).ToList();
        foreach (var g in yeniler)
            depolar.Mesailer.Ekle(new Mesai(g.Personel, g.Gun, g.FazlaDakika, "Puantajdan aktarıldı"));
        return yeniler.Count;
    }

    public void Onayla(Mesai mesai)
    {
        var yilToplami = depolar.Mesailer.HepsiniGetir()
            .Where(m => m.Personel.Id == mesai.Personel.Id && m.Durum == OnayDurumu.Onaylandi && m.Gun.Year == mesai.Gun.Year)
            .Sum(m => m.Dakika);
        if (yilToplami + mesai.Dakika > YillikSinirDakika)
            throw new IsKuraliException($"Yıllık 270 saat sınırı aşılıyor. Onaylı mesai: {yilToplami / 60m:n1} saat.");
        mesai.Sonuclandir(true);
        depolar.Mesailer.Guncelle(mesai);
    }

    public void Reddet(Mesai mesai)
    {
        mesai.Sonuclandir(false);
        depolar.Mesailer.Guncelle(mesai);
    }
}
