using System.Text.RegularExpressions;

namespace PersonelTakip.UI.Tasarim;

/// <summary>
/// Sohbet balonu. Metni kendisi satırlara böler ve çizer; HTML etiketi yorumlanmaz, bu yüzden model metni biçimi bozamaz.
/// Markdown'dan yalnızca kalın yazı, başlık ve madde işareti anlaşılır. Çift tık veya Ctrl+C metni kopyalar.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
sealed partial class SohbetBalonu : Control
{
    private const int Bosluk = 12, SatirArasi = 4, MaddeGirintisi = 16;
    private const TextFormatFlags Bicim = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
    private static readonly Font Duz = Tema.Govde, Kalin = Tema.Font(10F, FontStyle.Bold);

    private readonly record struct Kelime(string Metin, bool Kalin, bool OnundeBosluk);
    private readonly record struct Yer(string Metin, bool Kalin, int X, int Y);

    private readonly List<Yer> _yerler = [];
    private readonly Dictionary<(string, bool), int> _enler = [];
    private string _metin = "";
    private readonly Canlandirma _belirme;
    private readonly System.Windows.Forms.Timer _nokta = new() { Interval = 40 };
    private bool _bekliyor;

    public SohbetBalonu(string metin, bool kullanici, bool belirsin = false)
    {
        _belirme = new Canlandirma(_ => Invalidate(), 220);
        _nokta.Tick += (_, _) => Invalidate();
        _belirme.Bastan(belirsin ? 0 : 1, 1);
        Kullanici = kullanici;
        _metin = metin;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
            | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        BackColor = Tema.Zemin;
        AccessibleRole = AccessibleRole.StaticText;
        AccessibleName = (kullanici ? "Siz: " : "Asistan: ") + DuzMetin;
        Ipucu.Ver(this, "Kopyalamak için çift tıklayın");
    }

    public bool Kullanici { get; }

