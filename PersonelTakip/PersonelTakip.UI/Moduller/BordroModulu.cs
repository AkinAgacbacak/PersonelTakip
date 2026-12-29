using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraReports.UI;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

[System.ComponentModel.DesignerCategory("Code")]
public class BordroModulu : ListeModulu<BordroSatiri>
{
    private readonly BordroServisi _servis;
    private readonly DateEdit _donem = new() { Width = 160, DateTime = DateTime.Today };

    public override string Baslik => _yalnizca is null ? "Bordro" : "Bordrom";

    public override string Simge => Simgeler.Para;

    private readonly Personel? _yalnizca;

    /// <param name="yalnizca">Verilirse yalnızca bu kişinin bordrosu (ücret yetkisi olmayan ekip yöneticisi kendininkini görür).</param>
    public BordroModulu(Depolar depolar, Personel? yalnizca = null) : base(depolar)
    {
        _yalnizca = yalnizca;
        _servis = new BordroServisi(depolar);

        Kolon("Personel.AdSoyad", "Personel");
        Kolon("Tur", "Tür");
        Kolon("Kazanc", "Brüt Kazanç", "n2", toplam: true);
        Kolon("Mesai", "Fazla Mesai", "n2", toplam: true);
        // Ücretsiz izin ve kesintilerin satır satır dökümü bordro fişindedir.
        Kolon("Odenecek", "Brüt Ödenecek", "n2", toplam: true);
        Kolon("YasalKesinti", "Yasal Kesinti", "n2", toplam: true);
        Kolon("NetOdenecek", "Net Ödenecek", "n2", toplam: true);
        Kolon("IsverenMaliyeti", "İşveren Maliyeti", "n2", toplam: true);

        _donem.Properties.VistaCalendarViewStyle = VistaCalendarViewStyle.YearView;
        _donem.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.False;
        _donem.Properties.MaskSettings.Set("mask", "MMMM yyyy");
        _donem.Properties.UseMaskAsDisplayFormat = true;
        _donem.EditValueChanged += (_, _) => Yenile();
        Kontrol(_donem);

        SatirdaDugme("Bordro Fişi", DugmeTuru.Normal, _ => true, satir =>
        {
            using var rapor = new BordroFisi(satir);
            using var arac = new ReportPrintTool(rapor);
            arac.ShowRibbonPreviewDialog();
        });
        CiktiDugmeleri(DugmeTuru.Ana);
    }

    protected override List<BordroSatiri> Verileri() => _servis.Hesapla(_donem.DateTime.Year, _donem.DateTime.Month)
        .Where(s => _yalnizca is null || s.Personel.Id == _yalnizca.Id).ToList();
}
