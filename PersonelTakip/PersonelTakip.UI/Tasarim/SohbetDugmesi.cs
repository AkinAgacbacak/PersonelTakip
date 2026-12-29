using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace PersonelTakip.UI.Tasarim;

/// <summary>
/// Sağ alttaki yuvarlak sohbet düğmesi. Kenarı ve gölgesi yarı saydam çizilir (katmanlı pencere), bu yüzden altındaki
/// ekranın üstünde pürüzsüz durur. Tablo satırını örterse sürüklenerek taşınır. Klavyeyle Ctrl+K, "Asistan" açar.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
sealed class SohbetDugmesi : Form
{
    public const int Cap = 56;
    private const int Golge = 14;

    private readonly Canlandirma _ustunde, _gorunme;
    private Point? _tutulan;
    private bool _tasindi, _goster;

    public SohbetDugmesi()
    {
        _ustunde = new Canlandirma(_ => Ciz());
        _gorunme = new Canlandirma(d =>
        {
            Ciz();
            if (d == 0 && !_goster) Hide();
        }, 190);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        Size = new Size(Cap + 2 * Golge, Cap + 2 * Golge);
        Cursor = Cursors.Hand;
        Text = AccessibleName = "Asistanı aç";
        AccessibleRole = AccessibleRole.PushButton;
        Ipucu.Ver(this, "Asistana sor (taşımak için sürükleyin)");
    }

    public event Action? Tiklandi;

    public event Action? Tasindi;

    /// <summary>Gölge hariç, düğmenin ekrandaki yeri.</summary>
    public Rectangle DaireAlani => new(Left + Golge, Top + Golge, Cap, Cap);

    public void DaireyiKoy(Point yer) => Location = new Point(yer.X - Golge, yer.Y - Golge);

    public void Goster(bool goster)
    {
        if (_goster == goster) return;
        _goster = goster;
        if (goster && !Visible) Show();
        _gorunme.Git(goster ? 1 : 0);
        Ciz();
    }

    // Belirirken klavye odağını ana pencereden almasın.
    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            p.ExStyle |= 0x80000 | 0x8000000 | 0x80; // LAYERED, NOACTIVATE, TOOLWINDOW
            return p;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Ciz();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left) (_tutulan, _tasindi) = (e.Location, false);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_tutulan is not { } t || Owner is null) return;
        if (!_tasindi && Math.Abs(e.X - t.X) + Math.Abs(e.Y - t.Y) < 6) return;
        _tasindi = true;
        var alan = Owner.RectangleToScreen(Owner.ClientRectangle);
        DaireyiKoy(new Point(
            Math.Clamp(DaireAlani.X + e.X - t.X, alan.Left, Math.Max(alan.Left, alan.Right - Cap)),
            Math.Clamp(DaireAlani.Y + e.Y - t.Y, alan.Top, Math.Max(alan.Top, alan.Bottom - Cap))));
        Tasindi?.Invoke();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        var tiklandi = _tutulan is not null && !_tasindi;
        _tutulan = null;
        if (tiklandi && _goster && ClientRectangle.Contains(e.Location)) Tiklandi?.Invoke();
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _ustunde.Git(1); }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _ustunde.Git(0); }

    private void Ciz()
    {
        if (!IsHandleCreated || IsDisposed) return;
        using var resim = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(resim))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var daire = new RectangleF(Golge, Golge, Cap - 1, Cap - 1);
            for (var i = 10; i > 0; i--)
            {
                var katman = RectangleF.Inflate(daire, i, i);
                katman.Offset(0, 3);
                using var golge = new SolidBrush(Color.FromArgb(5 + (int)(2 * _ustunde.Deger), Tema.Yazi));
                g.FillEllipse(golge, katman);
            }
            using (var firca = new SolidBrush(Cizim.Karistir(Tema.AnaRenk, Tema.AnaRenkKoyu, _ustunde.Deger))) g.FillEllipse(firca, daire);
            Cizim.SaydamSimge(g, Simgeler.Sohbet, 17F, daire, Color.White);
        }
        Yansit(resim, (byte)(255 * _gorunme.Deger));
    }

    private void Yansit(Bitmap resim, byte saydamlik)
    {
        var ekran = GetDC(IntPtr.Zero);
        var bellek = CreateCompatibleDC(ekran);
        var kaynak = resim.GetHbitmap(Color.FromArgb(0));
        var eski = SelectObject(bellek, kaynak);
        try
        {
            var boyut = resim.Size;
            var sifir = Point.Empty;
            var karisim = new Karisim { Alfa = saydamlik, Bicim = 1 }; // AC_SRC_ALPHA
            UpdateLayeredWindow(Handle, ekran, IntPtr.Zero, ref boyut, bellek, ref sifir, 0, ref karisim, 2);
        }
        finally
        {
            SelectObject(bellek, eski);
            DeleteObject(kaynak);
            DeleteDC(bellek);
            ReleaseDC(IntPtr.Zero, ekran);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _ustunde.Dispose();
            _gorunme.Dispose();
        }
        base.Dispose(disposing);
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct Karisim
    {
        public byte Islem, Bayrak, Alfa, Bicim;
    }

    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr pencere);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr pencere, IntPtr dc);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr nesne);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr nesne);
    [DllImport("user32.dll")]
    private static extern bool UpdateLayeredWindow(IntPtr pencere, IntPtr ekran, IntPtr yer, ref Size boyut, IntPtr kaynak, ref Point kaynakYeri,
        int anahtar, ref Karisim karisim, int bayrak);
}
