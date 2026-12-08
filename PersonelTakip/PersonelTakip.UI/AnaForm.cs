using DevExpress.Utils.Animation;
using DevExpress.Utils.Menu;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.Core.Entegrasyon;
using PersonelTakip.UI.Formlar;
using PersonelTakip.UI.Moduller;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI;

public partial class AnaForm : XtraForm
{
    private readonly List<ModulTabani> _moduller = [];
    private readonly System.Windows.Forms.Timer _bildirimZamani = new() { Interval = 20_000 };
    private readonly UstCubuk _ust = null!;
    private readonly Func<int> _okunmamisSay = () => 0;
    private readonly Action _aramaAc = () => { };

    // Visual Studio tasarımcısı parametresiz kurucuya ihtiyaç duyar.
    public AnaForm()
    {
        InitializeComponent();
    }

    /// <summary>Kullanıcı pencereyi kapatmadı, oturumu kapattı: giriş ekranına dönülür.</summary>
    public bool OturumKapatildi { get; private set; }

    public AnaForm(Depolar tumDepolar, EntegrasyonServisi entegrasyon, Kullanici kullanici) : this()
    {
        var depolar = tumDepolar.Yetkili(kullanici);
        var pdks = entegrasyon.Pdks;
        Text = $"Personel Takip - {kullanici.KullaniciAdi} ({kullanici.Rol.Metin()})";
        BackColor = pnlIcerik.BackColor = Tema.Zemin;

        var bildirimler = new BildirimModulu(depolar, kullanici);
        (string Grup, ModulTabani[] Moduller)[] gruplar = kullanici.Rol switch
        {
            Rol.Yonetici =>
            [
                ("Genel", [new OzetModulu(depolar), new GrafikModulu(depolar), bildirimler]),
                ("Çalışma Takibi",
                [
                    new PuantajModulu(depolar, pdks, kullanici), new VardiyaPlaniModulu(depolar), new IzinModulu(depolar, true),
                    new TakvimModulu(depolar), new MesaiModulu(depolar, true), new PuantajDetayModulu(depolar),
                    new PuantajOzetModulu(depolar), new BordroModulu(depolar)
                ]),
                ("Tanımlar",
                [
                    new PersonelModulu(depolar), new DepartmanModulu(depolar), new SubeModulu(depolar, pdks, TamEkranAc),
                    new VardiyaModulu(depolar), new AtamaModulu(depolar), new TatilModulu(depolar),
                    new QrModulu(depolar, pdks, kullanici)
                ]),
                ("Özlük ve Zimmet",
                [
                    new OzlukModulu(depolar), new BelgeModulu(depolar), new DemirbasModulu(depolar), new ZimmetModulu(depolar, true)
                ]),
                ("Güvenlik ve Ayarlar",
                [
                    new SupheModulu(depolar), new CihazModulu(depolar), new KullaniciModulu(depolar, kullanici),
                    new AyarModulu(depolar, entegrasyon)
                ])
            ],
            Rol.SubeYetkilisi =>
            [
                ("Çalışma Takibi",
                [
                    new PuantajModulu(depolar, pdks, kullanici), new VardiyaPlaniModulu(depolar), new IzinModulu(depolar, true),
                    new TakvimModulu(depolar), new MesaiModulu(depolar, true), new PuantajDetayModulu(depolar),
                    new PuantajOzetModulu(depolar), new AtamaModulu(depolar), new SupheModulu(depolar)
                ]),
                ("Benim", [bildirimler, new QrModulu(depolar, pdks, kullanici), new ZimmetModulu(depolar, false, kullanici.Personel)])
            ],
            _ =>
            [
                ("Benim",
                [
                    new PuantajModulu(depolar, pdks, kullanici), new QrModulu(depolar, pdks, kullanici),
                    new PuantajDetayModulu(depolar), new MesaiModulu(depolar, false), new IzinModulu(depolar, false),
                    new BordroModulu(depolar), new ZimmetModulu(depolar, false, kullanici.Personel), bildirimler
                ])
            ]
        };

        _ust = new UstCubuk(kullanici.KullaniciAdi, kullanici.Rol.Metin(), KullaniciMenusu(depolar, kullanici));
        Controls.Add(_ust);
        pnlSol.SendToBack(); // Menü tam boy, üst çubuk menünün sağında kalır.
        _okunmamisSay = () => BildirimModulu.Benimkiler(tumDepolar, kullanici).Count(b => !b.Okundu);

        var yanMenu = new YanMenu(menu, pnlSol);
        foreach (var (ad, moduller) in gruplar)
        {
            yanMenu.GrupEkle(ad, moduller);
            _moduller.AddRange(moduller);
        }
        foreach (var modul in _moduller) modul.Dock = DockStyle.Fill;

        menu.ElementClick += (_, e) => { if (e.Element.Tag is ModulTabani modul) Ac(modul); };
        _ust.MenuTiklandi += yanMenu.Daralt;
        _aramaAc = () => new KomutArama(AramaOgeleri(depolar, yanMenu)).Goster(this);
        _ust.AramaTiklandi += _aramaAc;
        bildirimler.EkranBul = (b, detay) => detay.Kaynak switch
        {
            BildirimKaynagi.GirisCikis when b.Tur == BildirimTuru.Suphe => (ModulTabani?)Modul<SupheModulu>() ?? Modul<PuantajModulu>(),
            BildirimKaynagi.GirisCikis or BildirimKaynagi.Puantaj => Modul<PuantajModulu>(),
            BildirimKaynagi.Belge => Modul<BelgeModulu>(),
            BildirimKaynagi.Entegrasyon => Modul<AyarModulu>(),
            _ => null
        };
        bildirimler.EkranaGit = (modul, kayitId) =>
        {
            yanMenu.Sec(modul);
            Ac(modul);
            if (kayitId is { } id) modul.Odakla(id);
        };
        _ust.ZilTiklandi += () =>
        {
            yanMenu.Sec(bildirimler);
            Ac(bildirimler);
        };
        yanMenu.Sec(_moduller[0]);
        Ac(_moduller[0]);

        BildirimleriBaslat(tumDepolar, kullanici);
        FormClosed += (_, _) =>
        {
            _bildirimZamani.Dispose();
            yanMenu.Dispose();
            _moduller.ForEach(m => m.Dispose());
        };
    }

