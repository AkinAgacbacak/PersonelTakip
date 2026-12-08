using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using PersonelTakip.Core;

namespace PersonelTakip.UI;

/// <summary>Renk, yazı ve süre değerlerinin tek yeri. Tasarım değişince yalnızca burası değişir.</summary>
static class Tema
{
    public static readonly Color Lacivert = Color.FromArgb(27, 42, 65);
    public static readonly Color LacivertAcik = Color.FromArgb(52, 71, 100);
    public static readonly Color MenuYazi = Color.FromArgb(178, 190, 208);
    public static readonly Color Zemin = Color.FromArgb(243, 245, 249);
    public static readonly Color Kart = Color.White;
    public static readonly Color Cizgi = Color.FromArgb(228, 232, 239);
    public static readonly Color Yazi = Color.FromArgb(31, 41, 55);
    public static readonly Color SolukYazi = Color.FromArgb(96, 107, 125);

    public static readonly Color Yesil = Color.FromArgb(36, 126, 94);
    public static readonly Color Mavi = Color.FromArgb(37, 110, 190);
    public static readonly Color Kirmizi = Color.FromArgb(200, 48, 66);
    public static readonly Color Turuncu = Color.FromArgb(186, 92, 32);
    public static readonly Color Mor = Color.FromArgb(88, 76, 190);
    public static readonly Color Gri = Color.FromArgb(94, 106, 124);

    /// <summary>Grafik, vardiya ve avatar renkleri.</summary>
    public static readonly Color[] Dizi = [Yesil, Mor, Turuncu, Mavi, Kirmizi, Gri];

    public const int MenuSuresi = 300;
    public const int GecisSuresi = 180;
    public const int EkranSuresi = 200;

    /// <summary>Windows'ta görsel efektler kapalıysa geçişler anında biter.</summary>
    public static bool Hareketli { get; set; } = SystemInformation.UIEffectsEnabled;

    public static readonly Font BuyukYazi = Font(11F);

    public static Font Font(float boyut, FontStyle stil = FontStyle.Regular) => new("Segoe UI", boyut, stil);

    public static void Uygula()
    {
        WindowsFormsSettings.DefaultFont = Font(9.75F);
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);
        WindowsFormsSettings.SetAccentColor(Yesil);
    }

    /// <summary>Rozet olarak çizilecek durumların rengi. Rozet gerektirmeyen değerlerde null.</summary>
    public static Color? DurumRengi(object? deger) => deger switch
    {
        OnayDurumu.Onaylandi or GunDurumu.Calisti => Yesil,
        OnayDurumu.Bekliyor or GunDurumu.Bekleniyor => Turuncu,
        OnayDurumu.Reddedildi or GunDurumu.Devamsiz => Kirmizi,
        GunDurumu.Iceride or GunDurumu.Tatil or PersonelTuru.TamZamanli => Mavi,
        GunDurumu.Izinli or PersonelTuru.Stajyer or Rol.Yonetici => Mor,
        GunDurumu.PlanYok or Rol.Personel => Gri,
        PersonelTuru.Saatlik or Rol.SubeYetkilisi or Rol.VardiyaAmiri => Turuncu,
        Rol.InsanKaynaklari or Rol.DepartmanYoneticisi => Mavi,
        Rol.Muhasebe => Yesil,
        DemirbasDurumu.Depoda => Yesil,
        DemirbasDurumu.Zimmetli => Mavi,
        DemirbasDurumu.Arizali => Turuncu,
        DemirbasDurumu.Hurda => Gri,
        _ => null
    };
}
