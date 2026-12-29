using System.IO;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using PersonelTakip.Core;

namespace PersonelTakip.UI;

/// <summary>Renk, yazı ve süre değerlerinin tek yeri. Tasarım değişince yalnızca burası değişir. Ayrıntı: docs/tasarim.md.</summary>
static class Tema
{
    // Nötrler: sıcak kâğıt tonları.
    public static readonly Color Zemin = Color.FromArgb(0xF8, 0xF6, 0xF4);
    public static readonly Color Kart = Color.White;
    public static readonly Color Yazi = Color.FromArgb(0x1E, 0x1A, 0x1A);
    public static readonly Color SolukYazi = Color.FromArgb(0x6E, 0x65, 0x62);
    public static readonly Color Cizgi = Color.FromArgb(0xE6, 0xE0, 0xDC);
    public static readonly Color CizgiAcik = Color.FromArgb(0xEE, 0xE9, 0xE5);
    /// <summary>İkincil düğme kenarı.</summary>
    public static readonly Color Kenar = Color.FromArgb(0xC9, 0xC1, 0xBC);

    // Ana renk: Elazığ vişnesi. Ekran başına tek dolu düğme, seçili menü, bağlantı, odak.
    public static readonly Color AnaRenk = Color.FromArgb(0x7D, 0x1F, 0x2E);
    public static readonly Color AnaRenkKoyu = Color.FromArgb(0x65, 0x18, 0x26);
    public static readonly Color AnaRenkZemin = Color.FromArgb(0xF2, 0xE9, 0xEA);

    // Durum renkleri: yalnızca rozet, sayı ve satır işaretinde; düğmede değil.
    public static readonly Color Basari = Color.FromArgb(0x2D, 0x5E, 0x45);
    public static readonly Color BasariZemin = Color.FromArgb(0xE6, 0xEF, 0xE9);
    public static readonly Color Uyari = Color.FromArgb(0x9A, 0x6A, 0x0B);
    public static readonly Color UyariZemin = Color.FromArgb(0xF7, 0xEE, 0xD9);
    public static readonly Color UyariYazi = Color.FromArgb(0x7A, 0x52, 0x0A);
    public static readonly Color Tehlike = Color.FromArgb(0xB4, 0x23, 0x18);
    public static readonly Color TehlikeZemin = Color.FromArgb(0xFB, 0xEA, 0xE8);
    public static readonly Color Notr = Color.FromArgb(0x57, 0x50, 0x4C);
    public static readonly Color NotrZemin = Color.FromArgb(0xEC, 0xE8, 0xE5);

    /// <summary>Grafik serileri ve vardiya blokları. Sıra: vişne, petrol, hardal, mürekkep, yeşil, gri.</summary>
    public static readonly Color[] Dizi =
    [
        AnaRenk, Color.FromArgb(0x1E, 0x5A, 0x66), Uyari, Color.FromArgb(0x28, 0x4B, 0x7A), Basari, Color.FromArgb(0x8A, 0x81, 0x7C)
    ];

    /// <summary>Durum renginin rozet zemini. Tanımsız renkte açık karışım.</summary>
    public static Color ZeminRengi(Color renk) =>
        renk == AnaRenk ? AnaRenkZemin
        : renk == Basari ? BasariZemin
        : renk == Uyari ? UyariZemin
        : renk == Tehlike ? TehlikeZemin
        : renk == Notr ? NotrZemin
        : Tasarim.Cizim.Karistir(renk, Color.White, 0.88);

    /// <summary>Açık zemin üstünde okunacak yazı rengi. Hardal açık zeminde AA geçmediği için koyusu kullanılır.</summary>
    public static Color RozetYazisi(Color renk) => renk == Uyari ? UyariYazi : renk;

    public const int MenuSuresi = 200;
    public const int GecisSuresi = 150;

    /// <summary>Windows'ta görsel efektler kapalıysa geçişler anında biter.</summary>
    public static bool Hareketli { get; set; } = SystemInformation.UIEffectsEnabled;

