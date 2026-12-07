using DevExpress.XtraCharts;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>Son haftaların çalışma düzenini dört grafikte gösterir.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class GrafikModulu : ModulTabani
{
    private const int HaftaSayisi = 6;

    private readonly ChartControl _saat = Grafik.Olustur(ViewType.Bar, "Planlanan", "Çalışılan");
    private readonly ChartControl _gelen = Grafik.Olustur(ViewType.Area, "Gelen");
    private readonly ChartControl _sapma = Grafik.Olustur(ViewType.Bar, "Geç kalma", "Erken çıkma");
    private readonly ChartControl _maas = Grafik.Olustur(ViewType.Bar, "Brüt maaş");

    public override string Baslik => "Raporlar";

    public override string Simge => Simgeler.Grafik;

    public GrafikModulu(Depolar depolar) : base(depolar)
    {
        ((AreaSeriesView)_gelen.Series[0].View).Transparency = 150;
        ((XYDiagram)_maas.Diagram).Rotated = true;
        ((XYDiagram)_maas.Diagram).AxisY.Label.TextPattern = "{V:n0}";
        ((SideBySideBarSeriesView)_maas.Series[0].View).ColorEach = true;

        var izgara = Grafik.Izgara(2, 2);
        izgara.Controls.Add(Grafik.Kartta("Haftalık Çalışma Saati", _saat));
        izgara.Controls.Add(Grafik.Kartta("Günlük Gelen Personel (30 gün)", _gelen));
        izgara.Controls.Add(Grafik.Kartta("Güne Göre Geç Kalma ve Erken Çıkma (dk)", _sapma));
        izgara.Controls.Add(Grafik.Kartta("Departmana Göre Brüt Maaş (TL)", _maas));
        Govde.Controls.Add(izgara);
    }

    public override void Yenile()
    {
        var bugun = DateTime.Today;
        var pazartesi = bugun.AddDays(-(((int)bugun.DayOfWeek + 6) % 7));
        var ilk = pazartesi.AddDays(-7 * (HaftaSayisi - 1));
        var gunler = new PuantajHesabi(Depolar).Hesapla(ilk, bugun, DateTime.Now);

        var haftalar = Enumerable.Range(0, HaftaSayisi).Select(i => ilk.AddDays(7 * i)).ToList();
        Grafik.Doldur(_saat, 0, haftalar.Select(h => ($"{h:dd.MM}", Hafta(h).Sum(g => g.PlanlananDakika) / 60.0)));
        Grafik.Doldur(_saat, 1, haftalar.Select(h => ($"{h:dd.MM}", Hafta(h).Sum(g => g.CalisilanDakika) / 60.0)));

        var gelenler = gunler.Where(g => g.IlkGiris is not null).ToLookup(g => g.Gun);
        Grafik.Doldur(_gelen, 0, Enumerable.Range(-29, 30).Select(i => bugun.AddDays(i)).Select(g => ($"{g:dd.MM}", (double)gelenler[g].Count())));

        // 1 Ocak 2024 pazartesidir; gün adları haftanın sırasıyla gelir.
        var adlar = Enumerable.Range(0, 7).Select(i => new DateTime(2024, 1, 1).AddDays(i)).ToList();
        Grafik.Doldur(_sapma, 0, adlar.Select(a => ($"{a:ddd}", (double)gunler.Where(g => g.Gun.DayOfWeek == a.DayOfWeek).Sum(g => g.GecDakika))));
        Grafik.Doldur(_sapma, 1, adlar.Select(a => ($"{a:ddd}", (double)gunler.Where(g => g.Gun.DayOfWeek == a.DayOfWeek).Sum(g => g.ErkenDakika))));

        Grafik.Doldur(_maas, 0, Depolar.Personeller.HepsiniGetir().GroupBy(p => p.Departman?.Ad ?? "Departmansız")
            .Select(g => (g.Key, (double)g.Sum(p => p.Maas))));

        IEnumerable<PuantajGunu> Hafta(DateTime bas) => gunler.Where(g => bas <= g.Gun && g.Gun < bas.AddDays(7));
    }
}
