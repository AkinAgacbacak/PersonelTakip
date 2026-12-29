using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>Bildirim kartları. Yönetici alttaki kutudan duyuru gönderir.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class BildirimModulu : ModulTabani
{
    private const int Sayfa = 30;
    private const string Herkes = "Herkes";

    private readonly Kullanici _kullanici;
    private readonly FlowLayoutPanel _kartlar = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Tema.Zemin };
    private readonly LabelControl _bos = new() { Text = "Henüz bildirim yok.", Padding = new Padding(16) };
    private readonly Dugme _dahaFazla;
    private readonly ComboBoxEdit _alici = new() { Dock = DockStyle.Right, Width = 180, Name = "Alıcı" };
    private readonly TextEdit _baslik = new() { Dock = DockStyle.Fill, Name = "Duyuru başlığı" };
    private readonly MemoEdit _metin = new() { Dock = DockStyle.Fill, Name = "Duyuru metni" };
    private int _gosterilen = Sayfa;

    public override string Baslik => "Bildirimler";

    public override string Simge => Simgeler.Zil;

    public BildirimModulu(Depolar depolar, Kullanici kullanici) : base(depolar)
    {
        _kullanici = kullanici;
        UstDugme("Hepsini Okundu Yap", () => Calistir(() => Benimkiler(Depolar, _kullanici).Where(b => !b.Okundu).ToList().ForEach(OkunduYap)));
        _dahaFazla = DugmeYap("Daha Fazla Göster", () => { _gosterilen += Sayfa; Yenile(); });
        Kontrol(_dahaFazla);

        _kartlar.ClientSizeChanged += (_, _) => Boyutla();
        Govde.Controls.Add(_kartlar);
        if (kullanici.Rol == Rol.Yonetici)
        {
            Govde.Controls.Add(DuyuruKutusu());
            // Duyuru metnine sağ tıkla: yazım düzeltme, ton, kısaltma, çeviri.
            YapayZekaBaglantisi.MetinAraclariEkle(_metin);
        }
    }

    /// <summary>Yönetici ve İK kuruma (alıcısız) yazılanları, diğerleri kendilerine yazılanları görür. İK kendisine yazılanları da görür.</summary>
    public static List<Bildirim> Benimkiler(Depolar depolar, Kullanici kullanici) => depolar.Bildirimler.HepsiniGetir()
        .Where(b => b.Alici is null ? kullanici.GenelBildirimAlir() : b.Alici.Id == kullanici.Personel?.Id).ToList();

    public override void Yenile()
    {
        var hepsi = Benimkiler(Depolar, _kullanici).OrderByDescending(b => b.Zaman).ThenByDescending(b => b.Id).ToList();
        _kartlar.SuspendLayout();
        var eskiler = _kartlar.Controls.OfType<BildirimKarti>().ToList();
        _kartlar.Controls.Clear();
        eskiler.ForEach(k => k.Dispose());
        if (hepsi.Count == 0) _kartlar.Controls.Add(_bos);
        foreach (var b in hepsi.Take(_gosterilen)) _kartlar.Controls.Add(new BildirimKarti(b, () => Ac(b)));
        _kartlar.ResumeLayout();
        Boyutla();
        _dahaFazla.Visible = hepsi.Count > _gosterilen;

        var secili = _alici.EditValue;
        _alici.Properties.Items.Clear();
        _alici.Properties.Items.Add(Herkes);
        _alici.Properties.Items.AddRange(Depolar.Subeler.HepsiniGetir().ToArray());
        _alici.SelectedIndex = Math.Max(0, _alici.Properties.Items.Cast<object>().ToList().FindIndex(o => o.ToString() == secili?.ToString()));
    }

    /// <summary>Bildirim türünün simgesi ve rengi. Liste ve açılan kutu aynı görünür.</summary>
    private static (string Simge, Color Renk) Gorunum(BildirimTuru tur) => tur switch
    {
        BildirimTuru.Duyuru => (Simgeler.Duyuru, Tema.AnaRenk),
        BildirimTuru.Hatirlatici => (Simgeler.Saat, Tema.Uyari),
        BildirimTuru.Suphe => (Simgeler.Uyari, Tema.Tehlike),
        BildirimTuru.GirisCikis => (Simgeler.Giris, Tema.Basari),
        _ => (Simgeler.Ayar, Tema.Notr)
    };

    /// <summary>Bildirimin gideceği ekranı bulur. Ekran bu kullanıcının menüsünde yoksa null döner.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Func<Bildirim, BildirimDetayi, ModulTabani?>? EkranBul { get; set; }

    /// <summary>Ana pencere ekranı açar ve kaydı seçer.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Action<ModulTabani, int?>? EkranaGit { get; set; }

    private void Ac(Bildirim b)
    {
        var (simge, renk) = Gorunum(b.Tur);
        var detay = BildirimDetayi.Bul(b, Depolar, DateTime.Today);
        var hedef = EkranBul?.Invoke(b, detay);
        if (!b.Okundu) Calistir(() => OkunduYap(b));
        using var pencere = new BildirimPenceresi(b, detay, simge, renk, hedef?.Baslik);
        if (pencere.ShowDialog(this) == DialogResult.Yes && hedef is not null) EkranaGit?.Invoke(hedef, detay.KaynakId);
    }

    private void OkunduYap(Bildirim b)
    {
        b.Okundu = true;
        Depolar.Bildirimler.Guncelle(b);
    }

    /// <summary>Kartlar, genişliğe göre iki veya daha çok kolona eşit yayılır.</summary>
    private void Boyutla()
    {
        var kolon = Math.Max(1, _kartlar.ClientSize.Width / 300);
        var en = (_kartlar.ClientSize.Width - SystemInformation.VerticalScrollBarWidth) / kolon;
        foreach (var k in _kartlar.Controls.OfType<BildirimKarti>()) k.Width = en;
    }

    private Kart DuyuruKutusu()
    {
        _alici.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _baslik.Properties.MaxLength = 100;
        _baslik.Properties.NullValuePrompt = "Başlık";
        _metin.Properties.MaxLength = 500;
        _metin.Properties.NullValuePrompt = "Duyuru metnini yazın...";

        var ust = new Panel { Dock = DockStyle.Top, Height = 38, BackColor = Tema.Kart };
        ust.Controls.Add(_baslik);
        ust.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8, BackColor = Tema.Kart });
        ust.Controls.Add(_alici);
        var gonder = DugmeYap("Gönder", () => Calistir(Gonder), DugmeTuru.Ana);
        var alt = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, FlowDirection = FlowDirection.RightToLeft, BackColor = Tema.Kart };
        alt.Controls.Add(gonder);

        var kart = new Kart("Yeni Duyuru") { Dock = DockStyle.Bottom, Height = 240 };
        kart.Controls.Add(_metin);
        kart.Controls.Add(ust);
        kart.Controls.Add(alt);
        return kart;
    }

    private void Gonder()
    {
        var sayi = new BildirimServisi(Depolar).DuyuruGonder(_baslik.Text, _metin.Text, _alici.EditValue as Sube);
        _baslik.Text = _metin.Text = "";
        Mesaj.Basari(this, "Duyuru gönderildi", $"Duyuru {sayi} kişiye ulaştı.");
    }

    /// <summary>Tıklayınca veya Enter ile açılan bildirim.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    private sealed class BildirimKarti : Kart
    {
        private static readonly Font BaslikYazisi = Tema.Font(9.75F, FontStyle.Bold);
        private static readonly Font MetinYazisi = Tema.Font(9F);

        private readonly Bildirim _b;
        private readonly Action _ac;

        public BildirimKarti(Bildirim b, Action ac) : base(canli: true)
        {
            _b = b;
            _ac = ac;
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            Height = 132;
            Margin = Padding.Empty;
            Cursor = Cursors.Hand;
            AccessibleName = $"{b.Baslik}. {b.Metin}. {Once(b.Zaman)}{(b.Okundu ? "" : ". Okunmadı")}";
        }

        protected override void Icerik(Graphics g)
        {
            var (simge, renk) = Gorunum(_b.Tur);
            var kutu = new Rectangle(24, 24, 34, 34);
            Cizim.Doldur(g, kutu, 8, Cizim.Pastel(renk));
            Cizim.Simge(g, simge, 12F, kutu, renk);
            Cizim.Yazi(g, _b.Baslik, BaslikYazisi, new Rectangle(68, 22, Width - 108, 20), Tema.Yazi, Cizim.Sol);
            Cizim.Yazi(g, _b.Metin, MetinYazisi, new Rectangle(68, 44, Width - 92, 36), Tema.SolukYazi,
                TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            Cizim.Yazi(g, Once(_b.Zaman), MetinYazisi, new Rectangle(68, 88, Width - 92, 18), Tema.SolukYazi, Cizim.Sol);
            if (!_b.Okundu) Cizim.Daire(g, new RectangleF(Width - 34, 26, 10, 10), Tema.AnaRenk);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(ClientRectangle, -12, -12));
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            _ac();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode is Keys.Enter or Keys.Space) _ac();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        private static string Once(DateTime zaman) => (DateTime.Now - zaman) switch
        {
            { TotalMinutes: < 1 } => "Şimdi",
            { TotalHours: < 1 } s => $"{(int)s.TotalMinutes} dakika önce",
            { TotalDays: < 1 } s => $"{(int)s.TotalHours} saat önce",
            _ => zaman.ToString("dd.MM.yyyy HH:mm")
        };
    }
}
