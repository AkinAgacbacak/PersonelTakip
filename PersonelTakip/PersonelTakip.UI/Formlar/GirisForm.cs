using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Formlar;

/// <summary>Açılış ekranı. Hiç yönetici yoksa ilk yöneticiyi oluşturur.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class GirisForm : DuzenlemeFormu
{
    private readonly KullaniciServisi _servis;
    private readonly TextEdit _ad;
    private readonly TextEdit _sifre;
    private readonly TextEdit? _tekrar;

    public Kullanici? Sonuc { get; private set; }

    public GirisForm(Depolar depolar) : this(depolar, new KullaniciServisi(depolar.Kullanicilar)) { }

    private GirisForm(Depolar depolar, KullaniciServisi servis)
        : base(servis.IlkKurulumGerekli ? "Personel Takip - İlk Yöneticiyi Oluştur" : "Personel Takip - Giriş", 240,
            servis.IlkKurulumGerekli ? "Oluştur" : "Giriş Yap", "Kapat")
    {
        BasligiGizle(); // Giriş ekranının kendi lacivert bandı var.
        _servis = servis;
        StartPosition = FormStartPosition.CenterScreen;

        Controls.Add(new GirisBandi(servis.IlkKurulumGerekli ? "İlk yöneticiyi oluşturun" : "Hesabınızla giriş yapın"));

        _ad = Alan("Kullanıcı adı", new TextEdit());
        _ad.Properties.MaxLength = 50;
        _sifre = Alan("Şifre", SifreAlani());
        if (servis.IlkKurulumGerekli) _tekrar = Alan("Şifre tekrar", SifreAlani());

#if DEBUG
        OrnekGirisleriEkle(depolar);
#endif
    }

    protected override void SonucuOlustur()
    {
        if (_tekrar is null)
        {
            Sonuc = _servis.GirisYap(_ad.Text, _sifre.Text);
            return;
        }
        SifreForm.AyniMi(_sifre.Text, _tekrar.Text);
        var yonetici = new Kullanici(_ad.Text, Rol.Yonetici);
        _servis.Ekle(yonetici, _sifre.Text);
        Sonuc = yonetici;
    }

#if DEBUG
    /// <summary>
    /// Geliştirme kolaylığı: şifresiz giriş. Release derlemesinde bu kod yoktur.
    /// Örnek oturum veritabanına hesap yazmaz, bu yüzden geride bilinen bir şifre kalmaz.
    /// </summary>
    private void OrnekGirisleriEkle(Depolar depolar)
    {
        var yonetici = new Dugme("Örnek Yönetici");
        yonetici.Click += (_, _) => Gir(new Kullanici("Örnek Yönetici", Rol.Yonetici));

        var personel = new Dugme("Örnek Personel");
        personel.Click += (_, _) =>
        {
            if (depolar.Personeller.HepsiniGetir().Count == 0)
            {
                if (!Mesaj.Onay(this, "Henüz personel yok. Örnek veri yüklensin mi?")) return;
                OrnekVeri.Yukle(depolar, uretici: new OrnekBelgeler());
            }
            var ilk = depolar.Personeller.HepsiniGetir()[0];
            Gir(new Kullanici(ilk.AdSoyad, Rol.Personel, ilk));
        };
        AltSatir("Örnek giriş (şifresiz, yalnızca Debug)", yonetici, personel);
    }

    private void Gir(Kullanici kullanici)
    {
        Sonuc = kullanici;
        DialogResult = DialogResult.OK;
    }
#endif
}

/// <summary>Giriş penceresinin üstündeki lacivert bant.</summary>
[System.ComponentModel.DesignerCategory("Code")]
class GirisBandi : XtraUserControl
{
    public const int Yukseklik = 96;

    private static readonly Font Buyuk = Tema.Font(16F, FontStyle.Bold);
    private static readonly Font Kucuk = Tema.Font(9.75F);

    private readonly string _altYazi;

    public GirisBandi(string altYazi)
    {
        _altYazi = altYazi;
        Dock = DockStyle.Top;
        Height = Yukseklik;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Tema.Lacivert);
        var kutu = new Rectangle(24, 24, 48, 48);
        Cizim.Doldur(g, kutu, 12, Tema.Yesil);
        Cizim.Simge(g, Simgeler.Kisiler, 18F, kutu, Color.White);
        Cizim.Yazi(g, "Personel Takip", Buyuk, new Rectangle(88, 20, Width - 100, 32), Color.White, Cizim.Sol);
        Cizim.Yazi(g, _altYazi, Kucuk, new Rectangle(88, 52, Width - 100, 22), Tema.MenuYazi, Cizim.Sol);
    }
}
