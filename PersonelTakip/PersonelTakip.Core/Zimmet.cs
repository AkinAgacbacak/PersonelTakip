namespace PersonelTakip.Core;

public enum DemirbasTuru { Bilgisayar, Telefon, Arac, Kart, Diger }

public enum DemirbasDurumu { Depoda, Zimmetli, Arizali, Hurda }

/// <summary>Şirketin personele teslim edebileceği eşyası.</summary>
public class Demirbas : Varlik
{
    private string _ad = "";
    private decimal _deger;

    public string Ad
    {
        get => _ad;
        set => _ad = string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("Demirbaş adı boş olamaz.") : value.Trim();
    }

    public DemirbasTuru Tur { get; set; }

    public string SeriNo { get; set; } = "";

    public decimal Deger
    {
        get => _deger;
        set => _deger = value >= 0 ? value : throw new ArgumentException("Değer negatif olamaz.");
    }

    /// <summary>Zimmetli durumuna yalnızca <see cref="ZimmetServisi"/> geçirir.</summary>
    public DemirbasDurumu Durum { get; set; } = DemirbasDurumu.Depoda;

    public override string ToString() => SeriNo == "" ? Ad : $"{Ad} ({SeriNo})";
}

/// <summary>Bir demirbaşın bir personelde kaldığı süre. İade tarihi boşsa eşya hâlâ personeldedir.</summary>
public class Zimmet : Varlik
{
    public required Demirbas Demirbas { get; init; }

    public required Personel Personel { get; init; }

    public DateTime VerisTarihi { get; init; }

    public DateTime? IadeTarihi { get; set; }

    public string Aciklama { get; set; } = "";

    public bool Acik => IadeTarihi is null;

    // Grid için düz özellikler.
    public string DemirbasAdi => Demirbas.ToString();
    public string AdSoyad => Personel.AdSoyad;
    public DemirbasTuru Tur => Demirbas.Tur;
}

/// <summary>Zimmet verme, iade alma ve işten ayrılma denetimi.</summary>
public class ZimmetServisi(Depolar depolar)
{
    public Zimmet Ver(Demirbas demirbas, Personel personel, DateTime tarih, string aciklama = "")
    {
        if (demirbas.Durum != DemirbasDurumu.Depoda)
            throw new IsKuraliException($"{demirbas} şu an {Metin(demirbas.Durum)}; yalnızca depodaki demirbaş zimmetlenir.");
        if (depolar.Zimmetler.HepsiniGetir().Any(z => z.Acik && z.Demirbas.Id == demirbas.Id))
            throw new IsKuraliException($"{demirbas} başka bir personelde görünüyor.");
        if (tarih.Date < personel.IseGirisTarihi.Date)
            throw new IsKuraliException("Zimmet tarihi işe giriş tarihinden önce olamaz.");

        var zimmet = new Zimmet { Demirbas = demirbas, Personel = personel, VerisTarihi = tarih.Date, Aciklama = aciklama.Trim() };
        depolar.Zimmetler.Ekle(zimmet);
        demirbas.Durum = DemirbasDurumu.Zimmetli;
        depolar.Demirbaslar.Guncelle(demirbas);
        return zimmet;
    }

    /// <summary>Eşya geri alınır. Arızalı gelirse depoya değil arızalılara gider.</summary>
    public void IadeAl(Zimmet zimmet, DateTime tarih, bool arizali = false)
    {
        if (!zimmet.Acik) throw new IsKuraliException("Bu zimmet zaten iade alınmış.");
        if (tarih.Date < zimmet.VerisTarihi) throw new IsKuraliException("İade tarihi veriş tarihinden önce olamaz.");

        zimmet.IadeTarihi = tarih.Date;
        depolar.Zimmetler.Guncelle(zimmet);
        zimmet.Demirbas.Durum = arizali ? DemirbasDurumu.Arizali : DemirbasDurumu.Depoda;
        depolar.Demirbaslar.Guncelle(zimmet.Demirbas);
    }

    public List<Zimmet> Uzerindekiler(Personel personel) =>
        [.. depolar.Zimmetler.HepsiniGetir().Where(z => z.Acik && z.Personel.Id == personel.Id).OrderBy(z => z.VerisTarihi)];

    /// <summary>İşten ayrılan (silinen) personelin üzerinde eşya kalmamalı.</summary>
    public void AyrilabilirMi(Personel personel)
    {
        var kalan = Uzerindekiler(personel);
        if (kalan.Count > 0)
            throw new IsKuraliException($"{personel.AdSoyad} üzerinde iade edilmemiş zimmet var: "
                + string.Join(", ", kalan.Select(z => z.DemirbasAdi)) + ". Önce iade alın.");
    }

    /// <summary>Zimmetli demirbaş silinemez; geçmişi olan demirbaş silinmez, hurdaya ayrılır.</summary>
    public void SilinebilirMi(Demirbas demirbas)
    {
        if (depolar.Zimmetler.HepsiniGetir().Any(z => z.Demirbas.Id == demirbas.Id))
            throw new IsKuraliException($"{demirbas} zimmet geçmişi olduğu için silinemez. Durumunu Hurda yapın.");
    }

    private static string Metin(DemirbasDurumu d) => d switch
    {
        DemirbasDurumu.Zimmetli => "zimmetli",
        DemirbasDurumu.Arizali => "arızalı",
        DemirbasDurumu.Hurda => "hurda",
        _ => "depoda"
    };
}
