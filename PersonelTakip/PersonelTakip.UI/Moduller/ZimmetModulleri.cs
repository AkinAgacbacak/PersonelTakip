using DevExpress.XtraReports.UI;
using PersonelTakip.Core;
using PersonelTakip.UI.Formlar;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>Şirketin eşya listesi. Zimmet buradan da verilebilir.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class DemirbasModulu : ListeModulu<Demirbas>
{
    private readonly ZimmetServisi _servis;

    public override string Baslik => "Demirbaşlar";

    public override string Simge => Simgeler.Cihaz;

    public DemirbasModulu(Depolar depolar) : base(depolar)
    {
        _servis = new ZimmetServisi(depolar);
        Kolon("Ad", "Demirbaş");
        Kolon("Tur", "Tür");
        Kolon("SeriNo", "Seri No");
        Kolon("Deger", "Değer (TL)", "n2", toplam: true);
        Kolon("Durum", "Durum");
        Suzgec("Tür", d => d.Tur.Metin());
        Suzgec("Durum", d => d.Durum.Metin());

        UstDugme("Demirbaş Ekle", () => Duzenle(null), DugmeTuru.Ana);
        SatirdaDugme("Zimmet Ver", DugmeTuru.Normal, d => d.Durum == DemirbasDurumu.Depoda, d => ZimmetModulu.Ver(this, Depolar, d));
        SatirIslemi("Düzenle", Duzenle);
        SatirIslemi("Sil", d =>
        {
            if (Mesaj.Sil(this, $"{d} silinsin mi?"))
                Calistir(() => { _servis.SilinebilirMi(d); Depolar.Demirbaslar.Sil(d.Id); });
        });
        CiktiDugmeleri();
    }

    protected override List<Demirbas> Verileri() => Depolar.Demirbaslar.HepsiniGetir();

    private void Duzenle(Demirbas? demirbas)
    {
        using var form = new DemirbasForm(demirbas);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        Calistir(() => { if (demirbas is null) Depolar.Demirbaslar.Ekle(form.Sonuc); else Depolar.Demirbaslar.Guncelle(form.Sonuc); });
    }
}

/// <summary>Zimmet hareketleri. Personel yalnızca kendi zimmetlerini görür ve tutanağını yazdırır.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class ZimmetModulu : ListeModulu<Zimmet>
{
    private readonly ZimmetServisi _servis;
    private readonly Personel? _ben;

    public override string Baslik { get; }

    public override string Simge => Simgeler.Cihaz;

    /// <param name="ben">Verilirse yalnızca bu kişinin zimmetleri listelenir (şube yetkilisi şubeyi görebilse de).</param>
    public ZimmetModulu(Depolar depolar, bool yonetici, Personel? ben = null) : base(depolar)
    {
        _ben = ben;
        Baslik = yonetici ? "Zimmetler" : "Zimmetlerim";
        _servis = new ZimmetServisi(depolar);
        if (yonetici) Kolon("AdSoyad", "Personel");
        Kolon("DemirbasAdi", "Demirbaş");
        Kolon("Tur", "Tür");
        Kolon("VerisTarihi", "Veriliş", "dd.MM.yyyy");
        Kolon("IadeTarihi", "İade", "dd.MM.yyyy");
        Kolon("Aciklama", "Açıklama");
        Sekmeler(("Üzerindekiler", z => z.Acik), ("Tüm Hareketler", _ => true));

        if (yonetici)
        {
            UstDugme("Zimmet Ver", () => Ver(this, Depolar, null), DugmeTuru.Ana);
            SatirdaDugme("İade Al", DugmeTuru.Normal, z => z.Acik, z =>
            {
                using var form = new IadeForm(z);
                if (form.ShowDialog(this) == DialogResult.OK) Calistir(() => _servis.IadeAl(z, form.Sonuc.Tarih, form.Sonuc.Arizali));
            });
        }
        if (yonetici) SatirIslemi("Aynı Kişiye Zimmet Ver", z => Ver(this, Depolar, null, z.Personel));
        SatirIslemi("Teslim Tutanağı", z => Tutanak(z.Personel));
        CiktiDugmeleri();
    }

    protected override List<Zimmet> Verileri() =>
        [.. Depolar.Zimmetler.HepsiniGetir().Where(z => _ben is null || z.Personel.Id == _ben.Id)];

    /// <summary>Personelin üzerindeki bütün eşyalar tek tutanakta çıkar.</summary>
    private void Tutanak(Personel personel)
    {
        var uzerindekiler = _servis.Uzerindekiler(personel);
        if (uzerindekiler.Count == 0) { Mesaj.Bilgi(this, "Tutanak yok", $"{personel.AdSoyad} üzerinde zimmet kalmamış."); return; }
        using var rapor = new ZimmetTutanagi(personel, uzerindekiler, DateTime.Today);
        using var arac = new ReportPrintTool(rapor);
        arac.ShowRibbonPreviewDialog();
    }

    internal static void Ver(ModulTabani modul, Depolar depolar, Demirbas? secili, Personel? personel = null)
    {
        var depodakiler = depolar.Demirbaslar.HepsiniGetir().Where(d => d.Durum == DemirbasDurumu.Depoda).ToList();
        if (depodakiler.Count == 0) { Mesaj.Uyar(modul, "Depoda zimmetlenecek demirbaş yok."); return; }
        using var form = new ZimmetForm(depodakiler, depolar.Personeller.HepsiniGetir(), secili, personel);
        if (form.ShowDialog(modul) != DialogResult.OK) return;
        var (demirbas, alan, tarih, aciklama) = form.Sonuc;
        modul.CalistirDisaridan(() => new ZimmetServisi(depolar).Ver(demirbas, alan, tarih, aciklama));
    }
}
