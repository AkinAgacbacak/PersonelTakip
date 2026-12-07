using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using DevExpress.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraPrinting;
using DevExpress.XtraPrinting.BarCode;
using DevExpress.XtraReports.UI;
using PersonelTakip.Core;
using ZXing;

namespace PersonelTakip.UI;

/// <summary>QR kod çizme ve okuma. Çizimi DevExpress, okumayı ZXing yapar (DevExpress'te QR okuyucu yok).</summary>
static class QrGorsel
{
    private static readonly BarcodeReaderGeneric Okuyucu = new()
    {
        Options = { PossibleFormats = [BarcodeFormat.QR_CODE], TryHarder = true }
    };

    public static BarCodeControl Kontrol() => new()
    {
        Symbology = Sembol(), AutoModule = true, ShowText = false, Dock = DockStyle.Fill,
        HorizontalAlignment = DevExpress.Utils.HorzAlignment.Center, BackColor = Color.White, ForeColor = Color.Black,
        BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, Padding = new Padding(16)
    };

    public static QRCodeGenerator Sembol() => new()
    {
        CompactionMode = QRCodeCompactionMode.Byte, ErrorCorrectionLevel = QRCodeErrorCorrectionLevel.M, Version = QRCodeVersion.AutoVersion
    };

    /// <summary>Görüntüdeki QR metnini döndürür, bulamazsa null.</summary>
    public static string? Oku(Bitmap goruntu)
    {
        var alan = new Rectangle(0, 0, goruntu.Width, goruntu.Height);
        var veri = goruntu.LockBits(alan, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] pikseller;
        try
        {
            pikseller = new byte[veri.Stride * veri.Height];
            Marshal.Copy(veri.Scan0, pikseller, 0, pikseller.Length);
        }
        finally
        {
            goruntu.UnlockBits(veri);
        }
        return Okuyucu.Decode(new RGBLuminanceSource(pikseller, alan.Width, alan.Height, RGBLuminanceSource.BitmapFormat.BGRA32))?.Text;
    }
}

/// <summary>Yazdırılabilir sabit QR kartı.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class PersonelKarti : XtraReport
{
    public PersonelKarti(Personel p)
    {
        PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4;
        var govde = new DetailBand { HeightF = 320 };
        Bands.Add(govde);
        var kart = new XRPanel { BoundsF = new RectangleF(0, 0, 400, 240), Borders = BorderSide.All };
        kart.Controls.Add(new XRBarCode
        {
            Text = QrKod.Uret(QrTuru.Kart, p.Id, p.QrAnahtar, DateTimeOffset.Now), Symbology = QrGorsel.Sembol(),
            AutoModule = true, ShowText = false, BoundsF = new RectangleF(15, 20, 190, 190), Borders = BorderSide.None
        });
        kart.Controls.Add(new XRLabel
        {
            Text = $"{p.AdSoyad}\n{p.Departman?.Ad}\n{p.Sube?.Ad}", Multiline = true, Borders = BorderSide.None,
            Font = new DXFont("Segoe UI", 13, DXFontStyle.Bold), BoundsF = new RectangleF(215, 40, 175, 130)
        });
        govde.Controls.Add(kart);
    }
}
