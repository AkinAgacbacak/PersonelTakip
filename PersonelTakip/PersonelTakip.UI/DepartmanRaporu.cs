using DevExpress.Drawing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using PersonelTakip.Core;

namespace PersonelTakip.UI;

/// <summary>Bir departmanın özet bilgileri ve personel listesi.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class DepartmanRaporu : XtraReport
{
    private const float En = 660;
    private const float SatirYuksekligi = 24;
    private static readonly DXFont Yazi = new("Segoe UI", 9);
    private static readonly DXFont Kalin = new("Segoe UI", 9, DXFontStyle.Bold);
    private static readonly float[] Genislik = [30, 170, 90, 110, 80, 60, 120];

    public DepartmanRaporu(DepartmanOzeti ozet, DateTime tarih)
    {
        PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4;
        Margins = new DXMargins(70, 70, 70, 70);
        var govde = new DetailBand { HeightF = 0 };
        Bands.Add(govde);
        float y = 0;

        Etiket(govde, $"{ozet.Ad.ToUpper(new System.Globalization.CultureInfo("tr-TR"))} DEPARTMANI", new DXFont("Segoe UI", 15, DXFontStyle.Bold), ref y, 32);
        Etiket(govde, $"Rapor tarihi: {tarih:dd.MM.yyyy}", Yazi, ref y, 20);
        y += 10;

        // Özet bilgiler iki sütunda.
        (string, string)[] bilgiler =
        [
            ("Personel", $"{ozet.PersonelSayisi} (tam zamanlı {ozet.TamZamanli}, saatlik {ozet.Saatlik}, stajyer {ozet.Stajyer})"),
            ("Şubeler", ozet.Subeler == "" ? "-" : ozet.Subeler),
            ("Aylık maaş toplamı", $"{ozet.AylikMaas:n2} TL"),
            ("Ortalama maaş", $"{ozet.OrtalamaMaas:n2} TL"),
            ("Ortalama kıdem", $"{ozet.OrtalamaKidem:0.0} yıl"),
            ("Bugün gelen / içeride", $"{ozet.BugunGelen} / {ozet.Icerde}"),
            ("Bugün izinli", $"{ozet.Izinli}"),
            ("Devam oranı", ozet.DevamOrani is { } d ? $"%{d:0.0}" : "-"),
            ("Bekleyen izin talebi", $"{ozet.BekleyenIzin}"),
            ("Bu ay onaylı mesai", $"{ozet.AylikMesaiSaati:0.0} saat"),
            ("Açık zimmet", $"{ozet.AcikZimmet}")
        ];
        foreach (var (etiket, deger) in bilgiler)
        {
            govde.Controls.Add(new XRLabel { Text = etiket, Font = Yazi, BoundsF = new RectangleF(0, y, 170, 20) });
            govde.Controls.Add(new XRLabel { Text = deger, Font = Kalin, BoundsF = new RectangleF(170, y, En - 170, 20) });
            y += 20;
        }
        y += 16;

        Etiket(govde, "PERSONEL LİSTESİ", Kalin, ref y, 22);
        var tablo = new XRTable { BoundsF = new RectangleF(0, y, En, 0), Borders = BorderSide.All, Font = Yazi };
        tablo.BeginInit();
        Satir(tablo, Kalin, "#", "Ad Soyad", "Tür", "Şube", "İşe giriş", "Kıdem", "Aylık (TL)");
        var sira = 0;
        foreach (var p in ozet.Personeller)
            Satir(tablo, Yazi, $"{++sira}", p.AdSoyad, p.Tur.Metin(), p.Sube?.Ad ?? "-", $"{p.IseGirisTarihi:dd.MM.yyyy}",
                $"{(tarih - p.IseGirisTarihi).TotalDays / 365.25:0.0} yıl", $"{p.Maas:n2}");
        Satir(tablo, Kalin, "", "Toplam", "", "", "", "", $"{ozet.AylikMaas:n2}");
        tablo.EndInit();
        tablo.HeightF = SatirYuksekligi * (sira + 2);
        govde.Controls.Add(tablo);
        y += tablo.HeightF + 12;
        Etiket(govde, "Saatlik ve stajyer personelin aylık tutarı tahminidir; kesin tutar bordroda hesaplanır.",
            new DXFont("Segoe UI", 8, DXFontStyle.Italic), ref y, 18);
        govde.HeightF = y;
    }

    private static void Etiket(Band band, string metin, DXFont font, ref float y, float yukseklik)
    {
        band.Controls.Add(new XRLabel { Text = metin, Font = font, BoundsF = new RectangleF(0, y, En, yukseklik), WordWrap = true });
        y += yukseklik;
    }

    private static void Satir(XRTable tablo, DXFont font, params string[] hucreler)
    {
        var satir = new XRTableRow { HeightF = SatirYuksekligi };
        for (var i = 0; i < hucreler.Length; i++)
            satir.Cells.Add(new XRTableCell
            {
                Text = hucreler[i], Font = font, WidthF = Genislik[i], Padding = new PaddingInfo(5, 5, 2, 2),
                TextAlignment = i == hucreler.Length - 1 ? TextAlignment.MiddleRight : TextAlignment.MiddleLeft
            });
        tablo.Rows.Add(satir);
    }
}
