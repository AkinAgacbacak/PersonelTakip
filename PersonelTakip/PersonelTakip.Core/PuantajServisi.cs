namespace PersonelTakip.Core;

public class PuantajServisi(IDepo<GirisCikis> depo)
{
    public GirisCikis? AcikKayit(Personel personel) =>
        depo.HepsiniGetir().FirstOrDefault(k => k.Personel.Id == personel.Id && k.Cikis is null && k.Durum != OnayDurumu.Reddedildi);

    public void GirisYap(Personel personel, DateTime zaman) => GirisYap(new GirisCikis(personel, zaman));

    public void GirisYap(GirisCikis yeni)
    {
        if (AcikKayit(yeni.Personel) is not null)
            throw new IsKuraliException($"{yeni.Personel.AdSoyad} zaten içeride.");
        Ekle(yeni);
    }

    public void CikisYap(Personel personel, DateTime zaman)
    {
        var kayit = AcikKayit(personel)
            ?? throw new IsKuraliException($"{personel.AdSoyad} için açık giriş kaydı yok.");
        kayit.CikisYap(zaman);
        depo.Guncelle(kayit);
    }

    public void Ekle(GirisCikis yeni)
    {
        var yeniSon = yeni.Cikis ?? DateTime.MaxValue;
        var cakisan = depo.HepsiniGetir().Any(k => k.Personel.Id == yeni.Personel.Id && k.Durum != OnayDurumu.Reddedildi
            && k.Giris < yeniSon && yeni.Giris < (k.Cikis ?? DateTime.MaxValue));
        if (cakisan) throw new IsKuraliException("Bu saatlerde başka bir giriş-çıkış kaydı var.");
        depo.Ekle(yeni);
    }
}
