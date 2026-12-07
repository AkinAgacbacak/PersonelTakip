namespace PersonelTakip.Core;

public class SaatlikPersonel : PuantajliPersonel
{
    /// <summary>Bu saatin üstü fazla mesai sayılır.</summary>
    public const decimal AylikNormalSaat = 180;

    /// <summary>Fazla mesai saati %50 zamlı ödenir (4857, madde 41).</summary>
    public const decimal FazlaMesaiKatsayisi = 1.5m;

    public override PersonelTuru Tur => PersonelTuru.Saatlik;

    protected override decimal UcretHesapla(decimal saat)
    {
        var normalSaat = Math.Min(saat, AylikNormalSaat);
        var fazlaSaat = saat - normalSaat;
        return BirimUcret * (normalSaat + fazlaSaat * FazlaMesaiKatsayisi);
    }

    protected override decimal MiktarHesapla(IEnumerable<GirisCikis> kayitlar) =>
        Math.Round(kayitlar.Sum(k => k.Saat), 2);
}
