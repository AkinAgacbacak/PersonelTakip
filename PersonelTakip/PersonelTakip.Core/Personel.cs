using System.Security.Cryptography;

namespace PersonelTakip.Core;

/// <summary>Bütün personel türlerinin ortak atası. Soyut olduğu için doğrudan nesnesi oluşturulamaz.</summary>
public abstract class Personel : Varlik
{
    private string _ad = "";
    private string _soyad = "";
    private decimal _birimUcret;

    // Kapsülleme: geçersiz değer nesnenin içine hiç giremez.
    public string Ad
    {
        get => _ad;
        set => _ad = ZorunluMetin(value, "Ad");
    }

    public string Soyad
    {
        get => _soyad;
        set => _soyad = ZorunluMetin(value, "Soyad");
    }

    public Departman? Departman { get; set; }

    public Sube? Sube { get; set; }

    /// <summary>Kişisel QR kodları imzalayan gizli anahtar. Yenilenince eski QR kartlar geçersiz olur.</summary>
    public byte[] QrAnahtar { get; set; } = RandomNumberGenerator.GetBytes(20);

    public DateTime IseGirisTarihi { get; set; } = DateTime.Today;

    /// <summary>Ücretin birimi türe göre değişir: aylık, saatlik veya günlük.</summary>
    public decimal BirimUcret
    {
        get => _birimUcret;
        set => _birimUcret = value >= 0
            ? value
            : throw new ArgumentException("Ücret negatif olamaz.");
    }

    public string AdSoyad => $"{Ad} {Soyad}";

    public decimal Maas => MaasHesapla();

    public abstract PersonelTuru Tur { get; }

    /// <summary>Her tür kendi hesabını yazmak zorundadır.</summary>
    public abstract decimal MaasHesapla();

    /// <summary>Verilen ayın brüt kazancı. Puantajlı türler giriş-çıkış kayıtlarını kullanır.</summary>
    public virtual decimal AylikKazanc(IReadOnlyCollection<GirisCikis> aydakiKayitlar) => MaasHesapla();

    /// <summary>Ücretsiz izin kesintisi. Puantajlı türler zaten çalışmadığı gün ücret almaz.</summary>
    public virtual decimal UcretsizIzinKesintisi(int gun) => 0;

    /// <summary>Onaylı fazla mesai ücreti. Puantajlı türlerde mesai zaten kazancın içindedir.</summary>
    public virtual decimal FazlaMesaiUcreti(int dakika) => 0;

    /// <summary>İçinde bulunulan izin yılının başlangıcı, yani son işe giriş yıl dönümü.</summary>
    public DateTime SonYilDonumu(DateTime tarih)
    {
        var yil = Math.Max(0, tarih.Year - IseGirisTarihi.Year);
        if (yil > 0 && IseGirisTarihi.AddYears(yil) > tarih) yil--;
        return IseGirisTarihi.AddYears(yil);
    }

    /// <summary>4857 sayılı kanunun asgari süreleri: 1-5 yıl 14, 5-15 yıl 20, 15 yıl ve üstü 26 gün.</summary>
    public virtual int YillikIzinHakki(DateTime tarih)
    {
        var tamamlananYil = SonYilDonumu(tarih).Year - IseGirisTarihi.Year;
        return tamamlananYil switch
        {
            < 1 => 0,
            <= 5 => 14,
            < 15 => 20,
            _ => 26
        };
    }

    public override string ToString() => AdSoyad;

    private static string ZorunluMetin(string deger, string alan) =>
        string.IsNullOrWhiteSpace(deger)
            ? throw new ArgumentException($"{alan} boş olamaz.")
            : deger.Trim();
}
