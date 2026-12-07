namespace PersonelTakip.Core;

/// <summary>Gün içinde birkaç saatlik ücretli izin. Yıllık izinden düşmez.</summary>
public class SaatlikIzin : Izin
{
    public SaatlikIzin(Personel personel, DateTime gun, TimeSpan baslangicSaati, TimeSpan bitisSaati,
        OnayDurumu durum = OnayDurumu.Bekliyor) : base(personel, gun, gun, durum)
    {
        if (bitisSaati <= baslangicSaati) throw new IsKuraliException("İzin bitiş saati başlangıçtan sonra olmalı.");
        BaslangicSaati = baslangicSaati;
        BitisSaati = bitisSaati;
    }

    public TimeSpan BaslangicSaati { get; }
    public TimeSpan BitisSaati { get; }

    public override IzinTuru Tur => IzinTuru.Saatlik;

    public override string Sure => $"{BaslangicSaati:hh\\:mm}-{BitisSaati:hh\\:mm}";

    public override bool Cakisir(Izin diger) => base.Cakisir(diger)
        && (diger is not SaatlikIzin s || (BaslangicSaati < s.BitisSaati && s.BaslangicSaati < BitisSaati));

    /// <summary>İznin verilen zaman aralığına düşen dakikası.</summary>
    public int OrtusenDakika(DateTime bas, DateTime son)
    {
        var b = Baslangic + BaslangicSaati > bas ? Baslangic + BaslangicSaati : bas;
        var s = Baslangic + BitisSaati < son ? Baslangic + BitisSaati : son;
        return s > b ? (int)(s - b).TotalMinutes : 0;
    }

    protected override int GunSay(DateTime bas, DateTime son) => 0;
}
