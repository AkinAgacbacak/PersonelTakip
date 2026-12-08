using DevExpress.Utils.Menu;
using DevExpress.XtraEditors;

namespace PersonelTakip.UI.Tasarim;

/// <summary>Ekran adı, okunmamış bildirim sayısı ve kullanıcı menüsü.</summary>
[System.ComponentModel.DesignerCategory("Code")]
class UstCubuk : XtraUserControl
{
    private static readonly Font BaslikFontu = Tema.Baslik;
    private static readonly Font RozetFontu = Tema.Font(7.5F, FontStyle.Bold);
    private static readonly Font AdFontu = Tema.Font(9F, FontStyle.Bold);
    private static readonly Font RolFontu = Tema.Font(8.25F);

    private readonly CubukDugmesi _menu;
    private readonly CubukDugmesi _zil;
    private readonly CubukDugmesi _ara;
    private readonly CubukDugmesi _kisi;
    private string _baslik = "";
    private int _okunmamis;

    public event Action? MenuTiklandi;
    public event Action? ZilTiklandi;
    public event Action? AramaTiklandi;

    public UstCubuk(string ad, string rol, DXPopupMenu menu)
    {
        Dock = DockStyle.Top;
        Height = 60;
        BackColor = Tema.Kart;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);

        _menu = new CubukDugmesi("Menüyü daralt veya genişlet", (g, r) => Cizim.Simge(g, Simgeler.Menu, 12F, r, Tema.Yazi))
        {
            Bounds = new Rectangle(14, 10, 40, 40)
        };
        _menu.Click += (_, _) => MenuTiklandi?.Invoke();

        _zil = new CubukDugmesi("Bildirimler", ZilCiz) { Size = new Size(40, 40) };
        _zil.Click += (_, _) => ZilTiklandi?.Invoke();

        _ara = new CubukDugmesi("Ekran veya personel ara (Ctrl+K)", (g, r) =>
        {
            var kutu = new RectangleF(r.X + 0.5F, r.Y + 2.5F, r.Width - 2, r.Height - 6);
            Cizim.Doldur(g, kutu, 4, Tema.Zemin, Tema.Cizgi);
            Cizim.Simge(g, Simgeler.Ara, 10F, new Rectangle(r.X + 6, r.Y, 28, r.Height - 2), Tema.SolukYazi);
            Cizim.Yazi(g, "Ara", RolFontu, new Rectangle(r.X + 34, r.Y, r.Width - 100, r.Height - 2), Tema.SolukYazi, Cizim.Sol);
            Cizim.Yazi(g, "Ctrl+K", RolFontu, new Rectangle(r.Right - 64, r.Y, 52, r.Height - 2), Tema.SolukYazi,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }) { Size = new Size(220, 40) };
        _ara.Click += (_, _) => AramaTiklandi?.Invoke();

        _kisi = new CubukDugmesi($"{ad}, {rol}", (g, r) =>
        {
            Cizim.Avatar(g, ad, new Rectangle(r.X + 6, r.Y + 5, 34, 34));
            Cizim.Yazi(g, ad, AdFontu, new Rectangle(r.X + 48, r.Y + 4, r.Width - 72, 19), Tema.Yazi, Cizim.Sol);
            Cizim.Yazi(g, rol, RolFontu, new Rectangle(r.X + 48, r.Y + 22, r.Width - 72, 16), Tema.SolukYazi, Cizim.Sol);
            Cizim.Simge(g, Simgeler.Asagi, 8F, new Rectangle(r.Right - 26, r.Y, 20, r.Height), Tema.SolukYazi);
        })
        {
            Size = new Size(Math.Max(TextRenderer.MeasureText(ad, AdFontu).Width, TextRenderer.MeasureText(rol, RolFontu).Width) + 84, 44)
        };
        _kisi.Click += (_, _) => menu.ShowPopup(_kisi, new Point(0, _kisi.Height + 2));
        Controls.AddRange([_menu, _ara, _zil, _kisi]);
    }

    public void Goster(string baslik)
    {
        _baslik = baslik;
        Invalidate();
    }

    public void Okunmamis(int sayi)
    {
        if (sayi == _okunmamis) return;
        _okunmamis = sayi;
        _zil.AccessibleName = $"Bildirimler, {sayi} okunmamış";
        _zil.Invalidate();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_kisi is null) return; // Üst sınıfın kurucusu da yerleşim ister.
        _kisi.Location = new Point(Width - _kisi.Width - 14, 8);
        _zil.Location = new Point(_kisi.Left - 50, 10);
        _ara.Location = new Point(_zil.Left - _ara.Width - 12, 10);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Tema.Kart);
        using var kalem = new Pen(Tema.Cizgi);
        e.Graphics.DrawLine(kalem, 0, Height - 1, Width, Height - 1);
        Cizim.Yazi(e.Graphics, _baslik, BaslikFontu, new Rectangle(66, 0, Math.Max(0, _ara.Left - 76), Height), Tema.Yazi, Cizim.Sol);
    }

    private void ZilCiz(Graphics g, Rectangle r)
    {
        Cizim.Simge(g, Simgeler.Zil, 13F, r, Tema.Yazi);
        if (_okunmamis == 0) return;
        var rozet = new Rectangle(r.Right - 19, r.Y + 2, 18, 18);
        Cizim.Daire(g, rozet, Tema.AnaRenk);
        Cizim.Yazi(g, _okunmamis > 9 ? "9+" : _okunmamis.ToString(), RozetFontu, rozet, Color.White);
    }

    /// <summary>İçeriğini üst çubuğun çizdiği düğme. Klavyeyle de kullanılabilir.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    private sealed class CubukDugmesi : SimpleButton
    {
        private readonly Canlandirma _ustunde;
        private readonly Action<Graphics, Rectangle> _ciz;

        public CubukDugmesi(string ad, Action<Graphics, Rectangle> ciz)
        {
            _ciz = ciz;
            AccessibleName = ToolTip = Name = ad;
            _ustunde = new Canlandirma(_ => Invalidate());
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Tema.Kart);
            var vurgu = Focused && ShowFocusCues ? 1 : _ustunde.Deger;
            Cizim.Doldur(e.Graphics, new RectangleF(0, 0, Width - 1, Height - 1), 8, Cizim.Karistir(Tema.Kart, Tema.Cizgi, vurgu));
            _ciz(e.Graphics, ClientRectangle);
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
}