    private static readonly HashSet<string> Aileler = FontFamily.Families.Select(f => f.Name).ToHashSet();
    private static string Aile(string istenen, string yedek) => Aileler.Contains(istenen) ? istenen : yedek;

    private static readonly string GovdeAilesi = Aile("Segoe UI Variable Text", "Segoe UI");
    private static readonly string GovdeKalin = Aile("Segoe UI Variable Text Semibold", "Segoe UI Semibold");
    private static readonly string BaslikAilesi = Aile("Segoe UI Variable Display Semib", "Segoe UI Semibold");
    private static readonly string SayiAilesi = Aile("Bahnschrift", "Segoe UI");

    /// <summary>Gövde yazısı. Kalın istenirse yarı kalın aile kullanılır.</summary>
    public static Font Font(float boyut, FontStyle stil = FontStyle.Regular) => stil.HasFlag(FontStyle.Bold)
        ? new(GovdeKalin, boyut, stil & ~FontStyle.Bold)
        : new(GovdeAilesi, boyut, stil);

    /// <summary>Ekran, bölüm ve diyalog başlıkları.</summary>
    public static Font BaslikFont(float boyut) => new(BaslikAilesi, boyut);

    /// <summary>Özet sayıları, saat ve tutarlar: rakamları alt alta hizalı aile.</summary>
    public static Font SayiFont(float boyut) => new(SayiAilesi, boyut);

    public static readonly Font KucukYazi = Font(8.5F);
    public static readonly Font Govde = Font(10F);
    public static readonly Font AltBaslik = BaslikFont(12F);
    public static readonly Font Baslik = BaslikFont(14.5F);
    public static readonly Font Sayi = SayiFont(17F);
    public static readonly Font BuyukYazi = Font(11F);

    private static readonly string YogunlukDosyasi =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PersonelTakip", "siki-tablo");

    /// <summary>Tablo satırı sıkı (32) mı rahat (40) mı. Bu bilgisayardaki kullanıcıya özeldir.</summary>
    public static bool SikiTablo { get; private set; } = File.Exists(YogunlukDosyasi);

    public static int SatirYuksekligi => SikiTablo ? 32 : 40;

    public static event Action? TabloYogunluguDegisti;

    public static void SikiTabloYap(bool siki)
    {
        if (siki == SikiTablo) return;
        SikiTablo = siki;
        try
        {
            if (siki)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(YogunlukDosyasi)!);
                File.WriteAllText(YogunlukDosyasi, "");
            }
            else File.Delete(YogunlukDosyasi);
        }
        catch (IOException) { } // Kaydedilemezse yalnızca bu oturumda geçerli olur.
        catch (UnauthorizedAccessException) { }
        TabloYogunluguDegisti?.Invoke();
    }

    public static void Uygula()
    {
        WindowsFormsSettings.DefaultFont = Govde;
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);
        WindowsFormsSettings.SetAccentColor(AnaRenk);
    }

    /// <summary>Rozet olarak çizilecek durumların rengi. Rozet gerektirmeyen değerlerde null.</summary>
    public static Color? DurumRengi(object? deger) => deger switch
    {
        OnayDurumu.Onaylandi or GunDurumu.Calisti or GunDurumu.Iceride or DemirbasDurumu.Depoda => Basari,
        OnayDurumu.Bekliyor or GunDurumu.Bekleniyor or DemirbasDurumu.Arizali => Uyari,
        OnayDurumu.Reddedildi or GunDurumu.Devamsiz or Core.YapayZeka.AnomaliOnemi.Kritik => Tehlike,
        Core.YapayZeka.AnomaliOnemi.Dikkat => Uyari,
        Core.YapayZeka.AnomaliOnemi.Bilgi => Notr,
        GunDurumu.Izinli or GunDurumu.Tatil or GunDurumu.PlanYok or DemirbasDurumu.Zimmetli or DemirbasDurumu.Hurda
            or PersonelTuru or Rol => Notr,
        _ => null
    };
}
