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
        grafik.RuntimeHitTesting = true; // Tiklaninca için; sonradan açılınca ilk çizimde hesaplanmıyor.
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

    /// <summary>
    /// Grafiği tıklanabilir yapar. Nokta, dilim veya sütun tıklanınca <paramref name="islem"/> argümanı (ör. departman adı,
    /// "08.12") ve seri adıyla çalışır. Çizgi ve alan grafiklerinde noktayı tam tutturmak gerekmez: tıklanan yerin argümanı alınır.
    /// Üstüne gelince el imleci ve değer ipucu çıkar.
    /// </summary>
    public static void Tiklaninca(ChartControl grafik, string ipucu, Action<string, string> islem)
    {
        grafik.RuntimeHitTesting = true;
        grafik.ToolTipEnabled = DefaultBoolean.True;
        grafik.ToolTipOptions.ShowForSeries = false;
        foreach (Series seri in grafik.Series) seri.ToolTipPointPattern = $"{{S}} · {{A}}: {{V:n0}}\r\n<i>{ipucu}</i>";
        grafik.MouseMove += (_, e) => grafik.Cursor = Bul(e.Location) is null ? Cursors.Default : Cursors.Hand;
        grafik.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && Bul(e.Location) is { } yer) islem(yer.Arguman, yer.Seri);
        };

        (string Arguman, string Seri)? Bul(Point nokta)
        {
            var bilgi = grafik.CalcHitInfo(nokta);
            if (bilgi.SeriesPoint is { } n) return (n.Argument, bilgi.Series is Series s ? s.Name : "");
            if (grafik.Diagram is XYDiagram xy && bilgi.InDiagram && xy.PointToDiagram(nokta) is { IsEmpty: false } koordinat
                && koordinat.QualitativeArgument is { Length: > 0 } arguman)
                return (arguman, "");
            return null;
        }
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
