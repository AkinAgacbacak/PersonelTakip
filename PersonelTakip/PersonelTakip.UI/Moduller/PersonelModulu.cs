using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

[System.ComponentModel.DesignerCategory("Code")]
public class PersonelModulu : ListeModulu<Personel>
{
    public override string Baslik => "Personel";

    public override string Simge => Simgeler.Kisiler;

    public PersonelModulu(Depolar depolar) : base(depolar)
    {
        Kolon("AdSoyad", "Ad Soyad");
        Kolon("Tur", "Tür");
        Kolon("Departman.Ad", "Departman");
        Kolon("Sube.Ad", "Şube");
        Kolon("IseGirisTarihi", "İşe Giriş", "dd.MM.yyyy");
        Kolon("BirimUcret", "Birim Ücret", "n2");
        Kolon("Maas", "Maaş (TL)", "n2", toplam: true);

        Suzgec("Departman", p => p.Departman?.Ad);
        Suzgec("Şube", p => p.Sube?.Ad);
        UstDugme("Ekle", () => FormAc(null), DugmeTuru.Ana);
        SatirIslemi("Düzenle", FormAc);
        SatirIslemi("Vardiya Ata", p => AtamaModulu.Ata(this, Depolar, p));
        SatirIslemi("Zimmet Ver", p => ZimmetModulu.Ver(this, Depolar, null, p));
        SatirIslemi("Sil", p =>
        {
            if (Mesaj.Sil(this, $"{p.AdSoyad}, izinleri ve giriş-çıkış kayıtlarıyla birlikte silinsin mi?"))
                Calistir(() =>
                {
                    new ZimmetServisi(Depolar).AyrilabilirMi(p); // Üzerinde eşya kalan personel silinmez.
                    Depolar.Personeller.Sil(p.Id);
                });
        });
        CiktiDugmeleri();
    }

    protected override List<Personel> Verileri() => Depolar.Personeller.HepsiniGetir();

    private void FormAc(Personel? personel)
    {
        using var form = new PersonelForm(Depolar.Departmanlar.HepsiniGetir(), Depolar.Subeler.HepsiniGetir(), personel);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        if (personel is null) Calistir(() => Depolar.Personeller.Ekle(form.Sonuc!));
        else Calistir(() => Depolar.Personeller.Guncelle(form.Sonuc!));
    }
}
