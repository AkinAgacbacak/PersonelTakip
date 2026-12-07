using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;
using PersonelTakip.UI.Formlar;

namespace PersonelTakip.UI.Moduller;

[System.ComponentModel.DesignerCategory("Code")]
public class VardiyaModulu : ListeModulu<Vardiya>
{
    public override string Baslik => "Vardiyalar";

    public override string Simge => Simgeler.Saat;

    public VardiyaModulu(Depolar depolar) : base(depolar)
    {
        Kolon("Ad", "Vardiya");
        Kolon("Baslangic", "Başlangıç", "hh\\:mm");
        Kolon("Bitis", "Bitiş", "hh\\:mm");
        Kolon("MolaDakika", "Mola (dk)");
        Kolon("ToleransDakika", "Tolerans (dk)");
        Kolon("NetDakika", "Net Çalışma (dk)");
        Kolon("Gunler", "Günler");

        UstDugme("Ekle", () => FormAc(null), DugmeTuru.Ana);
        SatirIslemi("Düzenle", FormAc);
        SatirIslemi("Sil", v =>
        {
            if (Mesaj.Sil(this, $"{v.Ad} silinsin mi?")) Calistir(() => Depolar.Vardiyalar.Sil(v.Id));
        });
        CiktiDugmeleri();
    }

    protected override List<Vardiya> Verileri() => Depolar.Vardiyalar.HepsiniGetir();

    private void FormAc(Vardiya? vardiya)
    {
        using var form = new VardiyaForm(vardiya);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        Calistir(() => { if (vardiya is null) Depolar.Vardiyalar.Ekle(form.Sonuc); else Depolar.Vardiyalar.Guncelle(form.Sonuc); });
    }
}

[System.ComponentModel.DesignerCategory("Code")]
public class AtamaModulu : ListeModulu<VardiyaAtama>
{
    public override string Baslik => "Vardiya Atama";

    public override string Simge => Simgeler.Vardiya;

    public AtamaModulu(Depolar depolar) : base(depolar)
    {
        Kolon("Personel.AdSoyad", "Personel");
        Kolon("Vardiya.Ad", "Vardiya");
        Kolon("Baslangic", "Başlangıç", "dd.MM.yyyy");
        Kolon("Bitis", "Bitiş", "dd.MM.yyyy");

        UstDugme("Ata", () =>
        {
            using var form = new AtamaForm(Depolar.Personeller.HepsiniGetir(), Depolar.Vardiyalar.HepsiniGetir());
            if (form.ShowDialog(this) == DialogResult.OK) Calistir(() => new VardiyaServisi(Depolar).Ata(form.Sonuc));
        }, DugmeTuru.Ana);
        SatirIslemi("Sil", a =>
        {
            if (Mesaj.Sil(this, "Atama silinsin mi? Bu tarihlerin puantajı plansız görünür."))
                Calistir(() => Depolar.Atamalar.Sil(a.Id));
        });
        CiktiDugmeleri();
    }

    protected override List<VardiyaAtama> Verileri() => Depolar.Atamalar.HepsiniGetir();
}

[System.ComponentModel.DesignerCategory("Code")]
public class CihazModulu : ListeModulu<Cihaz>
{
    public override string Baslik => "Cihazlar";

    public override string Simge => Simgeler.Cihaz;

    public CihazModulu(Depolar depolar) : base(depolar)
    {
        Kolon("Personel.AdSoyad", "Personel");
        Kolon("Ad", "Bilgisayar");
        Kolon("Durum", "Durum");
        SatirdaDugme("Onayla", DugmeTuru.Ana, c => c.Durum != OnayDurumu.Onaylandi, c => Calistir(() => DurumYaz(c, OnayDurumu.Onaylandi)));
        SatirdaDugme("Engelle", DugmeTuru.Tehlike, c => c.Durum != OnayDurumu.Reddedildi, c => Calistir(() => DurumYaz(c, OnayDurumu.Reddedildi)));
        SatirIslemi("Sil", c =>
        {
            if (Mesaj.Sil(this, "Cihaz kaydı silinsin mi? Sonraki işlemde yeniden tanınır.")) Calistir(() => Depolar.Cihazlar.Sil(c.Id));
        });
    }

    protected override List<Cihaz> Verileri() => Depolar.Cihazlar.HepsiniGetir();

    private void DurumYaz(Cihaz c, OnayDurumu durum)
    {
        c.Durum = durum;
        Depolar.Cihazlar.Guncelle(c);
    }
}
