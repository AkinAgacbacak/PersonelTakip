namespace PersonelTakip.Core;

/// <summary>Departman listesinin bir satırı: kadro, maliyet ve o günün devam durumu.</summary>
public record DepartmanOzeti(Departman Departman, IReadOnlyList<Personel> Personeller)
{
    public string Ad => Departman.Ad;
    public int PersonelSayisi => Personeller.Count;
    public int TamZamanli => Personeller.Count(p => p.Tur == PersonelTuru.TamZamanli);
    public int Saatlik => Personeller.Count(p => p.Tur == PersonelTuru.Saatlik);
    public int Stajyer => Personeller.Count(p => p.Tur == PersonelTuru.Stajyer);

    public string Subeler => string.Join(", ", Personeller.Select(p => p.Sube?.Ad).OfType<string>().Distinct().Order());

    /// <summary>Puantajlı türlerde tahmini aylık tutar (<see cref="Personel.Maas"/>).</summary>
    public decimal AylikMaas => Personeller.Sum(p => p.Maas);
    public decimal OrtalamaMaas => PersonelSayisi == 0 ? 0 : Math.Round(AylikMaas / PersonelSayisi, 2);

    public decimal OrtalamaKidem { get; init; }
    public int BugunGelen { get; init; }
    public int Icerde { get; init; }
    public int Izinli { get; init; }
    public int BekleyenIzin { get; init; }
    public decimal AylikMesaiSaati { get; init; }
    public int AcikZimmet { get; init; }

    /// <summary>İzinli olmayanların yüzde kaçı bugün giriş yaptı. Beklenen kimse yoksa boş.</summary>
    public decimal? DevamOrani => PersonelSayisi - Izinli is var beklenen and > 0
        ? Math.Round(100m * Math.Min(BugunGelen, beklenen) / beklenen, 1)
        : null;
}

public class DepartmanServisi(Depolar depolar)
{
    public List<DepartmanOzeti> Ozetler(DateTime bugun)
    {
        bugun = bugun.Date;
        var ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
        var personeller = depolar.Personeller.HepsiniGetir().Where(p => p.Departman is not null)
            .ToLookup(p => p.Departman!.Id);
        var kayitlar = depolar.GirisCikislar.HepsiniGetir().Where(k => k.Giris.Date == bugun).ToList();
        var izinler = depolar.Izinler.HepsiniGetir();
        var mesailer = depolar.Mesailer.HepsiniGetir()
            .Where(m => m.Durum == OnayDurumu.Onaylandi && m.Gun >= ayBasi && m.Gun <= bugun).ToList();
        var zimmetler = depolar.Zimmetler.HepsiniGetir().Where(z => z.Acik).ToList();

        return [.. depolar.Departmanlar.HepsiniGetir().OrderBy(d => d.Ad).Select(d =>
        {
            var kadro = personeller[d.Id].OrderBy(p => p.AdSoyad).ToList();
            var idler = kadro.Select(p => p.Id).ToHashSet();
            return new DepartmanOzeti(d, kadro)
            {
                OrtalamaKidem = kadro.Count == 0 ? 0
                    : Math.Round((decimal)kadro.Average(p => (bugun - p.IseGirisTarihi).TotalDays / 365.25), 1),
                BugunGelen = kayitlar.Where(k => idler.Contains(k.Personel.Id)).Select(k => k.Personel.Id).Distinct().Count(),
                Icerde = kayitlar.Where(k => k.Cikis is null && idler.Contains(k.Personel.Id)).Select(k => k.Personel.Id).Distinct().Count(),
                Izinli = izinler.Where(i => i.Durum == OnayDurumu.Onaylandi && i.Baslangic <= bugun && i.Bitis >= bugun
                    && idler.Contains(i.Personel.Id)).Select(i => i.Personel.Id).Distinct().Count(),
                BekleyenIzin = izinler.Count(i => i.Durum == OnayDurumu.Bekliyor && idler.Contains(i.Personel.Id)),
                AylikMesaiSaati = Math.Round(mesailer.Where(m => idler.Contains(m.Personel.Id)).Sum(m => m.Dakika) / 60m, 1),
                AcikZimmet = zimmetler.Count(z => idler.Contains(z.Personel.Id))
            };
        })];
    }
}
