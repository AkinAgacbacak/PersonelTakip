namespace PersonelTakip.Core.YapayZeka;

/// <summary>Sohbetteki tek satır. Araç sonuçları saklanmaz; yalnızca kullanıcının gördüğü metin saklanır.</summary>
public record SohbetMesaji(bool Kullanici, string Metin);

/// <summary>Yöneticinin saklanan asistan sohbeti.</summary>
public class Sohbet : Varlik
{
    public required int KullaniciId { get; init; }
    public required string Baslik { get; init; }
    public DateTime Guncelleme { get; set; }
    public List<SohbetMesaji> Mesajlar { get; init; } = [];
}

/// <summary>
/// Sohbet geçmişi. Yalnızca gerçek yönetici hesabında açıktır ve herkes yalnızca kendi sohbetini görür.
/// Örnek Yönetici oturumu (Id 0) ortak olduğu için saklanmaz; rolü değişen kullanıcıya eski sohbetleri açılmaz.
/// Sohbetlerde personel verisi bulunduğundan <see cref="SaklamaGunu"/> gün sonra silinir.
/// </summary>
public class SohbetGecmisi(IDepo<Sohbet> depo, Kullanici kullanici, Func<DateTime>? saat = null)
{
    public const int SaklamaGunu = 90;
    private const int EnUzunBaslik = 60;

    private readonly Func<DateTime> _saat = saat ?? (() => DateTime.Now);

    public bool Acik => kullanici.Rol == Rol.Yonetici && kullanici.Id != 0;

    /// <summary>En son konuşulan üstte.</summary>
    public List<Sohbet> Listele() => Acik
        ? depo.HepsiniGetir().Where(s => s.KullaniciId == kullanici.Id && !Eski(s, _saat())).OrderByDescending(s => s.Guncelleme).ToList()
        : [];

    /// <summary>Soru ve yanıtı ekler. Sohbet yoksa ilk soruyu başlık yaparak açar. Geçmiş kapalıysa null döner.</summary>
    public Sohbet? Ekle(Sohbet? sohbet, string soru, string yanit)
    {
        if (!Acik) return null;
        // Bu arada geçmişten silindiyse yeniden açılır.
        if (sohbet is not null && Listele().All(s => s.Id != sohbet.Id)) sohbet = null;
        var yeni = sohbet is null;
        sohbet ??= new Sohbet { KullaniciId = kullanici.Id, Baslik = Kisalt(soru) };
        sohbet.Mesajlar.Add(new(true, soru));
        sohbet.Mesajlar.Add(new(false, yanit));
        sohbet.Guncelleme = _saat();
        if (yeni) depo.Ekle(sohbet);
        else depo.Guncelle(sohbet);
        return sohbet;
    }

    public void Sil(int id)
    {
        if (Listele().Any(s => s.Id == id)) depo.Sil(id);
    }

    public void HepsiniSil() => Listele().ForEach(s => depo.Sil(s.Id));

    /// <summary>Süresi dolan bütün sohbetleri siler. Her oturum açılışında yetkiye bakılmadan çalışır.</summary>
    public static void EskileriSil(IDepo<Sohbet> depo, DateTime simdi)
    {
        foreach (var s in depo.HepsiniGetir().Where(s => Eski(s, simdi)).ToList()) depo.Sil(s.Id);
    }

    private static bool Eski(Sohbet s, DateTime simdi) => s.Guncelleme < simdi.AddDays(-SaklamaGunu);

    private static string Kisalt(string metin)
    {
        var tek = string.Join(' ', metin.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return tek.Length <= EnUzunBaslik ? tek : tek[..(EnUzunBaslik - 1)].TrimEnd() + "…";
    }
}
