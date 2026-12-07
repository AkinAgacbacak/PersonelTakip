namespace PersonelTakip.Core;

/// <summary>
/// Bir personelin bir aylık bordrosu: brüt kazanç, yasal kesintiler ve net. Basitleştirme: teşvik, engellilik indirimi,
/// stajyer ve emekli istisnaları uygulanmaz; her personel normal SGK'lı çalışan sayılır.
/// </summary>
public record BordroSatiri(Personel Personel, DateTime Donem, decimal Kazanc, int UcretsizIzinGunu, decimal Kesinti,
    decimal Mesai = 0)
{
    public decimal Odenecek => Kazanc + Mesai - Kesinti;

    /// <summary>Hesaplayan servis doldurur. Elle oluşturulan satırda kesinti yoktur.</summary>
    public NetBordro Net { get; init; } = NetBordro.Bos;

    // Grid "Personel.Tur" yolunu ilk satırın alt sınıfına bağlar ve karışık türlerde hata verir.
    public PersonelTuru Tur => Personel.Tur;
    public decimal YasalKesinti => Net.ToplamKesinti;
    public decimal SgkIsci => Net.SgkIsci;
    public decimal IssizlikIsci => Net.IssizlikIsci;
    public decimal GelirVergisi => Net.GelirVergisi;
    public decimal DamgaVergisi => Net.DamgaVergisi;
    public decimal NetOdenecek => Net.NetOdenecek;
    public decimal IsverenMaliyeti => Net.IsverenMaliyeti;
}

/// <summary>Brütten nete hesabın bütün ara değerleri. Tutarlar TL, kuruşa yuvarlanmış.</summary>
public record NetBordro(decimal Brut, decimal SgkMatrahi, decimal SgkIsci, decimal IssizlikIsci, decimal GelirVergisiMatrahi,
    decimal KumulatifMatrah, decimal HesaplananGelirVergisi, decimal GelirVergisiIstisnasi, decimal HesaplananDamga,
    decimal DamgaIstisnasi, decimal SgkIsveren, decimal IssizlikIsveren, int OranYili)
{
    public static readonly NetBordro Bos = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

    public decimal GelirVergisi => HesaplananGelirVergisi - GelirVergisiIstisnasi;
    public decimal DamgaVergisi => HesaplananDamga - DamgaIstisnasi;
    public decimal ToplamKesinti => SgkIsci + IssizlikIsci + GelirVergisi + DamgaVergisi;
    public decimal NetOdenecek => Brut - ToplamKesinti;
    public decimal IsverenMaliyeti => Brut + SgkIsveren + IssizlikIsveren;
}

/// <summary>Yıla göre değişen bordro oranları. Kaynaklar docs/kapsam-yeni-ozellikler.md içinde.</summary>
public record BordroParametreleri(int Yil, decimal BrutAsgariUcret, decimal SgkTavani, decimal SgkIsciOrani,
    decimal IssizlikIsciOrani, decimal SgkIsverenOrani, decimal IssizlikIsverenOrani, decimal DamgaOrani,
    (decimal UstSinir, decimal Oran)[] Dilimler)
{
    private static readonly Dictionary<int, BordroParametreleri> Yillar = new()
    {
        // 2026: asgari ücret yıl boyu 33.030 TL (ara zam yok). Gelir vergisi: GVK 103, 332 seri no.lu tebliğ (ücret tarifesi).
        [2026] = new(2026, 33_030m, 297_270m, 0.14m, 0.01m, 0.2175m, 0.02m, 0.00759m,
            [(190_000m, 0.15m), (400_000m, 0.20m), (1_500_000m, 0.27m), (5_300_000m, 0.35m), (decimal.MaxValue, 0.40m)])
    };

    /// <summary>Tanımlı olmayan yılda en yakın yılın oranları kullanılır; satırdaki OranYili bunu gösterir.</summary>
    public static BordroParametreleri Bul(int yil) =>
        Yillar.TryGetValue(yil, out var p) ? p : Yillar[Yillar.Keys.MinBy(y => Math.Abs(y - yil))];

    /// <summary>Kümülatif matraha düşen toplam gelir vergisi (artan oranlı tarife).</summary>
    public decimal Vergi(decimal matrah)
    {
        decimal vergi = 0, alt = 0;
        foreach (var (ust, oran) in Dilimler)
        {
            if (matrah <= alt) break;
            vergi += (Math.Min(matrah, ust) - alt) * oran;
            alt = ust;
        }
        return Yuvarla(vergi);
    }

    /// <summary>Asgari ücretin SGK ve işsizlik payı düşülmüş gelir vergisi matrahı.</summary>
    public decimal AsgariMatrah => BrutAsgariUcret - Yuvarla(BrutAsgariUcret * SgkIsciOrani) - Yuvarla(BrutAsgariUcret * IssizlikIsciOrani);

    /// <param name="brut">Ayın brüt ödenecek tutarı.</param>
    /// <param name="ay">Yılın kaçıncı ayı; asgari ücret istisnası da kümülatif hesaplanır.</param>
    /// <param name="kumulatifMatrah">Aynı yılın önceki aylarındaki gelir vergisi matrahları toplamı.</param>
    public NetBordro Hesapla(decimal brut, int ay, decimal kumulatifMatrah)
    {
        brut = Math.Max(0, Yuvarla(brut));
        var sgkMatrahi = Math.Min(brut, SgkTavani);
        var sgk = Yuvarla(sgkMatrahi * SgkIsciOrani);
        var issizlik = Yuvarla(sgkMatrahi * IssizlikIsciOrani);
        var gvMatrahi = brut - sgk - issizlik;

        var hesaplanan = Vergi(kumulatifMatrah + gvMatrahi) - Vergi(kumulatifMatrah);
        // Asgari ücret istisnası: asgari ücretlinin o ay ödeyeceği vergi kadar (GVK 23/18).
        var asgariOnceki = AsgariMatrah * (ay - 1);
        var istisna = Math.Min(hesaplanan, Vergi(asgariOnceki + AsgariMatrah) - Vergi(asgariOnceki));

        var damga = Yuvarla(brut * DamgaOrani);
        var damgaIstisnasi = Math.Min(damga, Yuvarla(BrutAsgariUcret * DamgaOrani));

        return new NetBordro(brut, sgkMatrahi, sgk, issizlik, gvMatrahi, kumulatifMatrah, hesaplanan, istisna, damga, damgaIstisnasi,
            Yuvarla(sgkMatrahi * SgkIsverenOrani), Yuvarla(sgkMatrahi * IssizlikIsverenOrani), Yil);
    }

    private static decimal Yuvarla(decimal tutar) => Math.Round(tutar, 2, MidpointRounding.AwayFromZero);
}

