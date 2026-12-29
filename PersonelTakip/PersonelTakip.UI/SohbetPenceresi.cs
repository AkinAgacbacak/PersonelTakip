using System.Runtime.InteropServices;
using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.Core.YapayZeka;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI;

/// <summary>
/// Sağ altta açılan asistan sohbeti. Ana pencereye bağlı ayrı bir penceredir: köşe ve gölgeyi Windows yumuşatır,
/// açılıp kapanırken belirir ve kayar. Ekran değişince kapanmaz ve sohbet sürer.
/// Yönetici geçmiş sohbetlerini açıp sürdürebilir; diğer rollerde sohbet oturumla birlikte biter.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
sealed class SohbetPenceresi : Form
{
    private const int En = 420, Boy = 580, Kenar = 20, Kayma = 18, Yaricap = 12;

    /// <summary>Kaydırınca yatay çubuk çıkmayan, yerleşimi elle yapılan alan.</summary>
    private sealed class Akis : Panel
    {
        public Akis()
        {
            DoubleBuffered = true;
            AutoScroll = true;
        }

        // Odaklanan balonun kaydırmayı zıplatmasını önler.
        protected override Point ScrollToControl(Control etkin) => DisplayRectangle.Location;
    }

    private readonly Depolar _depolar;
    private readonly Kullanici _kullanici;
    private readonly AyarServisi _ayarlar;
    private readonly SohbetGecmisi _gecmis;
    private readonly SohbetDugmesi _dugme = new();
    private readonly Canlandirma _acilis;
    private readonly Akis _akis = new() { Dock = DockStyle.Fill, BackColor = Tema.Zemin };
    private readonly TextEdit _soru = new() { Name = "Soru", Dock = DockStyle.Fill };
    private readonly SimgeDugmesi _gonder;
    private readonly SimgeDugmesi? _gecmisDugmesi;
    private readonly Action _aramaAc;
    private Form? _ana;
    private AsistanServisi? _servis;
    private YapayZekaAyarlari? _servisAyari;
    private Sohbet? _sohbet;
    private CancellationTokenSource? _iptal;
    private bool _bos = true, _listede, _acik, _yerlesiyor, _yumusakKose;

    /// <summary>Sağ alt köşenin ana pencerenin sağ alt köşesine uzaklığı. Sürükleyince değişir, ana pencere taşınınca korunur.</summary>
    private Size _dugmeUzakligi = new(Kenar, Kenar), _uzaklik = new(Kenar, Kenar);

    public SohbetPenceresi(Depolar depolar, Kullanici kullanici, AyarServisi ayarlar, Action aramaAc)
    {
        _depolar = depolar;
        _kullanici = kullanici;
        _ayarlar = ayarlar;
        _aramaAc = aramaAc;
        _gecmis = new SohbetGecmisi(depolar.Sohbetler, kullanici);
        _acilis = new Canlandirma(AcilisAdimi, 190);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        BackColor = Tema.Kart;
        Size = new Size(En, Boy);
        Opacity = 0;
        Text = "Asistan sohbeti"; // Ekran okuyucu için.

        var baslik = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = Tema.Kart, Cursor = Cursors.SizeAll };
        baslik.Paint += (_, e) =>
        {
            Cizim.Simge(e.Graphics, Simgeler.Sohbet, 13F, new Rectangle(14, 0, 28, 53), Tema.AnaRenk);
            Cizim.Yazi(e.Graphics, _listede ? "Geçmiş sohbetler" : "Asistan", Tema.AltBaslik, new Rectangle(48, 0, 200, 53), Tema.Yazi, Cizim.Sol);
            using var kalem = new Pen(Tema.CizgiAcik);
            e.Graphics.DrawLine(kalem, 0, 53, baslik.Width, 53);
        };
        Tasinabilir(baslik);
        var dugmeler = new List<SimgeDugmesi> { new(Simgeler.Arti, "Yeni sohbet", YeniSohbet), new(Simgeler.Kapat, "Kapat (Esc)", Kapat) };
        if (_gecmis.Acik) dugmeler.Insert(0, _gecmisDugmesi = new(Simgeler.Gecmis, "Geçmiş sohbetler", GecmisiAcKapat));
        baslik.Controls.AddRange([.. dugmeler]);
        baslik.Resize += (_, _) =>
        {
            for (var i = 0; i < dugmeler.Count; i++) dugmeler[i].Location = new Point(baslik.Width - 10 - 38 * (dugmeler.Count - i), 8);
        };