    /// <summary>Yanıt beklenirken üç nokta yumuşakça yanıp söner.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Bekliyor
    {
        get => _bekliyor;
        set
        {
            if (_bekliyor == value) return;
            _bekliyor = value;
            _nokta.Enabled = value && Tema.Hareketli;
            Invalidate();
        }
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Hata { get; set; }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Metin
    {
        get => _metin;
        set
        {
            _metin = value;
            AccessibleName = (Kullanici ? "Siz: " : "Asistan: ") + DuzMetin;
        }
    }

    private string DuzMetin => _metin.Replace("**", "").Replace("`", "");

    /// <summary>Metni verilen en fazla genişliğe yerleştirir, gereken boyutu döndürür.</summary>
    public Size Olc(int enFazla)
    {
        _yerler.Clear();
        if (Bekliyor) return new Size(64, Duz.Height + 2 * Bosluk);
        var ic = enFazla - 2 * Bosluk;
        var satirBoyu = Duz.Height + SatirArasi;
        var y = Bosluk;
        var sag = 0;
        foreach (var ham in _metin.Replace("\r", "").Trim('\n').Split('\n'))
        {
            var (satir, girinti, tumuKalin) = Coz(ham);
            if (satir.Trim() == "") { y += satirBoyu / 2; continue; }
            var x = girinti;
            if (MaddeSatiri().IsMatch(ham)) _yerler.Add(new("•", false, Bosluk + girinti - 12, y));
            foreach (var k in Kelimeler(satir, tumuKalin))
            {
                var kalan = k.Metin;
                var bosluk = k.OnundeBosluk && x > girinti ? En(" ", false) : 0;
                if (x > girinti && x + bosluk + En(kalan, k.Kalin) > ic) { x = girinti; y += satirBoyu; bosluk = 0; }
                // Satıra sığmayan tek kelime (ör. uzun bağlantı) harf harf bölünür.
                while (kalan.Length > 1 && x + bosluk + En(kalan, k.Kalin) > ic)
                {
                    var n = kalan.Length - 1;
                    while (n > 1 && x + bosluk + TextRenderer.MeasureText(kalan[..n], k.Kalin ? Kalin : Duz, Size.Empty, Bicim).Width > ic) n--;
                    _yerler.Add(new(kalan[..n], k.Kalin, Bosluk + x + bosluk, y));
                    kalan = kalan[n..];
                    (x, bosluk) = (girinti, 0);
                    y += satirBoyu;
                    sag = ic;
                }
                _yerler.Add(new(kalan, k.Kalin, Bosluk + x + bosluk, y));
                x += bosluk + En(kalan, k.Kalin);
                sag = Math.Max(sag, x);
            }
            y += satirBoyu;
        }
        Invalidate();
        return new Size(Math.Min(enFazla, sag + 2 * Bosluk + 2), y - SatirArasi + Bosluk);
    }

    private static (string Satir, int Girinti, bool Kalin) Coz(string ham)
    {
        if (BaslikSatiri().Match(ham) is { Success: true } b) return (b.Groups[1].Value.Replace("**", ""), 0, true);
        if (MaddeSatiri().Match(ham) is { Success: true } m) return (m.Groups[1].Value, MaddeGirintisi, false);
        return (ham, 0, false);
    }

    private static IEnumerable<Kelime> Kelimeler(string satir, bool kalin)
    {
        var parcalar = satir.Replace("`", "").Split("**");
        var bosluk = false;
        for (var i = 0; i < parcalar.Length; i++)
        {
            // Kapanmamış ** (yanıt akarken) sonuna kadar kalın sayılır.
            var k = kalin || i % 2 == 1;
            foreach (var parca in BoslukAyir().Split(parcalar[i]))
            {
                if (parca == "") continue;
                if (string.IsNullOrWhiteSpace(parca)) { bosluk = true; continue; }
                yield return new Kelime(parca, k, bosluk);
                bosluk = false;
            }
        }
    }

    private int En(string metin, bool kalin)
    {
        if (!_enler.TryGetValue((metin, kalin), out var en))
            _enler[(metin, kalin)] = en = TextRenderer.MeasureText(metin, kalin ? Kalin : Duz, Size.Empty, Bicim).Width;
        return en;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Tema.Zemin);
        Color Belir(Color c) => Cizim.Karistir(Tema.Zemin, c, _belirme.Deger);
        var zemin = Belir(Kullanici ? Tema.AnaRenk : Hata ? Tema.TehlikeZemin : Tema.Kart);
        Cizim.Doldur(g, new RectangleF(0.5F, 0.5F, Width - 2, Height - 2), 14, zemin, Kullanici ? null : Belir(Focused ? Tema.AnaRenk : Tema.CizgiAcik));
        if (Bekliyor)
        {
            for (var i = 0; i < 3; i++)
            {
                var parlaklik = Tema.Hareketli ? 0.3 + 0.35 * (1 + Math.Sin(Environment.TickCount64 / 180.0 - i * 0.9)) : 0.7;
                Cizim.Daire(g, new RectangleF(18 + i * 11, Height / 2F - 3.5F, 6, 6), Belir(Cizim.Karistir(Tema.Kart, Tema.SolukYazi, parlaklik)));
            }
            return;
        }
        var renk = Belir(Kullanici ? Color.White : Hata ? Tema.Tehlike : Tema.Yazi);
        foreach (var k in _yerler)
            TextRenderer.DrawText(g, k.Metin, k.Kalin ? Kalin : Duz, new Point(k.X, k.Y), renk, Bicim);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }

    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnDoubleClick(EventArgs e)
    {
        base.OnDoubleClick(e);
        Kopyala();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyData == (Keys.Control | Keys.C)) Kopyala();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _belirme.Dispose();
            _nokta.Dispose();
        }
        base.Dispose(disposing);
    }

    private void Kopyala()
    {
        if (DuzMetin.Trim() is { Length: > 0 } metin) Clipboard.SetText(metin);
    }

    [GeneratedRegex(@"^\s{0,3}#{1,6}\s+(.*)$")] private static partial Regex BaslikSatiri();
    [GeneratedRegex(@"^\s*[-*•]\s+(.*)$")] private static partial Regex MaddeSatiri();
    [GeneratedRegex(@"(\s+)")] private static partial Regex BoslukAyir();
}

/// <summary>Yalnızca simgeli küçük düğme (sohbet başlığı ve gönder). Klavyeyle de kullanılır.</summary>
[System.ComponentModel.DesignerCategory("Code")]
sealed class SimgeDugmesi : Control
{
    private readonly Canlandirma _ustunde;
    private string _simge;

    public SimgeDugmesi(string simge, string ad, Action islem, bool dolu = false)
    {
        _ustunde = new Canlandirma(_ => Invalidate());
        _simge = simge;
        Dolu = dolu;
        Size = new Size(36, 36);
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleRole = AccessibleRole.PushButton;
        AccessibleName = ad;
        Ipucu.Ver(this, ad);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        Click += (_, _) => islem();
    }

    private bool Dolu { get; }

    public void Degistir(string simge, string ad)
    {
        _simge = simge;
        AccessibleName = ad;
        Ipucu.Ver(this, ad);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Tema.Kart);
        var r = new RectangleF(0.5F, 0.5F, Width - 2, Height - 2);
        var zemin = !Enabled ? Tema.NotrZemin
            : Dolu ? Cizim.Karistir(Tema.AnaRenk, Tema.AnaRenkKoyu, _ustunde.Deger)
            : Cizim.Karistir(BackColor, Tema.NotrZemin, _ustunde.Deger);
        Cizim.Doldur(g, r, Height / 2F, zemin, Focused && ShowFocusCues ? Tema.AnaRenk : null);
        Cizim.Simge(g, _simge, 11F, ClientRectangle, !Enabled ? Tema.SolukYazi : Dolu ? Color.White : Tema.Notr);
    }

    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        if (Parent is not null) BackColor = Parent.BackColor;
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _ustunde.Git(1); }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _ustunde.Git(0); }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }

    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is not (Keys.Enter or Keys.Space)) return;
        e.SuppressKeyPress = true;
        OnClick(EventArgs.Empty);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _ustunde.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Geçmiş listesinde bir sohbet: başlık, tarih ve sil düğmesi.</summary>
