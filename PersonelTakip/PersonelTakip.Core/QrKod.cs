using System.Security.Cryptography;
using System.Text;

namespace PersonelTakip.Core;

public enum QrTuru { Sube, Kisisel, Kart }

/// <summary>
/// İmzalı QR metinleri. Şube ve kişisel kodlar 30 saniyede bir değişir; fotoğrafı çekilse de kısa sürede geçersiz olur.
/// Kart kodu sabittir, bu yüzden daha zayıftır; anahtar yenilenince geçersiz olur.
/// </summary>
public record QrKod(QrTuru Tur, int Id, long Sayac, string Imza)
{
    public const int YenilemeSaniye = 30;

    public static string Uret(QrTuru tur, int id, byte[] anahtar, DateTimeOffset zaman)
    {
        var sayac = tur == QrTuru.Kart ? 0 : SayacHesapla(zaman);
        return $"PTK.{(int)tur}.{id}.{sayac}.{Imzala(tur, id, sayac, anahtar)}";
    }

    public static QrKod Coz(string metin)
    {
        var p = metin.Split('.');
        if (p.Length == 5 && p[0] == "PTK" && int.TryParse(p[1], out var tur) && Enum.IsDefined((QrTuru)tur)
            && int.TryParse(p[2], out var id) && long.TryParse(p[3], out var sayac))
            return new QrKod((QrTuru)tur, id, sayac, p[4]);
        throw new IsKuraliException("Bu QR kod uygulamaya ait değil.");
    }

    public void Dogrula(byte[] anahtar, DateTimeOffset zaman)
    {
        var beklenen = Encoding.ASCII.GetBytes(Imzala(Tur, Id, Sayac, anahtar));
        if (!CryptographicOperations.FixedTimeEquals(beklenen, Encoding.ASCII.GetBytes(Imza)))
            throw new IsKuraliException("QR kod geçersiz.");
        // Okutma sırasında kod değişebilir; bir önceki kod da kabul edilir.
        if (Tur != QrTuru.Kart && SayacHesapla(zaman) - Sayac is < 0 or > 1)
            throw new IsKuraliException("QR kodun süresi dolmuş. Güncel kodu okutun.");
    }

    private static long SayacHesapla(DateTimeOffset zaman) => zaman.ToUnixTimeSeconds() / YenilemeSaniye;

    private static string Imzala(QrTuru tur, int id, long sayac, byte[] anahtar) =>
        Convert.ToHexString(HMACSHA256.HashData(anahtar, Encoding.ASCII.GetBytes($"{(int)tur}.{id}.{sayac}")), 0, 12);
}