    private DXPopupMenu KullaniciMenusu(Depolar depolar, Kullanici kullanici)
    {
        var secenekler = new DXPopupMenu();
        if (kullanici.Id != 0) // Örnek oturumun veritabanında hesabı yoktur.
            secenekler.Items.Add(new DXMenuItem("Şifre Değiştir", (_, _) =>
            {
                using var form = new SifreForm(new KullaniciServisi(depolar.Kullanicilar), kullanici, eskiSor: true);
                form.ShowDialog(this);
            }));
        var siki = new DXMenuCheckItem("Sıkı Tablo", Tema.SikiTablo);
        siki.CheckedChanged += (_, _) => Tema.SikiTabloYap(siki.Checked);
        secenekler.Items.Add(siki);
        secenekler.Items.Add(new DXMenuItem("Oturumu Kapat", (_, _) => OturumuKapat()) { BeginGroup = true });
        return secenekler;
    }

    private void OturumuKapat()
    {
        OturumKapatildi = true;
        Close();
    }

    /// <summary>Ortak bilgisayar ekranı açıkken ana pencere gizlenir, kapanınca oturum da kapanır.</summary>
    private void TamEkranAc(Func<Form> olustur)
    {
        Hide();
        using (var form = olustur()) form.ShowDialog();
        OturumuKapat();
    }

    private void BildirimleriBaslat(Depolar tumDepolar, Kullanici kullanici)
    {
        var uyari = new AlertControl { AutoFormDelay = 6000 };
        var servis = new BildirimServisi(tumDepolar);
        var ozluk = new OzlukServisi(tumDepolar);
        var sonId = BildirimModulu.Benimkiler(tumDepolar, kullanici).Select(b => b.Id).DefaultIfEmpty().Max();
        _bildirimZamani.Tick += (_, _) =>
        {
            try
            {
                servis.HatirlaticilariOlustur(DateTime.Now);
                ozluk.BelgeUyarilariniOlustur(DateTime.Today);
                _ust.Okunmamis(_okunmamisSay());
                var yeniler = BildirimModulu.Benimkiler(tumDepolar, kullanici).Where(b => b.Id > sonId).OrderBy(b => b.Id).ToList();
                if (yeniler.Count == 0) return;
                sonId = yeniler[^1].Id;
                if (!Visible) return; // Okuyucu modunda yönetici bildirimi ortak ekranda görünmesin.
                foreach (var b in yeniler.TakeLast(3)) uyari.Show(this, b.Baslik, b.Metin);
            }
            catch (Microsoft.Data.SqlClient.SqlException)
            {
                // Veritabanına kısa süre ulaşılamazsa sonraki turda yeniden denenir.
            }
        };
        _bildirimZamani.Start();
    }

    private T? Modul<T>() where T : ModulTabani => _moduller.OfType<T>().FirstOrDefault();

    /// <summary>Ctrl+K listesi: kullanıcının menüsündeki ekranlar ve Personel ekranı varsa personeller.</summary>
    private List<KomutArama.Oge> AramaOgeleri(Depolar depolar, YanMenu yanMenu)
    {
        var ogeler = _moduller.Distinct()
            .Select(m => new KomutArama.Oge(m.Baslik, "Ekran", m.Simge, () => { yanMenu.Sec(m); Ac(m); }))
            .ToList();
        if (Modul<PersonelModulu>() is { } personelEkrani)
            ogeler.AddRange(depolar.Personeller.HepsiniGetir().Select(p => new KomutArama.Oge(p.AdSoyad, "Personel", Simgeler.Kisiler, () =>
            {
                yanMenu.Sec(personelEkrani);
                Ac(personelEkrani);
                personelEkrani.Odakla(p.Id);
            })));
        return ogeler;
    }

    /// <summary>Ctrl+K her ekranda arama açar; diğer kısayollar açık ekrana gider (Ctrl+N, Ctrl+F, F2, Del).</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.K))
        {
            _aramaAc();
            return true;
        }
        if (pnlIcerik.Controls.Count > 0 && pnlIcerik.Controls[0] is ModulTabani modul && modul.Kisayol(keyData)) return true;
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Hangi ekran olduğu önemli değil: hepsi ModulTabani olduğu için aynı şekilde açılır. Geçiş anındadır.</summary>
    private void Ac(ModulTabani modul)
    {
        pnlIcerik.Controls.Clear();
        pnlIcerik.Controls.Add(modul);
        modul.Yenile();
        _ust.Goster(modul.Baslik);
        _ust.Okunmamis(_okunmamisSay());
    }
}
