using DevExpress.Drawing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using PersonelTakip.Core;
using PersonelTakip.UI.Formlar;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI;

/// <summary>Personele elden verilen giriş bilgisi kartı (A5). Geçici şifre yalnızca bu kartta yazılıdır.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class HesapKarti : XtraReport
{
    private const float En = 460;

    public HesapKarti(Kullanici kullanici, string geciciSifre, DateTime tarih)
    {
        PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A5;
        Margins = new DXMargins(50, 50, 50, 50);
        var govde = new DetailBand { HeightF = 0 };
        Bands.Add(govde);
        float y = 0;
        void Yaz(string metin, float punto, DXFontStyle stil = DXFontStyle.Regular, float yukseklik = 24, TextAlignment hiza = TextAlignment.MiddleLeft)
        {
            govde.Controls.Add(new XRLabel
            {
                Text = metin, Font = new DXFont("Segoe UI", punto, stil), BoundsF = new RectangleF(0, y, En, yukseklik),
                TextAlignment = hiza, WordWrap = true, Multiline = true
            });
            y += yukseklik;
        }

        Yaz("PERSONEL TAKİP · GİRİŞ BİLGİLERİ", 14, DXFontStyle.Bold, 30);
        Yaz($"{kullanici.Personel?.AdSoyad ?? kullanici.KullaniciAdi} · {kullanici.Rol.Metin()} · {tarih:dd.MM.yyyy}", 10);
        y += 12;
        var kutu = new XRPanel { BoundsF = new RectangleF(0, y, En, 86), Borders = BorderSide.All, BorderColor = Color.Gray, BackColor = Color.FromArgb(245, 247, 250) };
        kutu.Controls.Add(new XRLabel { Text = "Kullanıcı adı", Font = new DXFont("Segoe UI", 9), BoundsF = new RectangleF(14, 10, 130, 30), TextAlignment = TextAlignment.MiddleLeft });
        kutu.Controls.Add(new XRLabel { Text = kullanici.KullaniciAdi, Font = new DXFont("Consolas", 15, DXFontStyle.Bold), BoundsF = new RectangleF(150, 10, En - 170, 30), TextAlignment = TextAlignment.MiddleLeft });
        kutu.Controls.Add(new XRLabel { Text = "Geçici şifre", Font = new DXFont("Segoe UI", 9), BoundsF = new RectangleF(14, 46, 130, 30), TextAlignment = TextAlignment.MiddleLeft });
        kutu.Controls.Add(new XRLabel { Text = geciciSifre, Font = new DXFont("Consolas", 15, DXFontStyle.Bold), BoundsF = new RectangleF(150, 46, En - 170, 30), TextAlignment = TextAlignment.MiddleLeft });
        govde.Controls.Add(kutu);
        y += 104;

        Yaz("İlk giriş", 10.5F, DXFontStyle.Bold);
        Yaz("1. Personel Takip uygulamasını açın.\r\n2. Yukarıdaki kullanıcı adı ve geçici şifreyle giriş yapın.\r\n"
            + $"3. Açılan pencerede en az {Kullanici.EnAzSifreUzunlugu} karakterlik kendi şifrenizi belirleyin.\r\n"
            + "4. Bu kartı imha edin; şifrenizi kimseyle paylaşmayın.", 10, yukseklik: 88);
        y += 8;
        Yaz("Şifrenizi unutursanız insan kaynaklarından yeni geçici şifre isteyin. Geçici şifre yalnızca ilk girişte geçerlidir.",
            8.5F, DXFontStyle.Italic, 36);
        govde.HeightF = y;
    }

    /// <summary>Hesap açıldıktan veya şifre sıfırlandıktan sonra bilgileri gösterir; kart buradan yazdırılır.</summary>
    public static void Goster(IWin32Window sahip, Kullanici kullanici, string geciciSifre, IEnumerable<string>? notlar = null)
    {
        var metin = $"Kullanıcı adı: {kullanici.KullaniciAdi}\r\nGeçici şifre: {geciciSifre}\r\n\r\n"
            + "Bu şifre bir daha gösterilmez. Kartı yazdırıp personele elden verin; kişi ilk girişte kendi şifresini belirler.";
        if (notlar?.ToList() is { Count: > 0 } liste) metin += "\r\n\r\nHatırlatmalar:\r\n• " + string.Join("\r\n• ", liste);
        if (!Mesaj.BasariVeIs(sahip, "Hesap hazır", metin, "Kartı Yazdır")) return;
        using var rapor = new HesapKarti(kullanici, geciciSifre, DateTime.Today);
        using var arac = new ReportPrintTool(rapor);
        arac.ShowRibbonPreviewDialog();
    }
}
