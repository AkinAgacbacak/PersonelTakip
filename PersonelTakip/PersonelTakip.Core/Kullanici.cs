using System.Security.Cryptography;

namespace PersonelTakip.Core;

public enum Rol { Yonetici, SubeYetkilisi, Personel }

/// <summary>Uygulamaya giriş yapan kişi. Şifrenin kendisi saklanmaz, yalnızca tuzlanmış hash'i saklanır.</summary>
public class Kullanici : Varlik
{
    public const int EnAzSifreUzunlugu = 8;
    private const int Tekrar = 600_000;

    public Kullanici(string kullaniciAdi, Rol rol, Personel? personel = null, string sifreHash = "")
    {
        if (string.IsNullOrWhiteSpace(kullaniciAdi)) throw new IsKuraliException("Kullanıcı adı boş olamaz.");
        if (rol != Rol.Yonetici && personel is null)
            throw new IsKuraliException("Bu rol için bir personel seçin.");
        KullaniciAdi = kullaniciAdi.Trim();
        Rol = rol;
        Personel = rol == Rol.Yonetici ? null : personel;
        SifreHash = sifreHash;
    }

    public string KullaniciAdi { get; }
    public Rol Rol { get; }
    public Personel? Personel { get; }
    public string SifreHash { get; private set; }

    public void SifreBelirle(string sifre)
    {
        if (sifre.Length < EnAzSifreUzunlugu)
            throw new IsKuraliException($"Şifre en az {EnAzSifreUzunlugu} karakter olmalı.");
        var tuz = RandomNumberGenerator.GetBytes(16);
        SifreHash = $"{Tekrar}.{Convert.ToBase64String(tuz)}.{Convert.ToBase64String(Hash(sifre, tuz, Tekrar))}";
    }

    public bool SifreDogruMu(string sifre)
    {
        var parcalar = SifreHash.Split('.');
        if (parcalar.Length != 3) return false; // Şifresi belirlenmemiş hesapla giriş yapılamaz.
        var hash = Hash(sifre, Convert.FromBase64String(parcalar[1]), int.Parse(parcalar[0]));
        return CryptographicOperations.FixedTimeEquals(hash, Convert.FromBase64String(parcalar[2]));
    }

    private static byte[] Hash(string sifre, byte[] tuz, int tekrar) =>
        Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, tekrar, HashAlgorithmName.SHA256, 32);
}