[System.ComponentModel.DesignerCategory("Code")]
sealed class SohbetSatiri : Control
{
    private readonly string _baslik, _tarih;
    private readonly Canlandirma _ustunde;

    public SohbetSatiri(string baslik, string tarih, Action ac, Action sil)
    {
        (_baslik, _tarih) = (baslik, tarih);
        _ustunde = new Canlandirma(_ => Invalidate());
        Height = 56;
        Cursor = Cursors.Hand;
        TabStop = true;
        BackColor = Tema.Kart;
        AccessibleRole = AccessibleRole.ListItem;
        AccessibleName = $"{baslik}, {tarih}";
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
            | ControlStyles.UserPaint | ControlStyles.Selectable, true);
        Click += (_, _) => ac();
        var silDugmesi = new SimgeDugmesi(Simgeler.Sil, "Sohbeti sil", sil);
        Controls.Add(silDugmesi);
        Resize += (_, _) => silDugmesi.Location = new Point(Width - silDugmesi.Width - 10, (Height - silDugmesi.Height) / 2);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Tema.Zemin);
        Cizim.Doldur(e.Graphics, new RectangleF(0.5F, 0.5F, Width - 2, Height - 2), 14, Tema.Kart,
            Focused ? Tema.AnaRenk : Cizim.Karistir(Tema.CizgiAcik, Tema.AnaRenk, 0.6 * _ustunde.Deger));
        Cizim.Yazi(e.Graphics, _baslik, Tema.Govde, new Rectangle(14, 9, Width - 76, 20), Tema.Yazi, Cizim.Sol);
        Cizim.Yazi(e.Graphics, _tarih, Tema.KucukYazi, new Rectangle(14, 30, Width - 76, 16), Tema.SolukYazi, Cizim.Sol);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _ustunde.Git(1); }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _ustunde.Git(0); }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }

    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space) OnClick(EventArgs.Empty);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _ustunde.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Boş sohbetteki örnek soru: yuvarlak, üzerine gelince yumuşakça renklenir.</summary>
[System.ComponentModel.DesignerCategory("Code")]
sealed class SoruCipi : Control
{
    private readonly Canlandirma _ustunde;

    public SoruCipi(string soru)
    {
        _ustunde = new Canlandirma(_ => Invalidate());
        Text = AccessibleName = soru;
        Height = 40;
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleRole = AccessibleRole.PushButton;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
            | ControlStyles.UserPaint | ControlStyles.Selectable, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var u = _ustunde.Deger;
        e.Graphics.Clear(Tema.Zemin);
        Cizim.Doldur(e.Graphics, new RectangleF(0.5F, 0.5F, Width - 2, Height - 2), 14, Cizim.Karistir(Tema.Kart, Tema.AnaRenkZemin, u),
            Focused ? Tema.AnaRenk : Cizim.Karistir(Tema.Cizgi, Tema.AnaRenk, 0.4 * u));
        Cizim.Yazi(e.Graphics, Text, Tema.Govde, new Rectangle(16, 0, Width - 32, Height - 1), Cizim.Karistir(Tema.Yazi, Tema.AnaRenk, u), Cizim.Sol);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _ustunde.Git(1); }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _ustunde.Git(0); }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }

    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space) OnClick(EventArgs.Empty);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _ustunde.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Soru kutusunun yuvarlak çerçevesi. Odaklanınca kenarı yumuşakça vişneye döner.</summary>
[System.ComponentModel.DesignerCategory("Code")]
sealed class GirisKutusu : Panel
{
    private readonly Canlandirma _odak;

    public GirisKutusu(Control kutu)
    {
        _odak = new Canlandirma(_ => Invalidate());
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
        BackColor = Tema.Kart;
        Padding = new Padding(16, 6, 16, 6);
        Controls.Add(kutu);
        kutu.Enter += (_, _) => _odak.Git(1);
        kutu.Leave += (_, _) => _odak.Git(0);
        Click += (_, _) => kutu.Focus();
        Cursor = Cursors.IBeam;
    }

    protected override void OnPaint(PaintEventArgs e) =>
        Cizim.Doldur(e.Graphics, new RectangleF(0.5F, 0.5F, Width - 2, Height - 2), Height / 2F, Tema.Zemin,
            Cizim.Karistir(Tema.Cizgi, Tema.AnaRenk, 0.7 * _odak.Deger));

    protected override void Dispose(bool disposing)
    {
        if (disposing) _odak.Dispose();
        base.Dispose(disposing);
    }
}