public class BordroServisi(Depolar depolar)
{
    /// <summary>Ayın bordrosu. Gelir vergisi için yılın önceki aylarının brütleri de hesaplanır.</summary>
    public List<BordroSatiri> Hesapla(int yil, int ay)
    {
        var veri = new Veri(depolar);
        var parametre = BordroParametreleri.Bul(yil);
        return veri.Personeller.Where(p => p.IseGirisTarihi <= new DateTime(yil, ay, 1).AddMonths(1).AddDays(-1))
            .Select(p =>
            {
                decimal kumulatif = 0;
                for (var onceki = 1; onceki < ay; onceki++)
                    if (p.IseGirisTarihi < new DateTime(yil, onceki, 1).AddMonths(1))
                        kumulatif += parametre.Hesapla(Brut(p, yil, onceki, veri).Odenecek, onceki, kumulatif).GelirVergisiMatrahi;
                var satir = Brut(p, yil, ay, veri);
                return satir with { Net = parametre.Hesapla(satir.Odenecek, ay, kumulatif) };
            })
            .ToList();
    }

    private static BordroSatiri Brut(Personel p, int yil, int ay, Veri veri)
    {
        var ayBasi = new DateTime(yil, ay, 1);
        var aySonu = ayBasi.AddMonths(1).AddDays(-1);
        var kayitlar = veri.Kayitlar[p.Id].Where(k => k.Giris >= ayBasi && k.Giris < ayBasi.AddMonths(1)).ToList();
        var gun = veri.Ucretsizler[p.Id].Sum(i => i.AraliktakiGun(ayBasi, aySonu));
        var mesai = veri.Mesailer[p.Id].Where(m => m.Gun >= ayBasi && m.Gun <= aySonu).Sum(m => m.Dakika);
        return new BordroSatiri(p, ayBasi, p.AylikKazanc(kayitlar), gun, p.UcretsizIzinKesintisi(gun), p.FazlaMesaiUcreti(mesai));
    }

    /// <summary>Depolar bir kez okunur; on iki ayın hesabı aynı listeden yapılır.</summary>
    private sealed class Veri(Depolar d)
    {
        public readonly List<Personel> Personeller = d.Personeller.HepsiniGetir();

        public readonly ILookup<int, GirisCikis> Kayitlar = d.GirisCikislar.HepsiniGetir()
            .Where(k => k.Durum == OnayDurumu.Onaylandi && k.Cikis is not null).ToLookup(k => k.Personel.Id);

        public readonly ILookup<int, Izin> Ucretsizler = d.Izinler.HepsiniGetir()
            .Where(i => i is UcretsizIzin && i.Durum == OnayDurumu.Onaylandi).ToLookup(i => i.Personel.Id);

        public readonly ILookup<int, Mesai> Mesailer = d.Mesailer.HepsiniGetir()
            .Where(m => m.Durum == OnayDurumu.Onaylandi).ToLookup(m => m.Personel.Id);
    }
}
