namespace PersonelTakip.Core;

[Flags]
public enum HaftaGunleri
{
    Yok = 0, Pazartesi = 1, Sali = 2, Carsamba = 4, Persembe = 8, Cuma = 16, Cumartesi = 32, Pazar = 64,
    HaftaIci = Pazartesi | Sali | Carsamba | Persembe | Cuma
}

public class Vardiya : Varlik
{
    private string _ad = "";

    public string Ad
    {
        get => _ad;
        set => _ad = string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("Vardiya adı boş olamaz.") : value.Trim();
    }

    public TimeSpan Baslangic { get; set; } = TimeSpan.FromHours(9);
    public TimeSpan Bitis { get; set; } = TimeSpan.FromHours(18);
    public int MolaDakika { get; set; } = 60;
    public int ToleransDakika { get; set; } = 5;
    public HaftaGunleri Gunler { get; set; } = HaftaGunleri.HaftaIci;

    /// <summary>Bitiş başlangıçtan önceyse vardiya ertesi gün biter.</summary>
    public bool GeceVardiyasi => Bitis <= Baslangic;

    public int NetDakika => (int)(BitisZamani(DateTime.MinValue) - BaslangicZamani(DateTime.MinValue)).TotalMinutes - MolaDakika;

    public DateTime BaslangicZamani(DateTime gun) => gun.Date + Baslangic;

    public DateTime BitisZamani(DateTime gun) => gun.Date.AddDays(GeceVardiyasi ? 1 : 0) + Bitis;

    public bool GundeVar(DayOfWeek gun) => Gunler.HasFlag((HaftaGunleri)(1 << (((int)gun + 6) % 7)));

    public void Dogrula()
    {
        if (Gunler == HaftaGunleri.Yok) throw new IsKuraliException("En az bir gün seçin.");
        if (MolaDakika < 0 || ToleransDakika < 0) throw new IsKuraliException("Mola ve tolerans negatif olamaz.");
        if (NetDakika <= 0) throw new IsKuraliException("Mola, vardiya süresinden kısa olmalı.");
    }

    public override string ToString() => $"{Ad} ({Baslangic:hh\\:mm}-{Bitis:hh\\:mm})";
}

/// <summary>Personelin belirli tarihler arasındaki vardiyası. Geçmiş atamalar korunur.</summary>
public class VardiyaAtama : Varlik
{
    public VardiyaAtama(Personel personel, Vardiya vardiya, DateTime baslangic, DateTime? bitis = null)
    {
        if (bitis < baslangic.Date) throw new IsKuraliException("Atama bitişi başlangıçtan önce olamaz.");
        Personel = personel;
        Vardiya = vardiya;
        Baslangic = baslangic.Date;
        Bitis = bitis?.Date;
    }

    public Personel Personel { get; }
    public Vardiya Vardiya { get; }
    public DateTime Baslangic { get; }
    public DateTime? Bitis { get; }

    public bool Kapsar(DateTime gun) => Baslangic <= gun.Date && (Bitis is null || gun.Date <= Bitis);
}

public class VardiyaServisi(Depolar depolar)
{
    public void Ata(VardiyaAtama yeni)
    {
        var cakisan = depolar.Atamalar.HepsiniGetir().Any(a => a.Personel.Id == yeni.Personel.Id
            && a.Baslangic <= (yeni.Bitis ?? DateTime.MaxValue) && yeni.Baslangic <= (a.Bitis ?? DateTime.MaxValue));
        if (cakisan) throw new IsKuraliException("Bu personelin aynı tarihlerde başka vardiyası var.");
        depolar.Atamalar.Ekle(yeni);
    }

    /// <summary>Personelin o gün çalışması gereken vardiya. Yoksa null.</summary>
    public Vardiya? Bul(Personel personel, DateTime gun) =>
        Bul(depolar.Atamalar.HepsiniGetir().Where(a => a.Personel.Id == personel.Id), gun);

    public static Vardiya? Bul(IEnumerable<VardiyaAtama> atamalar, DateTime gun) =>
        atamalar.FirstOrDefault(a => a.Kapsar(gun))?.Vardiya is { } v && v.GundeVar(gun.DayOfWeek) ? v : null;

    /// <summary>Gece vardiyasında gece yarısından sonraki zaman, önceki iş gününe aittir.</summary>
    public static DateTime IsGunu(IEnumerable<VardiyaAtama> atamalar, DateTime zaman)
    {
        var dun = zaman.Date.AddDays(-1);
        return Bul(atamalar, dun) is { GeceVardiyasi: true } v && zaman < v.BitisZamani(dun) ? dun : zaman.Date;
    }
}
