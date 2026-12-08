using DevExpress.Utils.Menu;
using DevExpress.XtraEditors;

namespace PersonelTakip.UI.Tasarim;

/// <summary>Düğmenin anlamı. Ana: ekranın asıl işi (dolu vişne), Tehlike: silme ve reddetme (çerçeveli, kırmızı yazı).</summary>
public enum DugmeTuru { Normal, Ana, Tehlike }

/// <summary>Düz düğme: üzerine gelince rengi yumuşakça koyulaşır. Basınca küçülme yok.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class Dugme : SimpleButton
{
    private const int Yaricap = 4;
    private static readonly Font YaziFontu = Tema.Font(9.75F, FontStyle.Bold);

    private readonly Canlandirma _ustunde;
    private readonly string _simge;
    private DugmeTuru _tur;

    /// <summary>Visual Studio tasarımcısı parametresiz kurucuya ihtiyaç duyar.</summary>
    public Dugme() : this("") { }

    public Dugme(string metin, DugmeTuru tur = DugmeTuru.Normal, string simge = "")
    {
        _tur = tur;
        _simge = simge;
        _ustunde = new Canlandirma(_ => Invalidate());
        Text = Name = metin;
        Size = new Size(Math.Max(84, TextRenderer.MeasureText(metin, YaziFontu).Width + (simge == "" ? 32 : 56)), 36);
        MinimumSize = new Size(0, 36);
        Margin = new Padding(4);
        Cursor = Cursors.Hand;
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public DugmeTuru Tur
    {
        get => _tur;
        set { _tur = value; Invalidate(); }
    }

    /// <summary>Tıklanınca altında menü açan düğme.</summary>
    public static Dugme Menulu(string metin, DugmeTuru tur, DXPopupMenu menu)
    {
        var dugme = new Dugme(metin, tur, Simgeler.Asagi);
        dugme.Click += (_, _) => menu.ShowPopup(dugme, new Point(0, dugme.Height + 2));
        return dugme;
    }

    /// <summary>Düğmenin vurgu rengi: Ana'da zemin, Tehlike'de yazı.</summary>
    public static Color Renk(DugmeTuru tur) => tur switch
    {
        DugmeTuru.Ana => Tema.AnaRenk,
        DugmeTuru.Tehlike => Tema.Tehlike,
        _ => Tema.Yazi
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Cizim.ArkaRenk(this));
        var r = new RectangleF(0.5F, 0.5F, Width - 2, Height - 2);
        var u = _ustunde.Deger;
        var dolu = _tur == DugmeTuru.Ana;
        var (zemin, kenar, yazi) = dolu
            ? (Cizim.Karistir(Tema.AnaRenk, Tema.AnaRenkKoyu, u), (Color?)null, Color.White)
            : (Cizim.Karistir(Tema.Kart, _tur == DugmeTuru.Tehlike ? Tema.TehlikeZemin : Tema.Zemin, u),
                (Color?)Cizim.Karistir(Tema.Kenar, _tur == DugmeTuru.Tehlike ? Tema.Tehlike : Tema.SolukYazi, 0.4 * u), Renk(_tur));
        if (!Enabled) (zemin, kenar, yazi) = (Tema.Zemin, Tema.Cizgi, Tema.SolukYazi);

        Cizim.Doldur(g, r, Yaricap, zemin, kenar);
        if (Focused && ShowFocusCues)
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var yol = Cizim.Yuvarlak(RectangleF.Inflate(r, -2.5F, -2.5F), Yaricap - 1);
            using var kalem = new Pen(dolu ? Color.White : Tema.AnaRenk, 1.5F);
            g.DrawPath(kalem, yol);
        }
        var alan = Rectangle.Round(r);
        if (_simge != "")
        {
            Cizim.Simge(g, _simge, 9F, new Rectangle(alan.Right - 30, alan.Y, 22, alan.Height), yazi);
            alan.Width -= 22;
        }
        Cizim.Yazi(g, Text, YaziFontu, alan, yazi);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _ustunde.Git(1);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _ustunde.Git(0);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _ustunde.Dispose();
        base.Dispose(disposing);
    }
}
