using DevExpress.Utils.Animation;
using DevExpress.Utils.Menu;
using DevExpress.XtraBars.Alerter;
using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.Core.Entegrasyon;
using PersonelTakip.Core.YapayZeka;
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
    private readonly SohbetPenceresi? _sohbet;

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
        var gruplar = Menu(kullanici, depolar, entegrasyon, bildirimler);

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
        // Tablo hücresi, grafik ve kartlardaki bağlantılar başka ekrana buradan geçer.
        foreach (var modul in _moduller)
        {
            modul.EkranBul = EkranBul;
            modul.EkranAc = hedef =>
            {
                yanMenu.Sec(hedef);
                Ac(hedef);
            };
        }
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
        SohbetGecmisi.EskileriSil(tumDepolar.Sohbetler, DateTime.Now);
        _sohbet = new SohbetPenceresi(depolar, kullanici, entegrasyon.Ayarlar, () => _aramaAc());
        _sohbet.Bagla(this);
        yanMenu.Sec(_moduller[0]);
        Ac(_moduller[0]);

        BildirimleriBaslat(tumDepolar, kullanici);
        FormClosed += (_, _) =>
        {
            _bildirimZamani.Dispose();
            _sohbet.Dispose();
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

    /// <summary>
    /// Menü rol adına göre değil yetkiye göre kurulur: her ekran, onu kullanmak için gereken yetkiyle listelenir.
    /// Yeni bir görev rolü eklemek için yalnızca <see cref="YetkiProfili"/> değişir. Boş grup gösterilmez.
    /// </summary>
    private (string Grup, ModulTabani[] Moduller)[] Menu(Kullanici k, Depolar depolar, EntegrasyonServisi entegrasyon, BildirimModulu bildirimler)
    {
        var pdks = entegrasyon.Pdks;
        bool Var(Yetki y) => k.Var(y);
        var ucret = Var(Yetki.BordroGor);
        var ekip = k.Kapsami() != Kapsam.Kendisi;
        var gruplar = new List<(string, List<ModulTabani>)>();
        void Grup(string ad, params (bool Goster, Func<ModulTabani> Yap)[] ekranlar) =>
            gruplar.Add((ad, ekranlar.Where(e => e.Goster).Select(e => e.Yap()).ToList()));

        Grup("Genel",
            (Var(Yetki.RaporGor), () => new OzetModulu(depolar, k.Rol == Rol.Yonetici)),
            (Var(Yetki.RaporGor), () => new GrafikModulu(depolar, ucret)),
            (Var(Yetki.RaporGor), () => bildirimler),
            (Var(Yetki.PuantajGor), () => new YzRaporModulu(depolar, k, entegrasyon.Ayarlar)));
        Grup("Çalışma Takibi",
            (true, () => new PuantajModulu(depolar, pdks, k)),
            (Var(Yetki.PuantajGor) || Var(Yetki.VardiyaAta), () => new VardiyaPlaniModulu(depolar)),
            (true, () => new IzinModulu(depolar, Var(Yetki.IzinOnay))),
            (ekip && (Var(Yetki.IzinOnay) || Var(Yetki.PuantajGor)), () => new TakvimModulu(depolar)),
            (true, () => new MesaiModulu(depolar, Var(Yetki.MesaiOnay))),
            (true, () => new PuantajDetayModulu(depolar)),
            (Var(Yetki.PuantajGor), () => new PuantajOzetModulu(depolar)),
            (ucret, () => new BordroModulu(depolar)));
        Grup("Tanımlar",
            (Var(Yetki.PersonelGor), () => new PersonelModulu(depolar, k)),
            (Var(Yetki.PersonelGor) && ekip, () => new DepartmanModulu(depolar, ucret)),
            (Var(Yetki.SistemYonet), () => new SubeModulu(depolar, pdks, TamEkranAc)),
            (Var(Yetki.SistemYonet), () => new VardiyaModulu(depolar)),
            (Var(Yetki.VardiyaAta), () => new AtamaModulu(depolar)),
            (Var(Yetki.SistemYonet), () => new TatilModulu(depolar)),
            (Var(Yetki.SistemYonet), () => new QrModulu(depolar, pdks, k)));
        Grup("Özlük ve Zimmet",
            (Var(Yetki.OzlukGor), () => new OzlukModulu(depolar)),
            (Var(Yetki.OzlukGor), () => new BelgeModulu(depolar)),
            (Var(Yetki.ZimmetYaz) && k.Kapsami() == Kapsam.Tumu, () => new DemirbasModulu(depolar)),
            (Var(Yetki.ZimmetYaz), () => new ZimmetModulu(depolar, true)));
        Grup("Güvenlik ve Ayarlar",
            (Var(Yetki.PuantajYaz), () => new SupheModulu(depolar)),
            (Var(Yetki.SistemYonet), () => new CihazModulu(depolar)),
            (Var(Yetki.HesapYonet), () => new KullaniciModulu(depolar, k)),
            (Var(Yetki.SistemYonet), () => new AyarModulu(depolar, entegrasyon)),
            (Var(Yetki.SistemYonet), () => new YzAyarModulu(depolar, entegrasyon.Ayarlar)));
        Grup("Benim",
            (!Var(Yetki.RaporGor), () => bildirimler),
            (!Var(Yetki.SistemYonet), () => new QrModulu(depolar, pdks, k)),
            // Ücret yetkisi olmayan herkes (vardiya amiri, departman müdürü dahil) yalnızca kendi bordrosunu görür.
            (!ucret, () => new BordroModulu(depolar, k.Personel)),
            (!Var(Yetki.ZimmetYaz), () => new ZimmetModulu(depolar, false, k.Personel)));
        return gruplar.Where(g => g.Item2.Count > 0).Select(g => (g.Item1, g.Item2.ToArray())).ToArray();
    }

    private T? Modul<T>() where T : ModulTabani => _moduller.OfType<T>().FirstOrDefault();

    /// <summary>Ctrl+K listesi: kullanıcının menüsündeki ekranlar ve Personel ekranı varsa personeller.</summary>
    private List<KomutArama.Oge> AramaOgeleri(Depolar depolar, YanMenu yanMenu)
    {
        var ogeler = _moduller.Distinct()
            .Select(m => new KomutArama.Oge(m.Baslik, "Ekran", m.Simge, () => { yanMenu.Sec(m); Ac(m); }))
            .ToList();
        if (_sohbet is not null) ogeler.Add(new KomutArama.Oge("Asistan", "Sohbet", Simgeler.Sohbet, _sohbet.Ac));
        if (Modul<PersonelModulu>() is { } personelEkrani)
            ogeler.AddRange(depolar.Personeller.HepsiniGetir().Select(p => new KomutArama.Oge(p.AdSoyad, "Personel", Simgeler.Kisiler, () =>
            {
                yanMenu.Sec(personelEkrani);
                Ac(personelEkrani);
                personelEkrani.Odakla(p.Id);
            })));
        return ogeler;
    }

    /// <summary>Ctrl+K her ekranda arama açar. Diğer kısayollar (F5, Ctrl+N, Ctrl+F, F2, Del) ekranın kendisindedir.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.K))
        {
            _aramaAc();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Ekran türüyle (PersonelModulu) veya kayıt türüyle (TamZamanliPersonel → Personel ekranı) arar.</summary>
    private ModulTabani? EkranBul(Type tur) => typeof(ModulTabani).IsAssignableFrom(tur)
        ? _moduller.FirstOrDefault(tur.IsInstanceOfType)
        : _moduller.FirstOrDefault(m => m.KayitTuru is { } k && k.IsAssignableFrom(tur));

    /// <summary>Hangi ekran olduğu önemli değil: hepsi ModulTabani olduğu için aynı şekilde açılır. Geçiş anındadır.</summary>
    private void Ac(ModulTabani modul)
    {
        pnlIcerik.Controls.Clear();
        pnlIcerik.Controls.Add(modul);
        modul.Yenile();
        _ust.Goster(modul.Baslik);
        _sohbet?.Tazele();
        _ust.Okunmamis(_okunmamisSay());
    }
}
