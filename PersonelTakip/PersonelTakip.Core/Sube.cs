using System.Security.Cryptography;

namespace PersonelTakip.Core;

/// <summary>Enlem ve boylam, derece cinsinden.</summary>
public record Konum(double Enlem, double Boylam)
{
    /// <summary>İki nokta arası kuş uçuşu uzaklık (haversine).</summary>
    public double MetreUzaklik(Konum diger)
    {
        const double dunyaYaricapi = 6_371_000;
        static double Radyan(double derece) => derece * Math.PI / 180;
        var dEnlem = Radyan(diger.Enlem - Enlem);
        var dBoylam = Radyan(diger.Boylam - Boylam);
        var a = Math.Pow(Math.Sin(dEnlem / 2), 2)
            + Math.Cos(Radyan(Enlem)) * Math.Cos(Radyan(diger.Enlem)) * Math.Pow(Math.Sin(dBoylam / 2), 2);
        return 2 * dunyaYaricapi * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }
}

/// <summary>Giriş-çıkış yapılan yer. Konumu boşsa konum doğrulaması yapılmaz.</summary>
public class Sube : Varlik
{
    private string _ad = "";
    private int _yaricap = 200;

    public string Ad
    {
        get => _ad;
        set => _ad = string.IsNullOrWhiteSpace(value) ? throw new ArgumentException("Şube adı boş olamaz.") : value.Trim();
    }

    public Konum? Konum { get; set; }

    public int YaricapMetre
    {
        get => _yaricap;
        set => _yaricap = value > 0 ? value : throw new ArgumentException("Yarıçap sıfırdan büyük olmalı.");
    }

    /// <summary>Şube QR kodlarını imzalayan gizli anahtar.</summary>
    public byte[] QrAnahtar { get; set; } = RandomNumberGenerator.GetBytes(20);

    public override string ToString() => Ad;
}
