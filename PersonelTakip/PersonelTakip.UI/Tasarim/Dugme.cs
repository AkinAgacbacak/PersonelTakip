using DevExpress.Utils.Menu;
using DevExpress.XtraEditors;

namespace PersonelTakip.UI.Tasarim;

/// <summary>Düğmenin anlamı. Ana: ekranın asıl işi, Mavi: giriş, Tehlike: çıkış ve reddetme.</summary>
public enum DugmeTuru { Normal, Ana, Mavi, Tehlike }

/// <summary>Basılınca küçülen, bırakılınca yumuşakça eski boyuna dönen düğme.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class Dugme : SimpleButton
{
    private static readonly Font YaziFontu = Tema.Font(9.75F, FontStyle.Bold);

    private readonly Canlandirma _ustunde;
    private readonly Canlandirma _basili;
    private readonly string _simge;
    private DugmeTuru _tur;

    /// <summary>Visual Studio tasarımcısı parametresiz kurucuya ihtiyaç duyar.</summary>
    public Dugme() : this("") { }

    public Dugme(string metin, DugmeTuru tur = DugmeTuru.Normal, string simge = "")
    {
        _tur = tur;
        _simge = simge;
        _ustunde = new Canlandirma(_ => Invalidate());
        _basili = new Canlandirma(_ => Invalidate(), 220);
        Text = Name = metin;
        Size = new Size(Math.Max(84, TextRenderer.MeasureText(metin, YaziFontu).Width + (simge == "" ? 28 : 52)), 36);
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

    public static Color Renk(DugmeTuru tur) => tur switch
    {
        DugmeTuru.Ana => Tema.Yesil,
        DugmeTuru.Mavi => Tema.Mavi,
        DugmeTuru.Tehlike => Tema.Kirmizi,
        _ => Tema.Kart
    };

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Cizim.ArkaRenk(this));
        var bas = (float)(2.5 * _basili.Deger);
        var r = new RectangleF(1 + bas, 1 + bas, Width - 3 - 2 * bas, Height - 3 - 2 * bas);
        var dolu = _tur != DugmeTuru.Normal;
        var renk = Cizim.Karistir(Renk(_tur), Tema.Lacivert, (dolu ? 0.18 : 0.05) * _ustunde.Deger + 0.08 * _basili.Deger);
        var yazi = dolu ? Color.White : Tema.Yazi;
        if (!Enabled) (renk, yazi) = (Tema.Cizgi, Tema.SolukYazi);

        Cizim.Doldur(g, r, 7, renk, dolu ? null : Color.FromArgb(205, 212, 222));
        if (Focused && ShowFocusCues)
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var yol = Cizim.Yuvarlak(RectangleF.Inflate(r, -3, -3), 5);
            using var kalem = new Pen(dolu ? Color.White : Tema.Yesil, 1.5F);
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

    protected override void OnMouseDown(MouseEventArgs e)
    {
        _basili.Git(1);
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _basili.Bastan(1, 0); // Çok kısa tıklamada da zıplama görünür.
        base.OnMouseUp(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _ustunde.Dispose();
            _basili.Dispose();
        }
        base.Dispose(disposing);
    }
}
