namespace PersonelTakip.Core;

public class IzinServisi(IDepo<Izin> depo)
{
    /// <summary>Bu izin yılında kalan yıllık izin. Bekleyen talepler de düşülür.</summary>
    public int KalanYillikIzin(Personel personel, DateTime tarih)
    {
        var yilBasi = personel.SonYilDonumu(tarih);
        var yilSonu = yilBasi.AddYears(1).AddDays(-1);
        var kullanilan = depo.HepsiniGetir()
            .Where(i => i.Personel.Id == personel.Id && i is YillikIzin && i.Durum != OnayDurumu.Reddedildi)
            .Sum(i => i.AraliktakiGun(yilBasi, yilSonu));
        return personel.YillikIzinHakki(tarih) - kullanilan;
    }

    public void TalepEt(Izin izin)
    {
        if (izin.Baslangic < izin.Personel.IseGirisTarihi.Date)
            throw new IsKuraliException("İzin, işe giriş tarihinden önce başlayamaz.");
        if (depo.HepsiniGetir().Any(i => i.Personel.Id == izin.Personel.Id && i.Cakisir(izin)))
            throw new IsKuraliException("Bu personelin aynı tarihlerde başka izni var.");
        if (izin is YillikIzin)
        {
            var kalan = KalanYillikIzin(izin.Personel, izin.Baslangic);
            if (izin.GunSayisi > kalan)
                throw new IsKuraliException($"Yıllık izin yetersiz. Kalan: {kalan} gün, istenen: {izin.GunSayisi} gün.");
        }
        depo.Ekle(izin);
    }

    public void Onayla(Izin izin)
    {
        izin.Onayla();
        depo.Guncelle(izin);
    }

    public void Reddet(Izin izin)
    {
        izin.Reddet();
        depo.Guncelle(izin);
    }
}
