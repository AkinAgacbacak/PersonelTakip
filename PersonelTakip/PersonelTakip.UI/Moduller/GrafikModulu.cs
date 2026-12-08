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
    private readonly Dictionary<string, DateTime> _tarihler = [];
    private bool _baglandi;

    public override string Baslik => "Raporlar";

    public override string Simge => Simgeler.Grafik;

    private readonly bool _ucret;

    /// <param name="ucret">Bordro yetkisi yoksa maaş grafiğinin yerine devam grafiği gösterilmez; kart boş kalmasın diye ızgara 3 kart olur.</param>
    public GrafikModulu(Depolar depolar, bool ucret = true) : base(depolar)
    {
        ((AreaSeriesView)_gelen.Series[0].View).Transparency = 150;
        ((XYDiagram)_maas.Diagram).Rotated = true;
        ((XYDiagram)_maas.Diagram).AxisY.Label.TextPattern = "{V:n0}";
        ((SideBySideBarSeriesView)_maas.Series[0].View).ColorEach = true;

        _ucret = ucret;
        var izgara = Grafik.Izgara(2, 2);
        izgara.Controls.Add(Grafik.Kartta("Haftalık Çalışma Saati", _saat));
        izgara.Controls.Add(Grafik.Kartta("Günlük Gelen Personel (30 gün)", _gelen));
        izgara.Controls.Add(Grafik.Kartta("Güne Göre Geç Kalma ve Erken Çıkma (dk)", _sapma));
        if (ucret) izgara.Controls.Add(Grafik.Kartta("Departmana Göre Brüt Maaş (TL)", _maas));
        else izgara.SetColumnSpan(izgara.Controls[^1], 2); // Maaş kartı yoksa son grafik iki sütunu kaplar.
        Govde.Controls.Add(izgara);
    }

    /// <summary>Her grafik ayrıntısına götürür; kullanıcının göremediği ekran için bağlantı kurulmaz.</summary>
    private void Bagla()
    {
        if (Gidilebilir<PuantajOzetModulu>())
            Grafik.Tiklaninca(_saat, "Tıklayın: o haftanın puantaj özeti", (hafta, _) =>
            {
                if (_tarihler.TryGetValue(hafta, out var pazartesi)) Git<PuantajOzetModulu>(m => { m.Donem(1, pazartesi); });
            });
        if (Gidilebilir<PuantajDetayModulu>())
        {
            Grafik.Tiklaninca(_gelen, "Tıklayın: o günün puantajı", (gun, _) =>
            {
                if (_tarihler.TryGetValue(gun, out var tarih)) Git<PuantajDetayModulu>(m => { m.Donem(0, tarih); });
            });
            // Gün adına göre: bu ayın o günleri (ör. bütün pazartesiler) puantaj detayında aranır.
            Grafik.Tiklaninca(_sapma, "Tıklayın: bu ayın bu günleri", (gunAdi, _) =>
                Git<PuantajDetayModulu>(m => { m.Donem(2, DateTime.Today); m.Ara(gunAdi); }));
        }
        if (_ucret && Gidilebilir<PersonelModulu>())
            Grafik.Tiklaninca(_maas, "Tıklayın: departmanın personeli", (departman, _) =>
                Git<PersonelModulu>(m => { m.Suz("Departman", departman); }));
    }

    public override void Yenile()
    {
        if (!_baglandi && EkranBul is not null)
        {
            _baglandi = true;
            Bagla();
        }
        var bugun = DateTime.Today;
        var pazartesi = bugun.AddDays(-(((int)bugun.DayOfWeek + 6) % 7));
        var ilk = pazartesi.AddDays(-7 * (HaftaSayisi - 1));
        var gunler = new PuantajHesabi(Depolar).Hesapla(ilk, bugun, DateTime.Now);

        var haftalar = Enumerable.Range(0, HaftaSayisi).Select(i => ilk.AddDays(7 * i)).ToList();
        // Grafik argümanı "08.12" gibi kısa yazıdır; tıklanınca tarihe buradan dönülür. Hafta ve gün adları çakışmaz:
        // hafta pazartesileri 30 günlük listede de aynı tarihi gösterir.
        _tarihler.Clear();
        foreach (var t in haftalar.Concat(Enumerable.Range(-29, 30).Select(i => bugun.AddDays(i)))) _tarihler[$"{t:dd.MM}"] = t;
        Grafik.Doldur(_saat, 0, haftalar.Select(h => ($"{h:dd.MM}", Hafta(h).Sum(g => g.PlanlananDakika) / 60.0)));
        Grafik.Doldur(_saat, 1, haftalar.Select(h => ($"{h:dd.MM}", Hafta(h).Sum(g => g.CalisilanDakika) / 60.0)));

        var gelenler = gunler.Where(g => g.IlkGiris is not null).ToLookup(g => g.Gun);
        Grafik.Doldur(_gelen, 0, Enumerable.Range(-29, 30).Select(i => bugun.AddDays(i)).Select(g => ($"{g:dd.MM}", (double)gelenler[g].Count())));

        // 1 Ocak 2024 pazartesidir; gün adları haftanın sırasıyla gelir.
        var adlar = Enumerable.Range(0, 7).Select(i => new DateTime(2024, 1, 1).AddDays(i)).ToList();
        Grafik.Doldur(_sapma, 0, adlar.Select(a => ($"{a:ddd}", (double)gunler.Where(g => g.Gun.DayOfWeek == a.DayOfWeek).Sum(g => g.GecDakika))));
        Grafik.Doldur(_sapma, 1, adlar.Select(a => ($"{a:ddd}", (double)gunler.Where(g => g.Gun.DayOfWeek == a.DayOfWeek).Sum(g => g.ErkenDakika))));

        if (_ucret) Grafik.Doldur(_maas, 0, Depolar.Personeller.HepsiniGetir().GroupBy(p => p.Departman?.Ad ?? "Departmansız")
            .Select(g => (g.Key, (double)g.Sum(p => p.Maas))));

        IEnumerable<PuantajGunu> Hafta(DateTime bas) => gunler.Where(g => bas <= g.Gun && g.Gun < bas.AddDays(7));
    }
}
