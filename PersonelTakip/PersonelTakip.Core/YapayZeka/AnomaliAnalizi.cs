namespace PersonelTakip.Core.YapayZeka;

public enum AnomaliOnemi { Bilgi, Dikkat, Kritik }

/// <summary>Dönemde dikkat çeken bir durum. Yapay zekâ bunları yorumlar; kendisi uydurmaz.</summary>
public record Anomali(string AdSoyad, string Tur, string Aciklama, AnomaliOnemi Onem);

/// <summary>
/// Olağandışı devam örüntülerini kuralla bulur. Tespit kodda, yorum modelde yapılır:
/// böylece rapor her seferinde aynı bulgulara dayanır, test edilebilir ve model sayı uyduramaz.
/// </summary>
public static class AnomaliAnalizi
{
    public static List<Anomali> Bul(IReadOnlyCollection<PuantajGunu> gunler, IEnumerable<GirisCikis> kayitlar,
        IEnumerable<Mesai> mesailer, DateTime bas, DateTime son)
    {
        var sonuc = new List<Anomali>();
        foreach (var kisi in gunler.GroupBy(g => g.Personel.Id))
        {
            var ad = kisi.First().AdSoyad;
            var ozet = PuantajHesabi.Ozetle(kisi).Single();
            var planliGun = ozet.CalistigiGun + ozet.DevamsizGun;

            if (ozet.DevamsizGun > 0)
            {
                var devamsiz = kisi.Where(g => g.Durum == GunDurumu.Devamsiz).Select(g => g.Gun).ToList();
                sonuc.Add(new(ad, "Devamsızlık", $"{ozet.DevamsizGun} gün izinsiz gelmedi ({string.Join(", ", devamsiz.Select(g => g.ToString("dd.MM")))}).",
                    ozet.DevamsizGun >= 3 ? AnomaliOnemi.Kritik : AnomaliOnemi.Dikkat));
                // Hafta sonuna bitişik devamsızlık sık görülen bir örüntüdür.
                var bitisik = devamsiz.Count(g => g.DayOfWeek is DayOfWeek.Monday or DayOfWeek.Friday);
                if (bitisik >= 2 && bitisik * 10 >= devamsiz.Count * 6)
                    sonuc.Add(new(ad, "Devamsızlık örüntüsü", $"Gelmediği {devamsiz.Count} günün {bitisik}'i pazartesi ya da cuma.", AnomaliOnemi.Dikkat));
            }

            if (GecKalmaDegerlendir(ozet, planliGun) is { } gec) sonuc.Add(gec with { AdSoyad = ad });

            var molaAsimi = kisi.Sum(g => g.MolaAsimi);
            if (molaAsimi >= 60)
                sonuc.Add(new(ad, "Mola aşımı", $"Dönemde vardiya molasını toplam {molaAsimi} dakika aştı.", AnomaliOnemi.Bilgi));
        }

        foreach (var k in kayitlar.Where(k => k.Suphe != "" && k.Giris.Date >= bas.Date && k.Giris.Date <= son.Date).GroupBy(k => k.Personel.Id))
            sonuc.Add(new(k.First().Personel.AdSoyad, "Şüpheli giriş-çıkış",
                $"{k.Count()} kayıt şüpheli işaretli: {string.Join("; ", k.Select(x => x.Suphe).Distinct().Take(3))}.", AnomaliOnemi.Dikkat));

        // Fazla mesai yıllık sınırı (270 saat) takvim yılına göre işler.
        foreach (var m in mesailer.Where(m => m.Durum == OnayDurumu.Onaylandi && m.Gun.Year == son.Year).GroupBy(m => m.Personel.Id))
        {
            var dakika = m.Sum(x => x.Dakika);
            if (dakika * 10 < MesaiServisi.YillikSinirDakika * 8) continue;
            sonuc.Add(new(m.First().Personel.AdSoyad, "Fazla mesai sınırı",
                $"{son.Year} yılında onaylı fazla mesai {dakika / 60} saat; yasal sınır {MesaiServisi.YillikSinirDakika / 60} saat.",
                dakika >= MesaiServisi.YillikSinirDakika ? AnomaliOnemi.Kritik : AnomaliOnemi.Dikkat));
        }

        return sonuc.OrderByDescending(a => a.Onem).ThenBy(a => a.AdSoyad).ToList();
    }

    /// <summary>
    /// Geç kalma ne zaman "örüntü" sayılır? Ad soyadı çağıran doldurur, burada boş bırakılabilir.
    /// <paramref name="ozet"/>.GecKalma: geç kalınan gün sayısı, <paramref name="ozet"/>.GecDakika: toplam geç dakika
    /// (vardiya toleransı zaten düşülmüş), <paramref name="planliGun"/>: gelmesi beklenen gün sayısı.
    /// Örüntü yoksa null döner.
    /// </summary>
    internal static Anomali? GecKalmaDegerlendir(PuantajOzeti ozet, int planliGun)
    {
        // TODO: Geç kalma eşiklerini burada belirleyin.
        return null;
    }
}
