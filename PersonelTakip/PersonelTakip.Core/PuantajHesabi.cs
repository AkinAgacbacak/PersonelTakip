namespace PersonelTakip.Core;

public enum GunDurumu { Calisti, Iceride, Izinli, Devamsiz, Bekleniyor, PlanYok, Tatil }

/// <summary>Bir personelin bir günü. Süreler dakikadır.</summary>
public record PuantajGunu(Personel Personel, DateTime Gun, Vardiya? Vardiya, GunDurumu Durum, DateTime? IlkGiris,
    DateTime? SonCikis, int CalisilanDakika, int MolaDakika, int GecDakika, int ErkenDakika, int FazlaDakika, string Mazeret,
    int PlanlananDakika = 0, Tatil? Tatil = null)
{
    // Grid, iç içe sanal özelliklerde hata verdiği için düz özellikler.
    public string AdSoyad => Personel.AdSoyad;
    public string VardiyaAdi => Vardiya?.Ad ?? "";
    public string TatilAdi => Tatil?.ToString() ?? "";
    public int MolaAsimi => Vardiya is null ? 0 : Math.Max(0, MolaDakika - Vardiya.MolaDakika);
    public decimal CalisilanSaat => Math.Round(CalisilanDakika / 60m, 2);
    public decimal FazlaSaat => Math.Round(FazlaDakika / 60m, 2);
}

/// <summary>Bir personelin dönem toplamı.</summary>
public record PuantajOzeti(string AdSoyad, int CalistigiGun, int IzinliGun, int DevamsizGun, int TatilGunu, decimal PlanlananSaat,
    decimal CalisilanSaat, decimal FazlaSaat, decimal MolaSaat, int GecKalma, int GecDakika, int ErkenCikma, int ErkenDakika);

/// <summary>Vardiya, giriş-çıkış ve izinleri birleştirip günlük puantajı çıkarır.</summary>
public class PuantajHesabi(Depolar depolar)
{
    public List<PuantajGunu> Hesapla(DateTime bas, DateTime son, DateTime simdi)
    {
        var atamalar = depolar.Atamalar.HepsiniGetir().ToLookup(a => a.Personel.Id);
        var izinler = depolar.Izinler.HepsiniGetir().Where(i => i.Durum == OnayDurumu.Onaylandi).ToLookup(i => i.Personel.Id);
        var kayitlar = depolar.GirisCikislar.HepsiniGetir().Where(k => k.Durum == OnayDurumu.Onaylandi)
            .ToLookup(k => (k.Personel.Id, VardiyaServisi.IsGunu(atamalar[k.Personel.Id], k.Giris)));

        var tatiller = TatilTakvimi.Olustur(depolar);

        var sonuc = new List<PuantajGunu>();
        foreach (var p in depolar.Personeller.HepsiniGetir())
            for (var gun = bas.Date; gun <= son.Date; gun = gun.AddDays(1))
                if (gun >= p.IseGirisTarihi.Date)
                    sonuc.Add(Gun(p, gun, VardiyaServisi.Bul(atamalar[p.Id], gun),
                        kayitlar[(p.Id, gun)].OrderBy(k => k.Giris).ToList(), izinler[p.Id].ToList(), tatiller.Bul(gun), simdi));
        return sonuc;
    }

    public static List<PuantajOzeti> Ozetle(IEnumerable<PuantajGunu> gunler) => gunler
        .GroupBy(g => g.Personel.Id)
        .Select(g => new PuantajOzeti(g.First().AdSoyad,
            g.Count(x => x.Durum is GunDurumu.Calisti or GunDurumu.Iceride),
            g.Count(x => x.Durum == GunDurumu.Izinli), g.Count(x => x.Durum == GunDurumu.Devamsiz),
            g.Count(x => x.Durum == GunDurumu.Tatil),
            Saat(g.Sum(x => x.PlanlananDakika)), Saat(g.Sum(x => x.CalisilanDakika)), Saat(g.Sum(x => x.FazlaDakika)),
            Saat(g.Sum(x => x.MolaDakika)), g.Count(x => x.GecDakika > 0), g.Sum(x => x.GecDakika),
            g.Count(x => x.ErkenDakika > 0), g.Sum(x => x.ErkenDakika)))
        .ToList();

