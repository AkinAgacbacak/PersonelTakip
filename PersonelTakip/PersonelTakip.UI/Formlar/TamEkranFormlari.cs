using DevExpress.Utils;
using DevExpress.XtraEditors;
using PersonelTakip.Core;

namespace PersonelTakip.UI.Formlar;

/// <summary>
/// Şubedeki ortak bilgisayar için tam ekran. Esc ile kapanınca oturum da kapanır;
/// böylece ekranı kapatan biri yönetici ekranına ulaşamaz.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
public abstract class TamEkranForm : XtraForm
{
    protected LabelControl Baslik { get; } = Yazi(DockStyle.Top, 90, 28);
    protected LabelControl Durum { get; } = Yazi(DockStyle.Bottom, 110, 22);

    protected TamEkranForm(string baslik)
    {
        Text = Baslik.Text = baslik;
        BackColor = Tema.Zemin;
        Baslik.BackColor = Tema.Lacivert;
        Baslik.ForeColor = Color.White;
        Durum.BackColor = Tema.Kart;
        FormBorderStyle = FormBorderStyle.None;
        WindowState = FormWindowState.Maximized;
        TopMost = true;
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };
    }

    protected void Yerlestir(Control icerik)
    {
        icerik.Dock = DockStyle.Fill;
        Controls.Add(icerik);
        Controls.Add(Baslik);
        Controls.Add(Durum);
    }

    private static LabelControl Yazi(DockStyle yer, int yukseklik, float boyut)
    {
        var yazi = new LabelControl { Dock = yer, AutoSizeMode = LabelAutoSizeMode.None, Height = yukseklik };
        yazi.Appearance.Font = new Font("Segoe UI", boyut, FontStyle.Bold);
        yazi.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        yazi.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        yazi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        return yazi;
    }
}

/// <summary>Şubenin 30 saniyede bir değişen QR kodu. Personel kendi bilgisayarının kamerasıyla okutur.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class SubeQrForm : TamEkranForm
{
    private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = 1000 };

    public SubeQrForm(Sube sube) : base($"{sube.Ad} - Giriş/Çıkış QR Kodu")
    {
        var qr = QrGorsel.Kontrol();
        Yerlestir(qr);
        void Guncelle()
        {
            var simdi = DateTimeOffset.Now;
            qr.Text = QrKod.Uret(QrTuru.Sube, sube.Id, sube.QrAnahtar, simdi);
            Durum.Text = $"Yenilenmesine {QrKod.YenilemeSaniye - simdi.ToUnixTimeSeconds() % QrKod.YenilemeSaniye} saniye  |  Kapatmak için Esc";
        }
        _zamanlayici.Tick += (_, _) => Guncelle();
        Guncelle();
        _zamanlayici.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _zamanlayici.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Okuyucu cihaz modu: personel QR kodunu kameraya gösterir, giriş veya çıkış yapılır.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class OkuyucuForm : TamEkranForm
{
    private readonly PdksServisi _pdks;
    private readonly Sube _sube;

    public OkuyucuForm(PdksServisi pdks, Sube sube) : base($"{sube.Ad} - Okuyucu")
    {
        _pdks = pdks;
        _sube = sube;
        Durum.Text = "Kişisel QR kodunuzu kameraya gösterin  |  Kapatmak için Esc";
        var kamera = new QrKamera();
        kamera.Okundu += Isle;
        Yerlestir(kamera);
        Shown += (_, _) => kamera.Baslat();
    }

    public void Isle(string qrMetni)
    {
        try
        {
            var (kayit, tur) = _pdks.KisiselQrIsle(qrMetni, _sube, Environment.MachineName);
            Durum.Text = $"{kayit.Personel.AdSoyad}: {tur.Metin()} {(kayit.Cikis ?? kayit.Giris):HH:mm}";
            Durum.Appearance.ForeColor = Tema.Yesil;
        }
        catch (Exception hata) when (hata is IsKuraliException or Microsoft.Data.SqlClient.SqlException)
        {
            Durum.Text = hata is IsKuraliException ? hata.Message : "Veritabanına ulaşılamadı. Tekrar deneyin.";
            Durum.Appearance.ForeColor = Tema.Kirmizi;
        }
    }
}
