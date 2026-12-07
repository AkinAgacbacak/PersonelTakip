using DevExpress.Drawing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using PersonelTakip.Core;

namespace PersonelTakip.UI;

/// <summary>Tek personelin bir aylık bordro fişi: kazançlar, yasal kesintiler satır satır, net ve işveren maliyeti.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class BordroFisi : XtraReport
{
    private const float En = 600;
    private static readonly DXFont Yazi = new("Segoe UI", 10);
    private static readonly DXFont Kalin = new("Segoe UI", 10, DXFontStyle.Bold);

    public BordroFisi(BordroSatiri satir)
    {
        PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4;
        var govde = new DetailBand();
        Bands.Add(govde);
        var n = satir.Net;

        govde.Controls.Add(new XRLabel
        {
            Text = $"Bordro Fişi - {satir.Donem:MMMM yyyy}", Font = new DXFont("Segoe UI", 18, DXFontStyle.Bold),
            BoundsF = new RectangleF(0, 0, En, 40)
        });
        govde.Controls.Add(new XRLabel
        {
            Text = $"{satir.Personel.AdSoyad}  ·  {satir.Personel.Departman?.Ad ?? "-"}  ·  {satir.Tur.Metin()}", Font = Yazi,
            BoundsF = new RectangleF(0, 42, En, 22)
        });

        var tablo = new XRTable { BoundsF = new RectangleF(0, 76, En, 0), Borders = BorderSide.All, Font = Yazi };
        tablo.BeginInit();
        Baslik(tablo, "KAZANÇLAR");
        Satir(tablo, "Brüt kazanç", satir.Kazanc);
        Satir(tablo, "Fazla mesai", satir.Mesai);
        Satir(tablo, $"Ücretsiz izin kesintisi ({satir.UcretsizIzinGunu} gün)", -satir.Kesinti);
        Satir(tablo, "Brüt ödenecek", satir.Odenecek, kalin: true);
        Baslik(tablo, "YASAL KESİNTİLER");
        Satir(tablo, $"SGK işçi payı (%14, matrah {n.SgkMatrahi:n2})", -n.SgkIsci);
        Satir(tablo, "İşsizlik sigortası işçi payı (%1)", -n.IssizlikIsci);
        Satir(tablo, $"Gelir vergisi (matrah {n.GelirVergisiMatrahi:n2}, kümülatif {n.KumulatifMatrah + n.GelirVergisiMatrahi:n2})",
            -n.HesaplananGelirVergisi);
        Satir(tablo, "Asgari ücret gelir vergisi istisnası", n.GelirVergisiIstisnasi);
        Satir(tablo, "Damga vergisi (binde 7,59)", -n.HesaplananDamga);
        Satir(tablo, "Asgari ücret damga vergisi istisnası", n.DamgaIstisnasi);
        Satir(tablo, "Toplam kesinti", -n.ToplamKesinti, kalin: true);
        Satir(tablo, "NET ÖDENECEK", n.NetOdenecek, kalin: true);
        Baslik(tablo, "İŞVEREN");
        Satir(tablo, "SGK işveren payı (%21,75)", n.SgkIsveren);
        Satir(tablo, "İşsizlik sigortası işveren payı (%2)", n.IssizlikIsveren);
        Satir(tablo, "Toplam işveren maliyeti", n.IsverenMaliyeti, kalin: true);
        tablo.EndInit();
        tablo.HeightF = 26 * tablo.Rows.Count;
        govde.Controls.Add(tablo);

        var not = n.OranYili == satir.Donem.Year
            ? $"{n.OranYili} yılı oranları kullanıldı. Teşvik, engellilik indirimi ve özel istisnalar dahil değildir."
            : $"Bu yılın oranları tanımlı değil; {n.OranYili} yılı oranlarıyla tahmini hesaplandı.";
        govde.Controls.Add(new XRLabel
        {
            Text = not, Font = new DXFont("Segoe UI", 9), BoundsF = new RectangleF(0, tablo.TopF + tablo.HeightF + 14, En, 24)
        });
        govde.HeightF = tablo.TopF + tablo.HeightF + 50;
    }

    private static void Baslik(XRTable tablo, string metin)
    {
        var satir = new XRTableRow { HeightF = 26 };
        satir.Cells.Add(new XRTableCell
        {
            Text = metin, Font = Kalin, BackColor = Color.FromArgb(242, 244, 247), Padding = new PaddingInfo(8, 8, 4, 4)
        });
        tablo.Rows.Add(satir);
    }

    private static void Satir(XRTable tablo, string baslik, decimal tutar, bool kalin = false)
    {
        var satir = new XRTableRow { HeightF = 26 };
        satir.Cells.Add(new XRTableCell { Text = baslik, Font = kalin ? Kalin : Yazi, WidthF = 420, Padding = new PaddingInfo(8, 8, 4, 4) });
        satir.Cells.Add(new XRTableCell
        {
            Text = $"{tutar:n2} TL", Font = kalin ? Kalin : Yazi, WidthF = 180, Padding = new PaddingInfo(8, 8, 4, 4),
            TextAlignment = TextAlignment.MiddleRight
        });
        tablo.Rows.Add(satir);
    }
}
