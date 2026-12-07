namespace PersonelTakip.Core;

public enum IzinTuru { Yillik, Raporlu, Ucretsiz, Saatlik }

/// <summary>İzin türlerinin ortak atası. Gün sayma ve ücret kuralı türe göre değişir.</summary>
public abstract class Izin : Varlik
{
    protected Izin(Personel personel, DateTime baslangic, DateTime bitis, OnayDurumu durum)
    {
        if (bitis.Date < baslangic.Date)
            throw new IsKuraliException("İzin bitişi başlangıçtan önce olamaz.");
        Personel = personel;
        Baslangic = baslangic.Date;
        Bitis = bitis.Date;
        Durum = durum;
    }

    public Personel Personel { get; }
    public DateTime Baslangic { get; }
    public DateTime Bitis { get; }
    public OnayDurumu Durum { get; private set; }
    public string Aciklama { get; set; } = "";

    public abstract IzinTuru Tur { get; }

    public int GunSayisi => GunSay(Baslangic, Bitis);

    public virtual string Sure => $"{GunSayisi} gün";

    /// <summary>İznin verilen aralığa düşen gün sayısı.</summary>
    public int AraliktakiGun(DateTime bas, DateTime son)
    {
        var b = Baslangic > bas ? Baslangic : bas;
        var s = Bitis < son ? Bitis : son;
        return b > s ? 0 : GunSay(b, s);
    }

    public virtual bool Cakisir(Izin diger) =>
        Durum != OnayDurumu.Reddedildi && diger.Durum != OnayDurumu.Reddedildi
        && Baslangic <= diger.Bitis && diger.Baslangic <= Bitis;

    public void Onayla() => Sonuclandir(OnayDurumu.Onaylandi);

    public void Reddet() => Sonuclandir(OnayDurumu.Reddedildi);

    protected virtual int GunSay(DateTime bas, DateTime son) => (son - bas).Days + 1;

    private void Sonuclandir(OnayDurumu yeni)
    {
        if (Durum != OnayDurumu.Bekliyor)
            throw new IsKuraliException("Yalnızca bekleyen izin sonuçlandırılabilir.");
        Durum = yeni;
    }

    public static Izin Olustur(IzinTuru tur, Personel p, DateTime bas, DateTime bit,
        OnayDurumu durum = OnayDurumu.Bekliyor, TimeSpan? basSaat = null, TimeSpan? bitSaat = null) => tur switch
    {
        IzinTuru.Yillik => new YillikIzin(p, bas, bit, durum),
        IzinTuru.Raporlu => new RaporluIzin(p, bas, bit, durum),
        IzinTuru.Ucretsiz => new UcretsizIzin(p, bas, bit, durum),
        IzinTuru.Saatlik => new SaatlikIzin(p, bas, basSaat ?? default, bitSaat ?? default, durum),
        _ => throw new ArgumentOutOfRangeException(nameof(tur))
    };
}

public class YillikIzin(Personel p, DateTime bas, DateTime bit, OnayDurumu durum = OnayDurumu.Bekliyor)
    : Izin(p, bas, bit, durum)
{
    public override IzinTuru Tur => IzinTuru.Yillik;

    /// <summary>
    /// Hafta tatili (pazar) ve tam gün resmî tatiller yıllık izinden düşmez (4857 s. Kanun, madde 56).
    /// Yarım gün arifeler ve şirketin eklediği tatiller izinden sayılır.
    /// </summary>
    protected override int GunSay(DateTime bas, DateTime son) =>
        Enumerable.Range(0, (son - bas).Days + 1).Select(i => bas.Date.AddDays(i))
            .Count(g => g.DayOfWeek != DayOfWeek.Sunday && !ResmiTatiller.TamGun(g));
}

public class RaporluIzin(Personel p, DateTime bas, DateTime bit, OnayDurumu durum = OnayDurumu.Bekliyor)
    : Izin(p, bas, bit, durum)
{
    public override IzinTuru Tur => IzinTuru.Raporlu;
}

public class UcretsizIzin(Personel p, DateTime bas, DateTime bit, OnayDurumu durum = OnayDurumu.Bekliyor)
    : Izin(p, bas, bit, durum)
{
    public override IzinTuru Tur => IzinTuru.Ucretsiz;
}
