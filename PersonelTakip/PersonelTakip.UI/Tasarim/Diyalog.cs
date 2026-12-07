using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace PersonelTakip.UI.Tasarim;

/// <summary>
/// Pencerelerin üstündeki beyaz başlık: renkli simge kutusu (veya kişinin baş harfleri), kalın başlık ve soluk açıklama.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
class DiyalogBasligi : XtraUserControl
{
    public const int Yukseklik = 84;

    private static readonly Font BaslikFontu = Tema.Font(12F, FontStyle.Bold);
    private static readonly Font AciklamaFontu = Tema.Font(9F);

    private string _baslik = "", _aciklama = "", _simge = Simgeler.Kisiler, _avatar = "";
    private Color _renk = Tema.Yesil;

    public DiyalogBasligi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Top;
        Height = Yukseklik;
        BackColor = Tema.Kart;
    }

    /// <summary>Alttaki ayırıcı çizgi. Mesaj kutusunda metin başlığa yakın dursun diye kapatılır.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Cizgili { get; set; } = true;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Baslik { get => _baslik; set { _baslik = value; Invalidate(); } }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Aciklama { get => _aciklama; set { _aciklama = value; Invalidate(); } }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Simge { get => _simge; set { _simge = value; Invalidate(); } }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color Renk { get => _renk; set { _renk = value; Invalidate(); } }

    /// <summary>Doluysa simge yerine bu adın baş harfleri, listedeki avatarla aynı renkte çizilir.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Avatar { get => _avatar; set { _avatar = value; Invalidate(); } }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Tema.Kart);
        var kutu = new Rectangle(24, (Height - 48) / 2, 48, 48);
        if (_avatar.Trim() != "") Cizim.Avatar(g, _avatar, kutu);
        else
        {
            Cizim.Doldur(g, kutu, 12, Cizim.Pastel(_renk));
            Cizim.Simge(g, _simge, 16F, kutu, _renk);
        }
        var yazi = new Rectangle(88, 0, Width - 104, Height);
        var ust = _aciklama == "" ? (Height - 28) / 2 : Height / 2 - 26;
        Cizim.Yazi(g, _baslik, BaslikFontu, yazi with { Y = ust, Height = 28 }, Tema.Yazi, Cizim.Sol);
        if (_aciklama != "")
            Cizim.Yazi(g, _aciklama, AciklamaFontu, yazi with { Y = ust + 28, Height = 22 }, Tema.SolukYazi, Cizim.Sol);
        if (!Cizgili) return;
        using var cizgi = new Pen(Tema.Cizgi);
        g.DrawLine(cizgi, 0, Height - 1, Width, Height - 1);
    }
}

/// <summary>Pencerelerin altındaki gri şerit. İçine konan düğmeler sağa yaslanır; ilk eklenen en sağda durur.</summary>
[System.ComponentModel.DesignerCategory("Code")]
class DiyalogAlti : PanelControl
{
    public const int Yukseklik = 64;

    public DiyalogAlti()
    {
        Dock = DockStyle.Bottom;
        Height = Yukseklik;
        BorderStyle = BorderStyles.NoBorder;
        BackColor = Tema.Zemin;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        var sag = Width - 24;
        foreach (Control dugme in Controls)
        {
            dugme.SetBounds(sag - dugme.Width, (Height - 36) / 2, dugme.Width, 36);
            sag -= dugme.Width + 10;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Tema.Zemin);
        using var cizgi = new Pen(Tema.Cizgi);
        e.Graphics.DrawLine(cizgi, 0, 0, Width, 0);
    }
}