    private static decimal Saat(int dakika) => Math.Round(dakika / 60m, 2);

    private static PuantajGunu Gun(Personel p, DateTime gun, Vardiya? vardiya, List<GirisCikis> kayitlar,
        List<Izin> izinler, Tatil? tatil, DateTime simdi)
    {
        var acik = kayitlar.Any(k => k.Cikis is null);
        DateTime? ilk = kayitlar.Count > 0 ? kayitlar[0].Giris : null;
        DateTime? son = acik ? null : kayitlar.Max(k => k.Cikis);
        var calisilan = kayitlar.Sum(k => k.CalisilanDakika);
        var tamGunIzin = izinler.Any(i => i is not SaatlikIzin && i.Baslangic <= gun && gun <= i.Bitis);
        var saatlikler = izinler.OfType<SaatlikIzin>().ToList();

        // Tatil, vardiyanın başladığı güne göre belirlenir. Yarım günde plan 13.00'te biter; vardiya o saatte
        // veya sonra başlıyorsa bütünüyle tatile düşer.
        var planBit = vardiya?.BitisZamani(gun);
        var tamGunTatil = tatil is { YarimGun: false };
        if (tatil is { YarimGun: true } && vardiya is not null)
        {
            var kesim = gun.Date.AddHours(Tatil.YarimGunSaati);
            if (vardiya.BaslangicZamani(gun) >= kesim) tamGunTatil = true;
            else if (planBit > kesim) planBit = kesim;
        }

        var planlanan = vardiya is null || tamGunIzin || tamGunTatil ? 0
            : Math.Min(vardiya.NetDakika, (int)(planBit!.Value - vardiya.BaslangicZamani(gun)).TotalMinutes);

        int gec = 0, erken = 0;
        if (vardiya is not null && !tamGunIzin && !tamGunTatil)
        {
            var planBas = vardiya.BaslangicZamani(gun);
            if (ilk is { } g) gec = Sapma(planBas, g);
            if (son is { } c) erken = Sapma(c, planBit!.Value);

            // Saatlik izinle örtüşen kısım gecikme sayılmaz; tolerans içindeki sapma da sayılmaz.
            int Sapma(DateTime a, DateTime b)
            {
                if (b <= a) return 0;
                var dakika = (int)(b - a).TotalMinutes - saatlikler.Sum(i => i.OrtusenDakika(a, b));
                return dakika > vardiya.ToleransDakika ? dakika : 0;
            }
        }

        var durum = kayitlar.Count > 0 ? (acik ? GunDurumu.Iceride : GunDurumu.Calisti)
            : tamGunTatil ? GunDurumu.Tatil
            : tamGunIzin ? GunDurumu.Izinli
            : vardiya is null ? GunDurumu.PlanYok
            : simdi < planBit ? GunDurumu.Bekleniyor
            : GunDurumu.Devamsiz;

        // Açık kayıt bitmeden fazla mesai hesaplanmaz. Plansız, izinli veya tatil gününde çalışmanın hepsi fazladır
        // (4857 sayılı Kanun, madde 47); yarım günde 13.00 sonrası çalışma da plan dışında kalır.
        var fazla = acik ? 0 : Math.Max(0, calisilan - planlanan);
        return new PuantajGunu(p, gun, vardiya, durum, ilk, son, calisilan, kayitlar.Sum(k => k.MolaDakika), gec, erken,
            fazla, string.Join("; ", kayitlar.Select(k => k.Mazeret).Where(m => m != "")), planlanan, tatil);
    }
}
