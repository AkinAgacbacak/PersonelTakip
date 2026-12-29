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
/// Tıklanabilir hücrede el imleci, üzerine gelince açık zemin ve sağ altta "Aç ›"; Tab ile odaklanıp ←/→ ve Enter ile de açılır.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
class OzetSeridi : Control
{
    private static readonly Font EtiketFontu = Tema.Font(9F);
    private static readonly Font AltFont = Tema.KucukYazi;

    private readonly (string Ad, Color? Renk)[] _hucreler;
    private readonly (int Sayi, string Aciklama)[] _degerler;
    private readonly (string Ipucu, Action Islem)?[] _islemler;
    private int _ustunde = -1;
    private int _odak;

    public OzetSeridi(params (string Ad, Color? Renk)[] hucreler)
    {
        _hucreler = hucreler;
        _degerler = new (int, string)[hucreler.Length];
        _islemler = new (string, Action)?[hucreler.Length];
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
            | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        BackColor = Tema.Zemin;
        Height = 96;
        Padding = new Padding(8, 8, 8, 16);
        TabStop = false;
    }

    public void Goster(int sira, int sayi, string aciklama)
    {
        _degerler[sira] = (sayi, aciklama);
        AccessibleName = string.Join(". ", _hucreler.Select((h, i) => $"{h.Ad}: {_degerler[i].Sayi}, {_degerler[i].Aciklama}"));
        Invalidate();
    }

    /// <summary>Hücreyi ayrıntıya götüren düğmeye çevirir.</summary>
    public void Tiklaninca(int sira, string ipucu, Action islem)
    {
        _islemler[sira] = (ipucu, islem);
        TabStop = true;
        AccessibleRole = AccessibleRole.PushButton;
        Invalidate();
    }

    private Rectangle Alan => new(Padding.Left, Padding.Top, Width - Padding.Horizontal, Height - Padding.Vertical);

    private float HucreEni => Alan.Width / (float)_hucreler.Length;

    private int Hucre(Point p) => Alan.Contains(p) ? Math.Min(_hucreler.Length - 1, (int)((p.X - Alan.Left) / HucreEni)) : -1;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var h = Hucre(e.Location);
        if (h >= 0 && _islemler[h] is null) h = -1;
        if (h == _ustunde) return;
        _ustunde = h;
        Cursor = h >= 0 ? Cursors.Hand : Cursors.Default;
        Ipucu.Ver(this, h >= 0 ? _islemler[h]!.Value.Ipucu : "");
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _ustunde = -1;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Left && Hucre(e.Location) is var h and >= 0) _islemler[h]?.Islem();
    }

    protected override bool IsInputKey(Keys tus) => tus is Keys.Left or Keys.Right || base.IsInputKey(tus);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var tiklanir = Enumerable.Range(0, _hucreler.Length).Where(i => _islemler[i] is not null).ToList();
        if (tiklanir.Count == 0) return;
        if (!tiklanir.Contains(_odak)) _odak = tiklanir[0];
        var yer = tiklanir.IndexOf(_odak);
        switch (e.KeyCode)
        {
            case Keys.Left: _odak = tiklanir[Math.Max(0, yer - 1)]; break;
            case Keys.Right: _odak = tiklanir[Math.Min(tiklanir.Count - 1, yer + 1)]; break;
            case Keys.Enter or Keys.Space: _islemler[_odak]?.Islem(); return;
            default: return;
        }
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }

    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Tema.Zemin);
        var alan = Alan;
        var en = HucreEni;
        for (var i = 0; i < _hucreler.Length; i++)
        {
            var x = alan.Left + (int)(i * en);
            var hucre = new Rectangle(x, alan.Top + 1, (int)en, alan.Height - 1);
            var odakli = Focused && ShowFocusCues && i == _odak && _islemler[i] is not null;
            if (i == _ustunde || odakli) Cizim.Doldur(g, Rectangle.Inflate(hucre, -4, -4), 4, Tema.NotrZemin);
            if (odakli)
            {
                using var odak = new Pen(Tema.AnaRenk, 2);
                g.DrawRectangle(odak, Rectangle.Inflate(hucre, -4, -4));
            }

            var ic = x + (i == 0 ? 0 : 16);
            var genislik = (int)en - 24;
            var (ad, renk) = _hucreler[i];
            var (sayi, aciklama) = _degerler[i];
            Cizim.Yazi(g, ad, EtiketFontu, new Rectangle(ic, alan.Top + 8, genislik, 18), Tema.SolukYazi, Cizim.Sol);
            Cizim.Yazi(g, sayi.ToString(), Tema.Sayi, new Rectangle(ic, alan.Top + 26, genislik, 30), renk ?? Tema.Yazi, Cizim.Sol);
            var acilir = _islemler[i] is not null;
            Cizim.Yazi(g, aciklama, AltFont, new Rectangle(ic, alan.Top + 54, genislik - (acilir ? 40 : 0), 16), Tema.SolukYazi, Cizim.Sol);
            if (acilir)
                Cizim.Yazi(g, "Aç ›", AltFont, new Rectangle(x + (int)en - 56, alan.Top + 54, 40, 16), Tema.AnaRenk,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
        using var kalem = new Pen(Tema.Cizgi);
        g.DrawLine(kalem, alan.Left, alan.Top, alan.Right, alan.Top);
        g.DrawLine(kalem, alan.Left, alan.Bottom, alan.Right, alan.Bottom);
        for (var i = 1; i < _hucreler.Length; i++)
        {
            var x = alan.Left + (int)(i * en);
            g.DrawLine(kalem, x, alan.Top + 12, x, alan.Bottom - 12);
        }
    }
}
