using System.Security.Cryptography;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraReports.UI;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>Telefon görünümlü giriş ekranı: giriş ve çıkış düğmeleri, şube haritası, 30 saniyede bir değişen kişisel QR kodu.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class QrModulu : ModulTabani
{
    private readonly Kullanici _kullanici;
    private readonly LookUpEdit _personel = new() { Width = 200, Name = "Personel" };
    private readonly BarCodeControl _qr = QrGorsel.Kontrol();
    private readonly Harita _harita = new() { Dock = DockStyle.Top, Height = 150 };
    private readonly LabelControl _bilgi = new()
    {
        Dock = DockStyle.Bottom, AutoSizeMode = LabelAutoSizeMode.None, Height = 44, BackColor = Tema.Kart
    };
    private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = 1000 };
    private Personel? _kendim;

    public override string Baslik => "Mobil Giriş ve QR";

    public override string Simge => Simgeler.Qr;

    public QrModulu(Depolar depolar, PdksServisi pdks, Kullanici kullanici) : base(depolar)
    {
        _kullanici = kullanici;
        _bilgi.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;

        var telefon = new Telefon();
        telefon.Controls.Add(_qr);
        telefon.Controls.Add(_bilgi);
        telefon.Controls.Add(_harita);
        if (kullanici.Personel is not null)
        {
            var islem = new KendiIslemi(depolar, pdks, kullanici);
            var dugmeler = Grafik.Izgara(2, 1);
            dugmeler.Dock = DockStyle.Top;
            dugmeler.Height = 52;
            dugmeler.BackColor = Tema.Kart;
            dugmeler.Controls.Add(Islem("Giriş Yap", IslemTuru.Giris, DugmeTuru.Mavi));
            dugmeler.Controls.Add(Islem("Çıkış Yap", IslemTuru.Cikis, DugmeTuru.Tehlike));
            telefon.Controls.Add(dugmeler);

            Dugme Islem(string metin, IslemTuru tur, DugmeTuru gorunum)
            {
                var dugme = DugmeYap(metin, () => CalistirAsync(() => islem.Yap(tur, IslemYontemi.KonumSecimi, _kendim?.Sube)), gorunum);
                dugme.Dock = DockStyle.Fill;
                return dugme;
            }
        }
        Govde.Controls.Add(telefon);
        Govde.Resize += (_, _) => telefon.Bounds = new Rectangle((Govde.Width - 340) / 2, 4, 340, Math.Min(660, Govde.Height - 8));

        // Başkasının QR kodunu yalnızca yönetici gösterebilir.
        if (kullanici.Rol == Rol.Yonetici)
        {
            _personel.Properties.DisplayMember = nameof(Personel.AdSoyad);
            _personel.Properties.ValueMember = nameof(Personel.Id);
            _personel.Properties.NullText = "Personel seçin";
            _personel.Properties.Columns.Add(new LookUpColumnInfo(nameof(Personel.AdSoyad), "Personel"));
            _personel.EditValueChanged += (_, _) => Goster();
            Kontrol(_personel);
            UstDugme("Kart Yazdır", () => SecilenIle(p =>
            {
                using var kart = new PersonelKarti(p);
                using var arac = new ReportPrintTool(kart);
                arac.ShowRibbonPreviewDialog();
            }), DugmeTuru.Ana);
            UstDugme("Anahtarı Yenile", () => SecilenIle(p =>
            {
                if (!Mesaj.Onay(this, $"{p.AdSoyad} için basılmış QR kartlar geçersiz olacak. Devam edilsin mi?")) return;
                p.QrAnahtar = RandomNumberGenerator.GetBytes(20);
                Calistir(() => Depolar.Personeller.Guncelle(p));
            }));
        }
        _zamanlayici.Tick += (_, _) => Ciz();
    }

    public override void Yenile()
    {
        var personeller = Depolar.Personeller.HepsiniGetir();
        _personel.Properties.DataSource = personeller;
        _kendim = personeller.FirstOrDefault(p => p.Id == _kullanici.Personel?.Id);
        Goster();
    }

    // Menüden başka ekrana geçilince yenileme de durur.
    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        _zamanlayici.Enabled = Parent is not null;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _zamanlayici.Dispose();
    }

    private Personel? Secilen => _kendim ?? _personel.GetSelectedDataRow() as Personel;

    private void SecilenIle(Action<Personel> islem)
    {
        if (Secilen is { } p) islem(p);
        else Mesaj.Uyar(this, "Önce personel seçin.");
    }

    private void Goster()
    {
        _harita.Visible = Secilen is not null;
        if (Secilen is { } p) _harita.Goster(Depolar.Subeler.HepsiniGetir().FirstOrDefault(s => s.Id == p.Sube?.Id));
        Ciz();
    }

    private void Ciz()
    {
        _qr.Visible = Secilen is not null;
        if (Secilen is not { } p)
        {
            _bilgi.Text = "QR kodu görmek için personel seçin.";
            return;
        }
        var simdi = DateTimeOffset.Now;
        _qr.Text = QrKod.Uret(QrTuru.Kisisel, p.Id, p.QrAnahtar, simdi);
        _bilgi.Text = $"{p.AdSoyad}\n{QrKod.YenilemeSaniye - simdi.ToUnixTimeSeconds() % QrKod.YenilemeSaniye} saniye sonra yenilenir";
    }

    /// <summary>Koyu çerçeveli telefon gövdesi.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    private sealed class Telefon : Kart
    {
        private static readonly Font BaslikYazisi = Tema.Font(14F, FontStyle.Bold);
        private static readonly Font SaatYazisi = Tema.Font(8.5F, FontStyle.Bold);

        public Telefon() => Padding = new Padding(28, 86, 28, 30);

        protected override void Icerik(Graphics g)
        {
            var govde = new RectangleF(8, 8, Width - 17, Height - 17);
            g.Clear(Tema.Zemin);
            Cizim.Golge(g, govde, 38, 6, 2, 5);
            Cizim.Doldur(g, govde, 38, Tema.Lacivert);
            Cizim.Doldur(g, RectangleF.Inflate(govde, -8, -8), 30, Tema.Kart);
            Cizim.Doldur(g, new RectangleF(Width / 2F - 45, 22, 90, 18), 9, Tema.Lacivert);
            Cizim.Yazi(g, DateTime.Now.ToString("HH:mm"), SaatYazisi, new Rectangle(36, 22, 60, 18), Tema.Yazi, Cizim.Sol);
            Cizim.Yazi(g, "Giriş Yap", BaslikYazisi, new Rectangle(0, 48, Width, 32), Tema.Yazi);
        }
    }
}
