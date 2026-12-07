using DevExpress.Utils;
using DevExpress.XtraCharts;

namespace PersonelTakip.UI.Tasarim;

/// <summary>Bütün grafiklerin ortak görünümü: kart içinde, çerçevesiz, tema renkli, veriyle birlikte büyüyen.</summary>
static class Grafik
{
    public static ChartControl Olustur(ViewType tur, params string[] seriler)
    {
        var grafik = new ChartControl { Dock = DockStyle.Fill, BackColor = Tema.Kart, AnimationStartMode = ChartAnimationMode.OnDataChanged };
        if (!Tema.Hareketli) grafik.AnimationStartMode = ChartAnimationMode.None;
        grafik.BorderOptions.Visibility = DefaultBoolean.False;
        grafik.PaletteRepository.Add("Tema", new Palette("Tema", Tema.Dizi.Select(r => new PaletteEntry(r, r)).ToArray()));
        grafik.PaletteName = "Tema";
        foreach (var ad in seriler) grafik.Series.Add(new Series(ad, tur) { ArgumentScaleType = ScaleType.Qualitative }); // "26.10" tarih sanılmasın.

        grafik.Legend.Visibility = seriler.Length > 1 || tur == ViewType.Doughnut ? DefaultBoolean.True : DefaultBoolean.False;
        grafik.Legend.BackColor = Tema.Kart;
        grafik.Legend.Border.Visibility = DefaultBoolean.False;
        if (grafik.Diagram is XYDiagram eksenler)
        {
            grafik.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Center;
            grafik.Legend.AlignmentVertical = LegendAlignmentVertical.BottomOutside;
            grafik.Legend.Direction = LegendDirection.LeftToRight;
            eksenler.DefaultPane.BackColor = Tema.Kart;
            eksenler.DefaultPane.BorderVisible = false;
            eksenler.AxisY.GridLines.Color = Tema.Cizgi;
            eksenler.AxisY.Interlaced = false;
            eksenler.AxisX.Color = eksenler.AxisY.Color = Tema.Cizgi;
            eksenler.AxisX.Label.TextColor = eksenler.AxisY.Label.TextColor = Tema.SolukYazi;
        }
        return grafik;
    }

    public static void Doldur(ChartControl grafik, int seri, IEnumerable<(string Ad, double Deger)> noktalar)
    {
        grafik.Series[seri].Points.Clear();
        grafik.Series[seri].Points.AddRange(noktalar.Select(n => new SeriesPoint(n.Ad, n.Deger)).ToArray());
    }

    public static Kart Kartta(string baslik, Control icerik)
    {
        var kart = new Kart(baslik) { Dock = DockStyle.Fill, Margin = Padding.Empty };
        kart.Controls.Add(icerik);
        return kart;
    }

    /// <summary>Eşit genişlikte kolonları ve satırları olan yerleşim.</summary>
    public static TableLayoutPanel Izgara(int kolon, int satir)
    {
        var izgara = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = kolon, RowCount = satir, BackColor = Tema.Zemin };
        for (var i = 0; i < kolon; i++) izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / kolon));
        for (var i = 0; i < satir; i++) izgara.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / satir));
        return izgara;
    }
}
