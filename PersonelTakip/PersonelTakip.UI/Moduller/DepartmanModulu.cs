using DevExpress.XtraEditors;
using DevExpress.XtraReports.UI;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>Departmanlar ve her birinin kadro, maliyet ve bugünkü devam özeti.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class DepartmanModulu : ListeModulu<DepartmanOzeti>
{
    private readonly DepartmanServisi _servis;

    public override string Baslik => "Departmanlar";

    public override string Simge => Simgeler.Bina;

    public DepartmanModulu(Depolar depolar) : base(depolar)
    {
        _servis = new DepartmanServisi(depolar);
        Kolon("Ad", "Departman");
        Kolon("PersonelSayisi", "Personel");
        Kolon("TamZamanli", "Tam Zamanlı");
        Kolon("Saatlik", "Saatlik");
        Kolon("Stajyer", "Stajyer");
        Kolon("Subeler", "Şubeler");
        Kolon("AylikMaas", "Aylık Maaş (TL)", "n2", toplam: true);
        Kolon("OrtalamaMaas", "Ort. Maaş (TL)", "n2");
        Kolon("OrtalamaKidem", "Ort. Kıdem (yıl)", "0.0");
        Kolon("BugunGelen", "Bugün Gelen");
        Kolon("Icerde", "İçeride");
        Kolon("Izinli", "İzinli");
        Kolon("DevamOrani", "Devam %", "0.0");
        Kolon("BekleyenIzin", "Bekleyen İzin");
        Kolon("AylikMesaiSaati", "Bu Ay Mesai (saat)", "0.0");
        Kolon("AcikZimmet", "Açık Zimmet");
        Sekmeler(("Tümü", _ => true), ("Personeli Olanlar", o => o.PersonelSayisi > 0), ("Boş", o => o.PersonelSayisi == 0));

        UstDugme("Ekle", () =>
        {
            if (AdSor("") is { } ad) Calistir(() => Depolar.Departmanlar.Ekle(new Departman { Ad = ad }));
        }, DugmeTuru.Ana);
        SatirdaDugme("Rapor", DugmeTuru.Normal, _ => true, Rapor);
        SatirIslemi("Düzenle", o =>
        {
            if (AdSor(o.Ad) is { } ad)
                Calistir(() => Depolar.Departmanlar.Guncelle(new Departman { Id = o.Departman.Id, Ad = ad }));
        });
        SatirIslemi("Sil", o =>
        {
            if (o.PersonelSayisi > 0)
            {
                Mesaj.Uyar(this, $"{o.Ad} departmanında {o.PersonelSayisi} personel var. Önce onları başka departmana taşıyın.");
                return;
            }
            if (Mesaj.Sil(this, $"{o.Ad} silinsin mi?")) Calistir(() => Depolar.Departmanlar.Sil(o.Departman.Id));
        });
        CiktiDugmeleri();
    }

    protected override List<DepartmanOzeti> Verileri() => _servis.Ozetler(DateTime.Today);

    private void Rapor(DepartmanOzeti ozet)
    {
        using var rapor = new DepartmanRaporu(ozet, DateTime.Today);
        using var arac = new ReportPrintTool(rapor);
        arac.ShowRibbonPreviewDialog();
    }

    private static string? AdSor(string eski)
    {
        var alan = new TextEdit();
        alan.Properties.MaxLength = 50;
        return XtraInputBox.Show(new XtraInputBoxArgs
        {
            Caption = "Departman", Prompt = "Departman adı", DefaultResponse = eski, Editor = alan
        }) as string;
    }
}
