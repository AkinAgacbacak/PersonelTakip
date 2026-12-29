namespace PersonelTakip.Core.YapayZeka;

/// <summary>
/// API anahtarı kullanıcı klasöründeki düz metin dosyadan okunur (ör. %USERPROFILE%\.personel-takip\claude.txt).
/// Proje klasörünün dışındadır: git'e, derlenen uygulamaya ve veritabanına girmez, ekranda gösterilmez.
/// </summary>
public static class AnahtarDosyasi
{
    public static readonly string VarsayilanKlasor =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".personel-takip");

    public static string Yol(YzSaglayici saglayici, string? klasor = null) =>
        Path.Combine(klasor ?? VarsayilanKlasor, saglayici.ToString().ToLowerInvariant() + ".txt");

    /// <summary>Boş ve # ile başlayan satırları atlar, ilk dolu satırı döndürür. Dosya yoksa ya da okunamıyorsa boş.</summary>
    public static string Oku(YzSaglayici saglayici, string? klasor = null)
    {
        try
        {
            var yol = Yol(saglayici, klasor);
            if (!File.Exists(yol)) return "";
            return File.ReadLines(yol).Select(s => s.Trim().Trim('"')).FirstOrDefault(s => s != "" && !s.StartsWith('#')) ?? "";
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            return "";
        }
    }
}
