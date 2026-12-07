using DevExpress.Drawing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using PersonelTakip.Core;

namespace PersonelTakip.UI;

/// <summary>Personelin üzerindeki demirbaşların teslim tutanağı. İki taraf imzalar.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class ZimmetTutanagi : XtraReport
{
    private const float En = 640;
    private static readonly DXFont Yazi = new("Segoe UI", 10);
    private static readonly DXFont Kalin = new("Segoe UI", 10, DXFontStyle.Bold);

    public ZimmetTutanagi(Personel personel, IReadOnlyList<Zimmet> zimmetler, DateTime tarih)
    {
        PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4;
        Margins = new DevExpress.Drawing.DXMargins(80, 80, 80, 80);
        var govde = new DetailBand { HeightF = 0 };
        Bands.Add(govde);
        float y = 0;

        Etiket(govde, "ZİMMET TESLİM TUTANAĞI", new DXFont("Segoe UI", 16, DXFontStyle.Bold), ref y, 36, TextAlignment.MiddleCenter);
        Etiket(govde, $"Tarih: {tarih:dd.MM.yyyy}", Yazi, ref y, 24, TextAlignment.MiddleRight);
        y += 8;
        Etiket(govde, $"Teslim alan: {personel.AdSoyad}", Kalin, ref y, 22);
        Etiket(govde, $"Departman: {personel.Departman?.Ad ?? "-"}    Şube: {personel.Sube?.Ad ?? "-"}", Yazi, ref y, 22);
        y += 12;

        var tablo = new XRTable { BoundsF = new RectangleF(0, y, En, 0), Borders = BorderSide.All, Font = Yazi };
        tablo.BeginInit();
        Satir(tablo, Kalin, "#", "Demirbaş", "Tür", "Seri no", "Değer (TL)", "Veriliş");
        var sira = 0;
        foreach (var z in zimmetler)
            Satir(tablo, Yazi, $"{++sira}", z.Demirbas.Ad, z.Tur.Metin(), z.Demirbas.SeriNo, $"{z.Demirbas.Deger:n2}", $"{z.VerisTarihi:dd.MM.yyyy}");
        tablo.EndInit();
        tablo.HeightF = 26 * (sira + 1);
        govde.Controls.Add(tablo);
        y += tablo.HeightF + 20;

        Etiket(govde, "Yukarıda yazılı demirbaşları sağlam ve eksiksiz teslim aldım. Görevim süresince özenle kullanacağımı, "
            + "işten ayrılırken veya istendiğinde aynı durumda iade edeceğimi, kusurumla oluşan zararı karşılayacağımı kabul ederim.",
            Yazi, ref y, 60);
        y += 40;
        govde.Controls.Add(Imza("Teslim Eden", "Şirket yetkilisi", 0, y));
        govde.Controls.Add(Imza("Teslim Alan", personel.AdSoyad, En - 240, y));
        govde.HeightF = y + 100;
    }

    private static void Etiket(Band band, string metin, DXFont font, ref float y, float yukseklik,
        TextAlignment hiza = TextAlignment.MiddleLeft)
    {
        band.Controls.Add(new XRLabel
        {
            Text = metin, Font = font, BoundsF = new RectangleF(0, y, En, yukseklik), TextAlignment = hiza, WordWrap = true
        });
        y += yukseklik;
    }

    private static XRLabel Imza(string baslik, string ad, float x, float y) => new()
    {
        Text = $"{baslik}\r\n{ad}\r\n\r\nİmza: ......................", Multiline = true, Font = Yazi,
        BoundsF = new RectangleF(x, y, 240, 90), TextAlignment = TextAlignment.TopCenter
    };

    private static void Satir(XRTable tablo, DXFont font, params string[] hucreler)
    {
        float[] genislik = [30, 200, 90, 120, 100, 100];
        var satir = new XRTableRow { HeightF = 26 };
        for (var i = 0; i < hucreler.Length; i++)
            satir.Cells.Add(new XRTableCell
            {
                Text = hucreler[i], Font = font, WidthF = genislik[i], Padding = new PaddingInfo(6, 6, 2, 2),
                TextAlignment = i == 4 ? TextAlignment.MiddleRight : TextAlignment.MiddleLeft
            });
        tablo.Rows.Add(satir);
    }
}
