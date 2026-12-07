namespace PersonelTakip.Core;

/// <summary>Tek günlük tatil. Yarım günlükte tatil 13.00'te başlar.</summary>
public class Tatil : Varlik
{
    public const int YarimGunSaati = 13;

    private string _ad = "";

    public DateTime Gun { get; init; }

    public string Ad
    {
        get => _ad;
        init => _ad = string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("Tatil adı boş olamaz.") : value.Trim();
    }

    public bool YarimGun { get; init; }

    /// <summary>Kanundan gelen tatil. Silinemez; yöneticinin eklediği tatilde false.</summary>
    public bool Resmi { get; init; }

    public string Tur => Resmi ? "Resmî" : "Şirket";

    public override string ToString() => YarimGun ? $"{Ad} (yarım gün)" : Ad;
}

/// <summary>
/// 2429 sayılı kanundaki ulusal ve dinî bayramlar. Dinî bayramlar ay takvimine bağlı olduğu için yıl yıl tabloda tutulur;
/// tarihler Diyanet takvimini aktaran haberlerden alındı (bkz. docs/kapsam-yeni-ozellikler.md). Tablonun dışındaki yıllarda
/// yalnızca sabit tatiller döner.
/// </summary>
public static class ResmiTatiller
{
    // Ramazan Bayramı'nın ilk günü (3 gün) ve Kurban Bayramı'nın ilk günü (4 gün). Arifeleri yarım gündür.
    private static readonly Dictionary<int, (DateTime Ramazan, DateTime Kurban)> Bayramlar = new()
    {
        [2025] = (new(2025, 3, 30), new(2025, 6, 6)),
        [2026] = (new(2026, 3, 20), new(2026, 5, 27)),
        [2027] = (new(2027, 3, 9), new(2027, 5, 16))
    };

    public static IEnumerable<int> BayramiBilinenYillar => Bayramlar.Keys;

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, HashSet<DateTime>> TamGunler = new();

    /// <summary>Gün tam gün resmî tatil mi? Yarım gün arifeler sayılmaz.</summary>
    public static bool TamGun(DateTime gun) =>
        TamGunler.GetOrAdd(gun.Year, y => [.. Yil(y).Where(t => !t.YarimGun).Select(t => t.Gun)]).Contains(gun.Date);

    public static List<Tatil> Yil(int yil)
    {
        var liste = new List<Tatil>
        {
            Gun(yil, 1, 1, "Yılbaşı"),
            Gun(yil, 4, 23, "Ulusal Egemenlik ve Çocuk Bayramı"),
            Gun(yil, 5, 1, "Emek ve Dayanışma Günü"),
            Gun(yil, 5, 19, "Atatürk'ü Anma, Gençlik ve Spor Bayramı"),
            Gun(yil, 7, 15, "Demokrasi ve Millî Birlik Günü"),
            Gun(yil, 8, 30, "Zafer Bayramı"),
            Gun(yil, 10, 28, "Cumhuriyet Bayramı arifesi", yarim: true),
            Gun(yil, 10, 29, "Cumhuriyet Bayramı")
        };
        if (Bayramlar.TryGetValue(yil, out var b))
        {
            liste.AddRange(Bayram(b.Ramazan, "Ramazan Bayramı", 3));
            liste.AddRange(Bayram(b.Kurban, "Kurban Bayramı", 4));
        }
        return [.. liste.OrderBy(t => t.Gun)];
    }

    private static IEnumerable<Tatil> Bayram(DateTime ilk, string ad, int gun)
    {
        yield return new Tatil { Gun = ilk.AddDays(-1), Ad = $"{ad} arifesi", YarimGun = true, Resmi = true };
        for (var i = 0; i < gun; i++) yield return new Tatil { Gun = ilk.AddDays(i), Ad = $"{ad} {i + 1}. gün", Resmi = true };
    }

    private static Tatil Gun(int yil, int ay, int gun, string ad, bool yarim = false) =>
        new() { Gun = new DateTime(yil, ay, gun), Ad = ad, YarimGun = yarim, Resmi = true };
}

/// <summary>Resmî tatillerle şirketin eklediği tatilleri birleştirir. Aynı güne ikisi düşerse tam gün olan geçerlidir.</summary>
public class TatilTakvimi
{
    private readonly Dictionary<DateTime, Tatil> _gunler = [];

    public TatilTakvimi(IEnumerable<Tatil> sirketTatilleri)
    {
        foreach (var t in sirketTatilleri) Ekle(t);
    }

    /// <summary>Depodaki şirket tatilleri; resmî tatiller her yıl için istendiğinde eklenir.</summary>
    public static TatilTakvimi Olustur(Depolar depolar) => new(depolar.Tatiller.HepsiniGetir());

    public Tatil? Bul(DateTime gun)
    {
        YiliYukle(gun.Year);
        return _gunler.GetValueOrDefault(gun.Date);
    }

    public bool TamGunTatil(DateTime gun) => Bul(gun) is { YarimGun: false };

    public List<Tatil> Aralik(DateTime bas, DateTime son)
    {
        for (var yil = bas.Year; yil <= son.Year; yil++) YiliYukle(yil);
        return [.. _gunler.Values.Where(t => t.Gun >= bas.Date && t.Gun <= son.Date).OrderBy(t => t.Gun)];
    }

    private readonly HashSet<int> _yuklenenYillar = [];

    private void YiliYukle(int yil)
    {
        if (_yuklenenYillar.Add(yil))
            foreach (var t in ResmiTatiller.Yil(yil)) Ekle(t);
    }

    private void Ekle(Tatil t)
    {
        if (!_gunler.TryGetValue(t.Gun.Date, out var eski) || (eski.YarimGun && !t.YarimGun)) _gunler[t.Gun.Date] = t;
    }
}
