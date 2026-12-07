namespace PersonelTakip.Core;

public class Stajyer : PuantajliPersonel
{
    public override PersonelTuru Tur => PersonelTuru.Stajyer;

    public override int YillikIzinHakki(DateTime tarih) => 0;

    protected override decimal UcretHesapla(decimal gun) => BirimUcret * gun;

    protected override decimal MiktarHesapla(IEnumerable<GirisCikis> kayitlar) =>
        kayitlar.Where(k => k.Cikis is not null).Select(k => k.Giris.Date).Distinct().Count();
}
