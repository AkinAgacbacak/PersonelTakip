using System.Security.Cryptography;

namespace PersonelTakip.Core;

/// <summary>Görev rolü. Veritabanında adıyla saklanır; yeni roller sona eklenir. Yetkileri <see cref="YetkiProfili"/> belirler.</summary>
public enum Rol { Yonetici, SubeYetkilisi, Personel, InsanKaynaklari, Muhasebe, DepartmanYoneticisi, VardiyaAmiri }

/// <summary>Uygulamaya giriş yapan kişi. Şifrenin kendisi saklanmaz, yalnızca tuzlanmış hash'i saklanır.</summary>
public class Kullanici : Varlik
{
    public const int EnAzSifreUzunlugu = 8;
    private const int Tekrar = 600_000;

    public Kullanici(string kullaniciAdi, Rol rol, Personel? personel = null, string sifreHash = "", bool sifreDegistirmeli = false)
    {
        SifreDegistirmeli = sifreDegistirmeli;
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

    /// <summary>Geçici şifreyle açılan hesap. İlk girişte kullanıcı kendi şifresini belirlemeden ana ekran açılmaz.</summary>
    public bool SifreDegistirmeli { get; set; }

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

/// <summary>Yeni hesap için kullanıcı adı önerisi ve geçici şifre.</summary>
public static class HesapBilgisi
{
    // Karışan karakterler yok: 0/O, 1/l/I.
    private const string Harfler = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Rakamlar = "23456789";

    /// <summary>"Ayşe Örnek" için "ayse.ornek"; aynısı varsa "ayse.ornek2", "ayse.ornek3"...</summary>
    public static string KullaniciAdiOner(string ad, string soyad, IEnumerable<string> mevcutlar)
    {
        static string Sade(string m) => string.Concat(m.Replace('İ', 'i').Replace('I', 'ı').ToLowerInvariant()
            .Select(c => c switch { 'ç' => 'c', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ş' => 's', 'ü' => 'u', _ => c })
            .Where(char.IsAsciiLetterOrDigit));
        var kok = $"{Sade(ad.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "")}.{Sade(soyad)}".Trim('.');
        if (kok == "") kok = "personel";
        var kume = mevcutlar.Select(m => m.ToLowerInvariant()).ToHashSet();
        if (!kume.Contains(kok)) return kok;
        for (var i = 2; ; i++)
            if (!kume.Contains($"{kok}{i}")) return $"{kok}{i}";
    }

    /// <summary>En az iki rakam içeren, okunması kolay geçici şifre.</summary>
    public static string GeciciSifre(int uzunluk = 10)
    {
        var karakterler = new char[uzunluk];
        for (var i = 0; i < uzunluk; i++)
        {
            var kume = i is 3 or 7 ? Rakamlar : Harfler + Rakamlar;
            karakterler[i] = kume[RandomNumberGenerator.GetInt32(kume.Length)];
        }
        return new string(karakterler);
    }
}
