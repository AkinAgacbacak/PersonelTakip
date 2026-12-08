using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Camera;

namespace PersonelTakip.UI.Formlar;

/// <summary>Kamerayı açar, ilk okunan QR metniyle kapanır. Kamera yalnızca bu pencere açıkken çalışır.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class KameraForm : XtraForm
{
    public string? Sonuc { get; private set; }

    public KameraForm()
    {
        Text = "QR Kod Okut";
        ClientSize = new Size(640, 520 + Tasarim.DiyalogBasligi.Yukseklik + Tasarim.DiyalogAlti.Yukseklik);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        var kamera = new QrKamera { Dock = DockStyle.Fill };
        kamera.Okundu += metin =>
        {
            Sonuc = metin;
            DialogResult = DialogResult.OK;
        };
        var iptal = new Tasarim.Dugme("Vazgeç") { DialogResult = DialogResult.Cancel, Width = 96 };
        var alt = new Tasarim.DiyalogAlti();
        alt.Controls.Add(iptal);
        Controls.Add(kamera);
        Controls.Add(alt);
        Controls.Add(new Tasarim.DiyalogBasligi
        {
            Baslik = "QR Kod Okut", Aciklama = "Kodu kameraya gösterin; okununca pencere kendiliğinden kapanır.",
            Simge = Tasarim.Simgeler.Qr, Renk = Tema.AnaRenk
        });
        CancelButton = iptal;
        BackColor = Tema.Kart;
        Shown += (_, _) => kamera.Baslat();
    }
}

/// <summary>Kamera görüntüsünde QR arayan kontrol.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class QrKamera : XtraUserControl
{
    private readonly CameraControl _kamera = new() { Dock = DockStyle.Fill, AutoStartDefaultDevice = false };
    private readonly LabelControl _bilgi = new()
    {
        Dock = DockStyle.Bottom, AutoSizeMode = LabelAutoSizeMode.None, Height = 32, Text = "QR kodu kameraya gösterin."
    };
    private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = 400 };

    public event Action<string>? Okundu;

    public QrKamera()
    {
        _bilgi.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
        Controls.Add(_kamera);
        Controls.Add(_bilgi);
        _zamanlayici.Tick += (_, _) => Tara();
    }

    public void Baslat()
    {
        if (CameraControl.GetDefaultDevice() is not { } cihaz)
        {
            _bilgi.Text = "Kamera bulunamadı.";
            return;
        }
        _kamera.Start(cihaz);
        _zamanlayici.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _zamanlayici.Dispose();
            _kamera.Stop();
        }
        base.Dispose(disposing);
    }

    private void Tara()
    {
        using var goruntu = _kamera.TakeSnapshot();
        if (goruntu is null || QrGorsel.Oku(goruntu) is not { } metin) return;
        _zamanlayici.Stop(); // Aynı kod, işlem sürerken tekrar okunmasın.
        Okundu?.Invoke(metin);
        if (!IsDisposed && FindForm() is { DialogResult: DialogResult.None }) _zamanlayici.Start();
    }
}
