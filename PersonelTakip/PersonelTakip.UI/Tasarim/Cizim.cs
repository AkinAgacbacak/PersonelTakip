using System.Drawing.Drawing2D;

namespace PersonelTakip.UI.Tasarim;

/// <summary>Bütün özel çizimlerin paylaştığı parçalar.</summary>
static class Cizim
{
    public const TextFormatFlags Sol = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
        | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
    public const TextFormatFlags Orta = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
        | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

    private static readonly string SimgeYazisi =
        FontFamily.Families.Any(f => f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
    private static readonly Dictionary<float, Font> SimgeFontlari = [];
    private static readonly Font RozetFontu = Tema.Font(8.5F, FontStyle.Bold);

    public static GraphicsPath Yuvarlak(RectangleF r, float yaricap)
    {
        var cap = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));
        var yol = new GraphicsPath();
        yol.AddArc(r.X, r.Y, cap, cap, 180, 90);
        yol.AddArc(r.Right - cap, r.Y, cap, cap, 270, 90);
        yol.AddArc(r.Right - cap, r.Bottom - cap, cap, cap, 0, 90);
        yol.AddArc(r.X, r.Bottom - cap, cap, cap, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    public static void Doldur(Graphics g, RectangleF r, float yaricap, Color renk, Color? cerceve = null)
    {
        if (r.Width <= 1 || r.Height <= 1) return;
        var eski = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var yol = Yuvarlak(r, yaricap);
        using (var firca = new SolidBrush(renk)) g.FillPath(firca, yol);
        if (cerceve is { } c)
        {
            using var kalem = new Pen(c);
            g.DrawPath(kalem, yol);
        }
        g.SmoothingMode = eski;
    }

    public static void Daire(Graphics g, RectangleF r, Color renk) => Doldur(g, r, r.Width / 2, renk);

    /// <summary>Üst üste binen saydam katmanlarla yumuşak gölge.</summary>
    public static void Golge(Graphics g, RectangleF r, float yaricap, int yayilma, int asagi, int koyuluk)
    {
        for (var i = yayilma; i > 0; i--)
        {
            var katman = RectangleF.Inflate(r, i, i);
            katman.Offset(0, asagi);
            Doldur(g, katman, yaricap + i, Color.FromArgb(koyuluk, Tema.Yazi));
        }
    }

    /// <summary>İki rengin karışımı. Oran 1 ise yalnızca ikinci renk.</summary>
    public static Color Karistir(Color a, Color b, double oran) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * oran), (int)(a.G + (b.G - a.G) * oran), (int)(a.B + (b.B - a.B) * oran));

    public static Color Pastel(Color renk) => Tema.ZeminRengi(renk);

    public static void Yazi(Graphics g, string metin, Font font, Rectangle r, Color renk, TextFormatFlags yer = Orta) =>
        TextRenderer.DrawText(g, metin, font, r, renk, yer);

    public static void Simge(Graphics g, string simge, float boyut, Rectangle r, Color renk)
    {
        if (!SimgeFontlari.TryGetValue(boyut, out var font)) SimgeFontlari[boyut] = font = new Font(SimgeYazisi, boyut);
        TextRenderer.DrawText(g, simge, font, r, renk, Orta & ~TextFormatFlags.EndEllipsis);
    }

    /// <summary>Saydam resme simge çizer; TextRenderer saydam zeminde çalışmaz.</summary>
    public static void SaydamSimge(Graphics g, string simge, float boyut, RectangleF r, Color renk)
    {
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var font = new Font(SimgeYazisi, boyut);
        using var firca = new SolidBrush(renk);
        using var bicim = new StringFormat(StringFormat.GenericTypographic) { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(simge, font, firca, r, bicim);
    }

    /// <summary>Fotoğraf olmadığı için adın baş harfleri, vişne zemin üstünde.</summary>
    public static void Avatar(Graphics g, string ad, Rectangle r)
    {
        var renk = Tema.AnaRenk;
        Daire(g, r, Tema.AnaRenkZemin);
        var parcalar = ad.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var harfler = parcalar.Length == 0 ? "?" : $"{parcalar[0][0]}{(parcalar.Length > 1 ? parcalar[^1][0] : "")}";
        Yazi(g, harfler.ToUpper(), RozetFontu, r, renk);
    }

    public static void Rozet(Graphics g, string metin, Color renk, Rectangle hucre)
    {
        var en = Math.Min(hucre.Width - 8, TextRenderer.MeasureText(metin, RozetFontu).Width + 14);
        var r = new Rectangle(hucre.X + 4, hucre.Y + (hucre.Height - 24) / 2, en, 24);
        Doldur(g, r, 12, Pastel(renk));
        Yazi(g, metin, RozetFontu, r, Tema.RozetYazisi(renk));
    }

    /// <summary>Kontrolün arkasında görünen renk: kartın içindeyse beyaz, değilse zemin.</summary>
    public static Color ArkaRenk(Control kontrol)
    {
        for (var k = kontrol.Parent; k is not null; k = k.Parent)
            if (k is Kart or Form or DevExpress.XtraEditors.PanelControl) return k.BackColor.A == 255 ? k.BackColor : Tema.Kart;
        return Tema.Zemin;
    }
}

/// <summary>Menü ve düğme simgeleri (Windows'un simge yazı tipindeki kodlar).</summary>
static class Simgeler
{
    public const string Menu = "", Ev = "", Zil = "", Kisiler = "", Saat = "", Takvim = "",
        Hafta = "", Para = "", Konum = "", Qr = "", Ayar = "", Kalkan = "", Cihaz = "",
        Grafik = "", Rapor = "", Liste = "", Kronometre = "", Ucak = "", Bina = "",
        Kilit = "", Baglanti = "", Uyari = "", Duyuru = "", Asagi = "", Daha = "",
        Giris = "", Vardiya = "",
        Bilgi = "", Tamam = "", Hata = "", Sil = "", Soru = "", Bayrak = "\uE7C1", Ara = "\uE721",
        Asistan = "\uE99A", Sohbet = "\uE8BD", Gecmis = "\uE81C", Geri = "\uE72B", Arti = "\uE710", Kapat = "\uE711", Gonder = "\uE724", Durdur = "\uE71A";
}
