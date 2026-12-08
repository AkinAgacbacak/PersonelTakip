using DevExpress.XtraEditors;

namespace PersonelTakip.UI.Tasarim;

/// <summary>Beyaz, yuvarlak köşeli, gölgeli kutu. Canlı kart, fare üstüne gelince yükselir ve gölgesi yayılır.</summary>
[System.ComponentModel.DesignerCategory("Code")]
class Kart : XtraUserControl
{
    private const int Bosluk = 8;
    private const int Yaricap = 10;

    private static readonly Font BaslikFontu = Tema.Font(10.5F, FontStyle.Bold);

    private readonly Canlandirma _ustunde;
    private readonly bool _canli;

    public Kart(string baslik = "", bool canli = false)
    {
        _canli = canli;
        _ustunde = new Canlandirma(_ => Invalidate());
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
            | ControlStyles.UserPaint, true);
        BackColor = Tema.Kart;
        Baslik = baslik;
        Padding = new Padding(Bosluk + 12, Bosluk + (baslik == "" ? 10 : 42), Bosluk + 12, Bosluk + 12);
    }

    protected string Baslik { get; }

    /// <summary>Alt sınıf kendi içeriğini çizer.</summary>
    protected virtual void Icerik(Graphics g) { }

    protected override void OnPaintBackground(PaintEventArgs e) { }

    protected override void OnPaint(PaintEventArgs e)
    {
        var v = _ustunde.Deger;
        var govde = new RectangleF(Bosluk, Bosluk - (float)(2 * v), Width - 2 * Bosluk - 1, Height - 2 * Bosluk - 1);
        e.Graphics.Clear(Tema.Zemin);
        Cizim.Golge(e.Graphics, govde, Yaricap, 4 + (int)(3 * v), 1 + (int)(2 * v), 3 + (int)(3 * v));
        Cizim.Doldur(e.Graphics, govde, Yaricap, Tema.Kart, Tema.Cizgi);
        if (Baslik != "")
            Cizim.Yazi(e.Graphics, Baslik, BaslikFontu, new Rectangle(Bosluk + 14, Bosluk + 8, Width - 2 * Bosluk - 28, 28),
                Tema.Yazi, Cizim.Sol);
        Icerik(e.Graphics);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (_canli) _ustunde.Git(1);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        // Fare kartın içindeki bir düğmeye geçtiyse kart yüksek kalır.
        if (_canli && !ClientRectangle.Contains(PointToClient(MousePosition))) _ustunde.Git(0);
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (_canli && e.Control is { } k) k.MouseLeave += (_, _) => OnMouseLeave(EventArgs.Empty);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _ustunde.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Özet ekranındaki sayı kutusu.</summary>
[System.ComponentModel.DesignerCategory("Code")]
class SayiKarti : Kart
{
    private static readonly Font SayiFontu = Tema.Font(20F, FontStyle.Bold);
    private static readonly Font AdFontu = Tema.Font(9.75F, FontStyle.Bold);
    private static readonly Font AltFont = Tema.Font(9F);

    private readonly string _ad;
    private readonly string _simge;
    private readonly Color _renk;
    private readonly Canlandirma _sayma;
    private string _aciklama = "";
    private int _sayi;
    private bool _tiklanir;

    public SayiKarti(string ad, string simge, Color renk) : base(canli: true)
    {
        _ad = ad;
        _simge = simge;
        _renk = renk;
        _sayma = new Canlandirma(_ => Invalidate(), 500);
    }

    /// <summary>Kartı ayrıntıya götüren düğmeye çevirir: el imleci, ipucu, sağ altta ok; Enter/boşluk da çalıştırır.</summary>
    public void Tiklaninca(string ipucu, Action islem)
    {
        _tiklanir = true;
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleRole = AccessibleRole.PushButton;
        Ipucu.Ver(this, ipucu);
        Click += (_, _) => islem();
        KeyDown += (_, e) => { if (e.KeyCode is Keys.Enter or Keys.Space) islem(); };
    }

    /// <summary>Sayı sıfırdan hedefe doğru sayar.</summary>
    public void Goster(int sayi, string aciklama)
    {
        _sayi = sayi;
        _aciklama = aciklama;
        AccessibleName = $"{_ad}: {sayi}. {aciklama}";
        _sayma.Bastan(0, 1);
    }

    protected override void Icerik(Graphics g)
    {
        var en = Width - 96;
        Cizim.Yazi(g, _ad, AdFontu, new Rectangle(24, 18, en, 20), Tema.Yazi, Cizim.Sol);
        Cizim.Yazi(g, ((int)Math.Round(_sayi * _sayma.Deger)).ToString(), SayiFontu, new Rectangle(22, 38, en, 38), _renk, Cizim.Sol);
        Cizim.Yazi(g, _aciklama, AltFont, new Rectangle(24, 77, Width - (_tiklanir ? 104 : 48), 18), Tema.SolukYazi, Cizim.Sol);
        var kutu = new Rectangle(Width - 64, 24, 40, 40);
        Cizim.Doldur(g, kutu, 8, Cizim.Pastel(_renk));
        Cizim.Simge(g, _simge, 14F, kutu, _renk);
        if (_tiklanir) Cizim.Yazi(g, "Aç ›", AltFont, new Rectangle(Width - 74, 77, 50, 18), _renk,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _sayma.Dispose();
        base.Dispose(disposing);
    }
}
