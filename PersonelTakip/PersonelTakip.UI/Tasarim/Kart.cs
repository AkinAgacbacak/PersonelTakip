using DevExpress.XtraEditors;

namespace PersonelTakip.UI.Tasarim;

/// <summary>Ayrık nesne kutusu: beyaz, 1px kenarlı, 8px köşe. Gölge ve yükselme yok.</summary>
[System.ComponentModel.DesignerCategory("Code")]
class Kart : XtraUserControl
{
    private const int Bosluk = 8;
    private const int Yaricap = 8;

    private static readonly Font BaslikFontu = Tema.BaslikFont(11F);

    /// <summary>canli parametresi eski çağrılar için duruyor; kart artık fareyle değişmez.</summary>
    public Kart(string baslik = "", bool canli = false)
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
            | ControlStyles.UserPaint, true);
        BackColor = Tema.Kart;
        Baslik = baslik;
        Padding = new Padding(Bosluk + 16, Bosluk + (baslik == "" ? 12 : 44), Bosluk + 16, Bosluk + 16);
    }

    protected string Baslik { get; }

    /// <summary>Alt sınıf kendi içeriğini çizer.</summary>
    protected virtual void Icerik(Graphics g) { }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var govde = new RectangleF(Bosluk, Bosluk, Width - 2 * Bosluk - 1, Height - 2 * Bosluk - 1);
        e.Graphics.Clear(Tema.Zemin);
        Cizim.Doldur(e.Graphics, govde, Yaricap, Tema.Kart, Tema.Cizgi);
        if (Baslik != "")
            Cizim.Yazi(e.Graphics, Baslik, BaslikFontu, new Rectangle(Bosluk + 16, Bosluk + 8, Width - 2 * Bosluk - 32, 32),
                Tema.Yazi, Cizim.Sol);
        Icerik(e.Graphics);
    }
}

/// <summary>
/// Özet ekranının üstündeki sayı şeridi: kart yok, üstte ve altta 1px çizgi, hücreler arasında dikey ayraç.
/// Etiket üstte soluk, sayı altta Bahnschrift. Renk yalnızca durum anlamı taşıyan sayıda.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
class OzetSeridi : Control
{
    private static readonly Font EtiketFontu = Tema.Font(9F);
    private static readonly Font AltFont = Tema.KucukYazi;

    private readonly (string Ad, Color? Renk)[] _hucreler;
    private readonly (int Sayi, string Aciklama)[] _degerler;

    public OzetSeridi(params (string Ad, Color? Renk)[] hucreler)
    {
        _hucreler = hucreler;
        _degerler = new (int, string)[hucreler.Length];
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
            | ControlStyles.UserPaint, true);
        BackColor = Tema.Zemin;
        Height = 96;
        Padding = new Padding(8, 8, 8, 16);
    }

    public void Goster(int sira, int sayi, string aciklama)
    {
        _degerler[sira] = (sayi, aciklama);
        AccessibleName = string.Join(". ", _hucreler.Select((h, i) => $"{h.Ad}: {_degerler[i].Sayi}, {_degerler[i].Aciklama}"));
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Tema.Zemin);
        var alan = new Rectangle(Padding.Left, Padding.Top, Width - Padding.Horizontal, Height - Padding.Vertical);
        using var kalem = new Pen(Tema.Cizgi);
        g.DrawLine(kalem, alan.Left, alan.Top, alan.Right, alan.Top);
        g.DrawLine(kalem, alan.Left, alan.Bottom, alan.Right, alan.Bottom);
        var en = alan.Width / (float)_hucreler.Length;
        for (var i = 0; i < _hucreler.Length; i++)
        {
            var x = alan.Left + (int)(i * en);
            if (i > 0) g.DrawLine(kalem, x, alan.Top + 12, x, alan.Bottom - 12);
            var ic = x + (i == 0 ? 0 : 16);
            var genislik = (int)en - 24;
            var (ad, renk) = _hucreler[i];
            var (sayi, aciklama) = _degerler[i];
            Cizim.Yazi(g, ad, EtiketFontu, new Rectangle(ic, alan.Top + 8, genislik, 18), Tema.SolukYazi, Cizim.Sol);
            Cizim.Yazi(g, sayi.ToString(), Tema.Sayi, new Rectangle(ic, alan.Top + 26, genislik, 30), renk ?? Tema.Yazi, Cizim.Sol);
            Cizim.Yazi(g, aciklama, AltFont, new Rectangle(ic, alan.Top + 54, genislik, 16), Tema.SolukYazi, Cizim.Sol);
        }
    }
}
