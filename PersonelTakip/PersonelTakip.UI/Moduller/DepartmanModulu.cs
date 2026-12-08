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

    /// <param name="ucret">Bordro yetkisi yoksa maaş sütunları gösterilmez.</param>
    public DepartmanModulu(Depolar depolar, bool ucret = true) : base(depolar)
    {
        _servis = new DepartmanServisi(depolar);
        Kolon("Ad", "Departman");
        Kolon("PersonelSayisi", "Personel");
        Kolon("TamZamanli", "Tam Zamanlı");
        Kolon("Saatlik", "Saatlik");
        Kolon("Stajyer", "Stajyer");
        Kolon("Subeler", "Şubeler");
        if (ucret)
        {
            Kolon("AylikMaas", "Aylık Maaş (TL)", "n2", toplam: true);
            Kolon("OrtalamaMaas", "Ort. Maaş (TL)", "n2");
        }
        Kolon("OrtalamaKidem", "Ort. Kıdem (yıl)", "0.0");
        Kolon("BugunGelen", "Bugün Gelen");
        Kolon("Icerde", "İçeride");
        Kolon("Izinli", "İzinli");
        Kolon("DevamOrani", "Devam %", "0.0");
        Kolon("BekleyenIzin", "Bekleyen İzin");
        Kolon("AylikMesaiSaati", "Bu Ay Mesai (saat)", "0.0");
        // Sayılar ayrıntıya götürür: kişiler Personel'e, bugünkü durumlar günlük puantaja, izinler izin ekranına.
        Baglanti("PersonelSayisi", "Bu departmanın personelini listele", o => Git<PersonelModulu>(m => m.Suz("Departman", o.Ad)),
            o => o.PersonelSayisi > 0 && Gidilebilir<PersonelModulu>());
        foreach (var alan in new[] { "BugunGelen", "Icerde", "Izinli" })
            Baglanti(alan, "Bugünkü puantajı aç", o => Git<PuantajDetayModulu>(m => { m.Donem(0, DateTime.Today); m.Suz("Departman", o.Ad); }),
                o => Gidilebilir<PuantajDetayModulu>());
        Baglanti("BekleyenIzin", "Bekleyen izinleri aç", o => Git<IzinModulu>(m => { m.SekmeSec("Bekleyenler"); m.Suz("Departman", o.Ad); }),
            o => o.BekleyenIzin > 0 && Gidilebilir<IzinModulu>());
        Baglanti("AylikMesaiSaati", "Bu departmanın fazla mesailerini aç", o => Git<MesaiModulu>(m => m.Suz("Departman", o.Ad)),
            o => o.AylikMesaiSaati > 0 && Gidilebilir<MesaiModulu>());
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

    public override Type? KayitTuru => typeof(Departman);

    protected override int? KayitId(DepartmanOzeti satir) => satir.Departman.Id;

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