        _soru.Properties.MaxLength = 1000;
        _soru.Properties.AutoHeight = false;
        _soru.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _soru.Properties.Appearance.BackColor = _soru.Properties.AppearanceDisabled.BackColor = _soru.Properties.AppearanceReadOnly.BackColor
            = _soru.Properties.AppearanceFocused.BackColor = Tema.Zemin;
        _soru.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            Gonder(_soru.Text);
        };
        _gonder = new SimgeDugmesi(Simgeler.Gonder, "Gönder", () => { if (_iptal is null) Gonder(_soru.Text); else _iptal.Cancel(); }, dolu: true)
        {
            Dock = DockStyle.Right, Width = 38
        };
        var alt = new Panel { Dock = DockStyle.Bottom, Height = 62, Padding = new Padding(14, 12, 14, 12), BackColor = Tema.Kart };
        alt.Controls.Add(new GirisKutusu(_soru) { Dock = DockStyle.Fill });
        alt.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8, BackColor = Tema.Kart });
        alt.Controls.Add(_gonder);

        Controls.Add(_akis);
        Controls.Add(alt);
        Controls.Add(baslik);
        _akis.ClientSizeChanged += (_, _) => Yerlestir(sonaIn: false);
        _dugme.Tiklandi += Ac;
        _dugme.Tasindi += () => { if (_ana is not null) _dugmeUzakligi = Uzaklik(_dugme.DaireAlani); };
        Karsilama();
    }

    /// <summary>Düğmeyi ana pencereye bağlar. Ana pencere taşınınca, boyutlanınca ya da gizlenince ikisi de onu izler.</summary>
    public void Bagla(Form ana)
    {
        ana.Shown += (_, _) =>
        {
            _ana = ana;
            Owner = _dugme.Owner = ana;
            Yerles();
            Tazele();
        };
        ana.Move += (_, _) => Yerles();
        ana.ClientSizeChanged += (_, _) => Yerles();
        ana.VisibleChanged += (_, _) =>
        {
            // Sahibi gizlenen pencere kendiliğinden gizlenmez; ortak bilgisayar ekranında sohbet açık kalmasın.
            if (!ana.Visible && _acik) Kapat(aninda: true);
            Tazele();
        };
    }

    /// <summary>Düğme yalnızca bağlantı kurulmuşsa görünür; yönetici kapalıyken de görür ki nereden açılacağını öğrensin.</summary>
    public void Tazele() => _dugme.Goster(_ana is { Visible: true } && !_acik
        && (YapayZekaBaglantisi.Ayar.Hazir || _kullanici.Var(Yetki.SistemYonet)));

    public void Ac()
    {
        if (_ana is null) return;
        // Anahtar dosyası uygulama açıkken eklendiyse yeniden başlatmadan algılanır.
        if (!YapayZekaBaglantisi.Ayar.Hazir) YapayZekaBaglantisi.Yukle(_ayarlar);
        var hazir = YapayZekaBaglantisi.Ayar.Hazir;
        _soru.Enabled = _gonder.Enabled = hazir;
        _soru.Properties.NullValuePrompt = hazir ? "Bir soru yazın" : "Yapay zekâ bağlantısı kapalı";
        if (!_acik) _uzaklik = _dugmeUzakligi; // Düğme nereye taşındıysa pencere orada açılır.
        _acik = true;
        Yerles();
        if (!Visible) Show();
        Activate();
        Tazele();
        if (_bos && !_listede) Karsilama();
        else Yerlestir(sonaIn: !_listede);
        _soru.Focus();
        _acilis.Git(1);
    }

    private void Kapat() => Kapat(aninda: false);

    private void Kapat(bool aninda)
    {
        _acik = false;
        if (_ana is { Visible: true }) _ana.Activate();
        if (aninda)
        {
            _acilis.Bastan(0, 0);
            Opacity = 0;
            Hide();
        }
        else _acilis.Git(0);
        Tazele();
    }

    /// <summary>0 kapalı, 1 açık: pencere aşağıdan yukarı kayarak belirir.</summary>
    private void AcilisAdimi(double d)
    {
        if (IsDisposed) return;
        Opacity = d;
        Yerles();
        if (d == 0 && !_acik) Hide();
    }

    private Rectangle AnaAlan => _ana!.RectangleToScreen(_ana.ClientRectangle);

    private Size Uzaklik(Rectangle r) => new(AnaAlan.Right - r.Right, AnaAlan.Bottom - r.Bottom);

    private void Yerles()
    {
        if (_ana is null || _yerlesiyor || _ana.WindowState == FormWindowState.Minimized || _ana.ClientSize.Width < 100) return;
        _yerlesiyor = true;
        var alan = AnaAlan;
        _dugme.DaireyiKoy(Sigdir(new Size(SohbetDugmesi.Cap, SohbetDugmesi.Cap), _dugmeUzakligi, alan));
        var boyut = new Size(Math.Min(En, alan.Width - 2 * Kenar), Math.Min(Boy, alan.Height - 2 * Kenar));
        var yer = Sigdir(boyut, _uzaklik, alan);
        yer.Y += (int)((1 - _acilis.Deger) * Kayma);
        Bounds = new Rectangle(yer, boyut);
        _yerlesiyor = false;
    }

    private static Point Sigdir(Size boyut, Size uzaklik, Rectangle alan) => new(
        Math.Clamp(alan.Right - uzaklik.Width - boyut.Width, alan.Left, Math.Max(alan.Left, alan.Right - boyut.Width)),
        Math.Clamp(alan.Bottom - uzaklik.Height - boyut.Height, alan.Top, Math.Max(alan.Top, alan.Bottom - boyut.Height)));

    private void Tasinabilir(Control tutamac)
    {
        Point? tutulan = null;
        tutamac.MouseDown += (_, e) => tutulan = e.Button == MouseButtons.Left ? e.Location : null;
        tutamac.MouseUp += (_, _) => tutulan = null;
        tutamac.MouseMove += (_, e) =>
        {
            if (tutulan is not { } t || _ana is null) return;
            _uzaklik = Uzaklik(new Rectangle(Left + e.X - t.X, Top + e.Y - t.Y, Width, Height));
            Yerles();
            _uzaklik = Uzaklik(Bounds); // Kenara dayanınca birikmesin.
        };
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            if (_listede) SohbetiGoster();
            else Kapat();
            return true;
        }
        if (keyData == (Keys.Control | Keys.K))
        {
            _aramaAc();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Alt+F4 sohbeti kapatır, yok etmez; ana pencere kapanınca gerçekten kapanır.</summary>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Kapat();
        }
        base.OnFormClosing(e);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr pencere, int ozellik, ref int deger, int boyut);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        const int koseTercihi = 33, kenarRengi = 34;
        var yuvarlak = 2;
        var renk = ColorTranslator.ToWin32(Tema.Cizgi);
        // Windows 11 köşeyi ve gölgeyi kendisi yumuşatır. Windows 10'da bu özellik yoktur; köşe bölgeyle kesilir.
        _yumusakKose = DwmSetWindowAttribute(Handle, koseTercihi, ref yuvarlak, sizeof(int)) == 0;
        if (_yumusakKose) DwmSetWindowAttribute(Handle, kenarRengi, ref renk, sizeof(int));
        KoseleriKes();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (IsHandleCreated) KoseleriKes();
    }

    private void KoseleriKes()
    {
        if (_yumusakKose) return;
        using var yol = Cizim.Yuvarlak(new RectangleF(0, 0, Width, Height), Yaricap);
        var eski = Region;
        Region = new Region(yol);
        eski?.Dispose();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams;
            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000)) p.ClassStyle |= 0x20000; // CS_DROPSHADOW
            return p;
        }
    }

    private void YeniSohbet()
    {
        _iptal?.Cancel();
        _servis = null;
        _sohbet = null;
        _bos = true;
        SohbetiGoster();
        _soru.Focus();
    }

    /// <summary>Boş sohbette role göre örnek sorular: tıklanınca sorulur.</summary>
    private void Karsilama()
    {
        Temizle();
        Etiket(!YapayZekaBaglantisi.Ayar.Hazir
            ? "Yapay zekâ bağlantısı kurulmamış. Güvenlik ve Ayarlar > Yapay Zekâ ekranından açabilirsiniz."
            : "Yalnızca sizin görebildiğiniz kayıtları okur, kayıt değiştirmez."
              + (_gecmis.Acik ? $" Sohbetleriniz {SohbetGecmisi.SaklamaGunu} gün saklanır." : " Sohbet, oturum kapanınca silinir."));
        if (YapayZekaBaglantisi.Ayar.Hazir)
            foreach (var ornek in AsistanTarzi.Ornekler(_kullanici))
            {
                var dugme = new SoruCipi(ornek);
                dugme.Click += (_, _) => BeginInvoke(() => Gonder(ornek)); // İlk soruda örnek düğmeleri silinir; tıklama önce bitsin.
                _akis.Controls.Add(dugme);
            }
        Yerlestir(sonaIn: false);
    }

    private void GecmisiAcKapat()
    {
        if (_listede) SohbetiGoster();
        else if (_iptal is null) Listele(); // Yanıt akarken balonlar silinmesin.
    }

    private void Listele()
    {
        ListeModu(true);
        Temizle();
        var sohbetler = _gecmis.Listele();
        Etiket(sohbetler.Count == 0 ? "Saklanan sohbet yok." : $"Yalnızca siz görürsünüz. {SohbetGecmisi.SaklamaGunu} gün konuşulmayan sohbet silinir.");
        foreach (var s in sohbetler)
            _akis.Controls.Add(new SohbetSatiri(s.Baslik, s.Guncelleme.ToString("d MMMM yyyy HH:mm"), () => Surdur(s), () =>
            {
                if (!Mesaj.Sil(this, $"\"{s.Baslik}\" sohbeti silinecek. Geri alınamaz.")) return;
                _gecmis.Sil(s.Id);
                AcikSohbetSilindiyseBirak(s.Id);
                BeginInvoke(Listele); // Tıklanan düğme kendi olayında silinmesin.
            }));
        if (sohbetler.Count > 1)
        {
            var hepsi = new Dugme("Tümünü Sil", DugmeTuru.Tehlike);
            hepsi.Click += (_, _) =>
            {
                if (!Mesaj.Sil(this, $"{sohbetler.Count} sohbetin hepsi silinecek. Geri alınamaz.")) return;
                _gecmis.HepsiniSil();
                AcikSohbetSilindiyseBirak(null);
                BeginInvoke(Listele);
            };
            _akis.Controls.Add(hepsi);
        }
        Yerlestir(sonaIn: false);
    }

    private void AcikSohbetSilindiyseBirak(int? id)
    {
        if (_sohbet is null || (id is { } i && _sohbet.Id != i)) return;
        (_sohbet, _servis, _bos) = (null, null, true);
    }

    private void Surdur(Sohbet sohbet)
    {
        _sohbet = sohbet;
        _servis = null;
        _bos = false;
        BeginInvoke(SohbetiGoster);
    }

    private void ListeModu(bool liste)
    {
        _listede = liste;
        _gecmisDugmesi?.Degistir(liste ? Simgeler.Geri : Simgeler.Gecmis, liste ? "Sohbete dön" : "Geçmiş sohbetler");
        Invalidate(true);
    }

    private void SohbetiGoster()
    {
        ListeModu(false);
        if (_bos || _sohbet is null) { _bos = true; Karsilama(); return; }
        Temizle();
        foreach (var m in _sohbet.Mesajlar) _akis.Controls.Add(new SohbetBalonu(m.Metin, m.Kullanici));
        Yerlestir(sonaIn: true);
        _soru.Focus();
    }

    private async void Gonder(string soru)
    {
        soru = soru.Trim();
        if (soru == "" || _iptal is not null || !YapayZekaBaglantisi.Ayar.Hazir) return;
        if (!YapayZekaBaglantisi.OnayAl(this, _ayarlar, _kullanici)) return;
        // Geçmiş listesi açıkken yazılan soru açık sohbete gider.
        if (_listede) SohbetiGoster();
        // Ayar değiştiyse istemci yeniden kurulur. Saklanan sohbet varsa mesajları yeni istemciye verilir.
        if (_servis is null || _servisAyari != YapayZekaBaglantisi.Ayar)
        {
            _servisAyari = YapayZekaBaglantisi.Ayar;
            _servis = new AsistanServisi(YapayZekaIstemcisi.Olustur(_servisAyari), _depolar, _kullanici);
            if (_sohbet is not null) _servis.Yukle(_sohbet.Mesajlar);
        }
        if (_bos) Temizle(); // İlk soruda örnekler kalkar.
        _bos = false;

        _soru.Text = "";
        var servis = _servis;
        _akis.Controls.Add(new SohbetBalonu(soru, kullanici: true, belirsin: true));
        var yanit = new SohbetBalonu("", kullanici: false, belirsin: true) { Bekliyor = true };
        _akis.Controls.Add(yanit);
        Yerlestir(sonaIn: true);
        var metin = "";
        var iptal = _iptal = new CancellationTokenSource();
        Mesgul(true);
        try
        {
            await foreach (var parca in servis.SorAsync(soru, iptal.Token))
            {
                metin += parca;
                if (yanit.IsDisposed) continue;
                yanit.Bekliyor = false;
                yanit.Metin = metin;
                Yerlestir(sonaIn: true);
            }
            if (metin.Trim() == "") yanit.Metin = "Yanıt alınamadı.";
            // Yanıt akarken "Yeni sohbet" denmişse bu yanıt yeni sohbete yazılmaz.
            else if (servis == _servis) _sohbet = _gecmis.Ekle(_sohbet, soru, metin.Trim());
        }
        catch (Exception hata) when (hata is not OutOfMemoryException)
        {
            if (!IsDisposed && !yanit.IsDisposed)
            {
                if (YapayZekaBaglantisi.HataMetni(hata) is { } m)
                {
                    yanit.Metin = metin == "" ? m : $"{metin}\n\n{m}";
                    yanit.Hata = metin == "";
                }
                else yanit.Metin = metin == "" ? "Durduruldu." : metin;
            }
        }
        finally
        {
            iptal.Dispose();
            if (!yanit.IsDisposed) yanit.Bekliyor = false;
            if (_iptal == iptal) _iptal = null;
            if (!IsDisposed)
            {
                Mesgul(false);
                Yerlestir(sonaIn: !_bos && !_listede);
                if (_acik && ActiveForm == this) _soru.Focus();
            }
        }
    }

    private void Mesgul(bool mesgul)
    {
        _gonder.Degistir(mesgul ? Simgeler.Durdur : Simgeler.Gonder, mesgul ? "Durdur" : "Gönder");
        _soru.Properties.ReadOnly = mesgul;
    }

    private void Etiket(string metin)
    {
        var yazi = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.Vertical, AllowHtmlString = false };
        yazi.Appearance.Font = Tema.KucukYazi;
        yazi.Appearance.ForeColor = Tema.SolukYazi;
        yazi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _akis.Controls.Add(yazi);
    }

    private void Temizle()
    {
        var eskiler = _akis.Controls.Cast<Control>().ToList();
        _akis.Controls.Clear();
        eskiler.ForEach(c => c.Dispose());
        _akis.AutoScrollPosition = Point.Empty;
    }

    /// <summary>Balonları alt alta dizer: soru sağda, yanıt solda. Kaydırma çubuğunun yeri hep ayrılır ki genişlik oynamasın.</summary>
    private void Yerlestir(bool sonaIn)
    {
        const int ic = 14;
        var en = _akis.Width - 2 * ic - SystemInformation.VerticalScrollBarWidth;
        if (en < 100) return;
        _akis.SuspendLayout();
        var y = ic + _akis.AutoScrollPosition.Y;
        foreach (Control c in _akis.Controls)
        {
            if (c is SohbetBalonu b)
            {
                b.Size = b.Olc(b.Kullanici ? en * 85 / 100 : en);
                b.Location = new Point(b.Kullanici ? ic + en - b.Width : ic, y);
            }
            else
            {
                c.Width = en;
                c.Location = new Point(ic, y);
            }
            y += c.Height + 8;
        }
        _akis.AutoScrollMinSize = new Size(0, y - _akis.AutoScrollPosition.Y + 6);
        _akis.ResumeLayout();
        if (sonaIn) _akis.AutoScrollPosition = new Point(0, int.MaxValue / 2);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _iptal?.Cancel();
            _acilis.Dispose();
            _dugme.Dispose();
        }
        base.Dispose(disposing);
    }
}
