using System.ComponentModel;
using System.Globalization;
using Microsoft.Extensions.AI;

namespace PersonelTakip.Core.YapayZeka;

/// <summary>
/// Asistanın veri okumak için çağırdığı araçlar. Hepsi yalnızca okur ve <see cref="Depolar.Yetkili"/> deposunu kullanır:
/// model kullanıcının ekranda göremediği bir kaydı araçla da göremez. Ücret ve özlük gibi alanlar ayrıca yetkiye bakılarak eklenir.
/// </summary>
public class AsistanAraclari(Depolar depolar, Kullanici kullanici, Func<DateTime>? saat = null)
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private readonly Func<DateTime> _saat = saat ?? (() => DateTime.Now);

    private bool Var(Yetki y) => kullanici.Var(y);
    private bool Kendim(Personel p) => kullanici.Personel?.Id == p.Id;

    public IList<AITool> Hepsi() =>
    [
        AIFunctionFactory.Create(PersonelAra, "personel_ara"),
        AIFunctionFactory.Create(PuantajOzeti, "puantaj_ozeti"),
        AIFunctionFactory.Create(IzinDurumu, "izin_durumu"),
        AIFunctionFactory.Create(BekleyenTalepler, "bekleyen_talepler"),
        AIFunctionFactory.Create(DepartmanOzetleri, "departman_ozetleri"),
        AIFunctionFactory.Create(Anomaliler, "anomaliler"),
    ];

    [Description("Görülebilen personeli ad, departman ya da şube parçasına göre arar. Hepsi için boş bırakın. En çok 50 kişi döner.")]
    public object PersonelAra([Description("Ad, soyad, departman ya da şube adının bir parçası")] string? arama = null)
    {
        var liste = Personeller(arama).Take(50).Select(p => new
        {
            p.Id, p.AdSoyad, Departman = p.Departman?.Ad, Sube = p.Sube?.Ad, Tur = p.Tur.ToString(),
            IseGiris = p.IseGirisTarihi.ToString("dd.MM.yyyy"),
            AylikBrut = Var(Yetki.BordroGor) || Kendim(p) ? p.Maas : (decimal?)null
        }).ToList();
        return liste.Count == 0 ? Bulunamadi(arama) : liste;
    }

    [Description("Tarih aralığında kişi başı puantaj özeti: çalıştığı/izinli/devamsız gün, çalışılan ve fazla saat, geç kalma ve erken çıkma.")]
    public object PuantajOzeti(
        [Description("Başlangıç, gg.aa.yyyy")] string baslangic,
        [Description("Bitiş, gg.aa.yyyy")] string bitis,
        [Description("İsteğe bağlı ad parçası; boşsa görebildiği herkes")] string? personel = null)
    {
        var (bas, son) = Aralik(baslangic, bitis);
        var gunler = PuantajGunleri(bas, son);
        if (!string.IsNullOrWhiteSpace(personel)) gunler = gunler.Where(g => Eslesir(g.Personel, personel)).ToList();
        return gunler.Count == 0 ? "Bu aralıkta puantaj kaydı yok ya da görme yetkiniz yok." : PuantajHesabi.Ozetle(gunler);
    }

    [Description("Bir kişinin kalan yıllık izni ve bu yılki izin talepleri.")]
    public object IzinDurumu([Description("Ad soyad ya da bir parçası; boşsa sorunun sahibi")] string? personel = null)
    {
        var bulunan = string.IsNullOrWhiteSpace(personel) ? Ben() : Personeller(personel).ToList();
        if (bulunan.Count == 0)
            return string.IsNullOrWhiteSpace(personel)
                ? "Bu hesap bir personel kaydına bağlı değil, kendi izni yok. Kimin iznini öğrenmek istediğini sor."
                : Bulunamadi(personel);
        if (bulunan.Count > 1) return new { Uyari = "Birden fazla kişi eşleşti, hangisi?", Adaylar = bulunan.Select(p => p.AdSoyad).Take(10) };
        var p = bulunan[0];
        if (!Kendim(p) && !Var(Yetki.IzinOnay)) return "Başkasının izin bilgisini görme yetkiniz yok.";
        var bugun = _saat().Date;
        return new
        {
            p.AdSoyad,
            YillikHak = p.YillikIzinHakki(bugun),
            KalanYillik = new IzinServisi(depolar.Izinler).KalanYillikIzin(p, bugun),
            BuYil = depolar.Izinler.HepsiniGetir().Where(i => i.Personel.Id == p.Id && i.Baslangic.Year == bugun.Year)
                .OrderBy(i => i.Baslangic)
                .Select(i => new { Tur = i.Tur.ToString(), Baslangic = i.Baslangic.ToString("dd.MM.yyyy"), Bitis = i.Bitis.ToString("dd.MM.yyyy"), i.Sure, Durum = i.Durum.ToString() })
        };
    }

    [Description("Kullanıcının onay vermesi beklenen izin ve fazla mesai talepleri.")]
    public object BekleyenTalepler()
    {
        var izinler = Var(Yetki.IzinOnay)
            ? depolar.Izinler.HepsiniGetir().Where(i => i.Durum == OnayDurumu.Bekliyor && !Kendim(i.Personel))
                .Select(i => new { i.Personel.AdSoyad, Tur = i.Tur.ToString(), Baslangic = i.Baslangic.ToString("dd.MM.yyyy"), i.Sure, i.Aciklama }).ToList()
            : null;
        var mesailer = Var(Yetki.MesaiOnay)
            ? depolar.Mesailer.HepsiniGetir().Where(m => m.Durum == OnayDurumu.Bekliyor && !Kendim(m.Personel))
                .Select(m => new { m.Personel.AdSoyad, Gun = m.Gun.ToString("dd.MM.yyyy"), m.Saat, m.Aciklama }).ToList()
            : null;
        if (izinler is null && mesailer is null) return "Onay yetkiniz yok; bekleyen talep listesi size gösterilmez.";
        return new { Izinler = izinler, FazlaMesailer = mesailer };
    }

    [Description("Departman bazında bugünkü durum: personel sayısı, gelen, içeride, izinli, bekleyen izin, bu ayki mesai, kıdem. Toplamlar hazır verilir, kendin toplama. Devam oranı en düşük departman ilk sıradadır.")]
    public object DepartmanOzetleri()
    {
        if (!Var(Yetki.PersonelGor)) return "Departman özetini görme yetkiniz yok.";
        var ucret = Var(Yetki.BordroGor);
        var ozetler = new DepartmanServisi(depolar).Ozetler(_saat().Date).OrderBy(d => d.DevamOrani ?? 101).ToList();
        var departmanlar = ozetler.Select(d => new
        {
            d.Ad, d.PersonelSayisi, d.BugunGelen, d.Icerde, d.Izinli, d.BekleyenIzin, d.AylikMesaiSaati, d.OrtalamaKidem, d.DevamOrani,
            AylikMaas = ucret ? d.AylikMaas : (decimal?)null
        }).ToList();
        // Toplamı model değil kod hesaplar; küçük modeller toplamada yanılıyor.
        return new
        {
            Toplam = new
            {
                Personel = ozetler.Sum(d => d.PersonelSayisi), BugunGelen = ozetler.Sum(d => d.BugunGelen), Icerde = ozetler.Sum(d => d.Icerde),
                Izinli = ozetler.Sum(d => d.Izinli), BekleyenIzin = ozetler.Sum(d => d.BekleyenIzin)
            },
            Departmanlar = departmanlar
        };
    }

    [Description("Tarih aralığında olağandışı durumlar: devamsızlık ve örüntüsü, sık geç kalma, mola aşımı, şüpheli giriş-çıkış, fazla mesai sınırı.")]
    public object Anomaliler([Description("Başlangıç, gg.aa.yyyy")] string baslangic, [Description("Bitiş, gg.aa.yyyy")] string bitis)
    {
        if (!Var(Yetki.PuantajGor)) return "Puantaj görme yetkiniz yok.";
        var (bas, son) = Aralik(baslangic, bitis);
        var liste = Bul(bas, son);
        return liste.Count == 0 ? "Bu aralıkta dikkat çeken bir durum bulunmadı." : liste;
    }

    /// <summary>Rapor ekranı da aynı tespiti kullanır.</summary>
    public List<Anomali> Bul(DateTime bas, DateTime son) => AnomaliAnalizi.Bul(PuantajGunleri(bas, son),
        depolar.GirisCikislar.HepsiniGetir(), Var(Yetki.MesaiOnay) || Var(Yetki.BordroGor) ? depolar.Mesailer.HepsiniGetir() : [], bas, son);

    /// <summary>
    /// Puantaj yetkisi yoksa yalnızca kendi günleri. Personel listesi daha geniş görünebilir ama başkasının giriş-çıkışı
    /// gizli olduğu için hesap onları "devamsız" gösterirdi.
    /// </summary>
    public List<PuantajGunu> PuantajGunleri(DateTime bas, DateTime son)
    {
        var gunler = new PuantajHesabi(depolar).Hesapla(bas, son, _saat());
        return Var(Yetki.PuantajGor) ? gunler : gunler.Where(g => Kendim(g.Personel)).ToList();
    }

    /// <summary>Benzer adlar yalnızca görülebilen personelden önerilir. Kapsamı dar olana kaydın var olup olmadığı söylenmez.</summary>
    private object Bulunamadi(string? arama)
    {
        var kelimeler = (arama ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(k => k.Length >= 3).ToList();
        return new
        {
            Sonuc = kullanici.Kapsami() == Kapsam.Tumu ? "Bu adla personel kaydı yok." : "Görebildiğiniz personel içinde bu adla kayıt yok.",
            BenzerAdlar = Personeller(null).Where(p => kelimeler.Any(k => Icerir(p.AdSoyad, k))).Take(5).Select(p => p.AdSoyad).ToList()
        };
    }

    private List<Personel> Ben() => kullanici.Personel is { } p ? [p] : [];

    private IEnumerable<Personel> Personeller(string? arama) => depolar.Personeller.HepsiniGetir()
        .Where(p => string.IsNullOrWhiteSpace(arama) || Eslesir(p, arama))
        .OrderBy(p => p.AdSoyad, StringComparer.Create(Tr, true));

    private static bool Eslesir(Personel p, string arama)
    {
        var a = arama.Trim();
        return Icerir(p.AdSoyad, a) || Icerir(p.Departman?.Ad, a) || Icerir(p.Sube?.Ad, a);
    }

    private static bool Icerir(string? metin, string parca) =>
        metin is not null && Tr.CompareInfo.IndexOf(metin, parca, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    private static (DateTime, DateTime) Aralik(string baslangic, string bitis)
    {
        var bas = Tarih(baslangic);
        var son = Tarih(bitis);
        if (son < bas) (bas, son) = (son, bas);
        // Puantaj her kişi için her günü hesaplar; çok uzun aralık hem yavaş hem modele sığmaz.
        if ((son - bas).TotalDays > 92) throw new ArgumentException("En çok 3 aylık aralık sorgulanabilir.");
        return (bas, son);
    }

    private static DateTime Tarih(string metin) =>
        DateTime.TryParseExact(metin.Trim(), ["dd.MM.yyyy", "d.M.yyyy", "yyyy-MM-dd"], Tr, DateTimeStyles.None, out var t)
            ? t.Date
            : throw new ArgumentException($"Tarih anlaşılamadı: \"{metin}\". gg.aa.yyyy biçiminde verin.");
}
