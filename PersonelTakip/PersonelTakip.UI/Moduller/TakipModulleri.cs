using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;
using PersonelTakip.UI.Formlar;

namespace PersonelTakip.UI.Moduller;

[System.ComponentModel.DesignerCategory("Code")]
public class MesaiModulu : ListeModulu<Mesai>
{
    public override string Baslik => "Mesai";

    public override string Simge => Simgeler.Kronometre;

    public MesaiModulu(Depolar depolar, bool yonetebilir) : base(depolar)
    {
        var servis = new MesaiServisi(depolar);
        Kolon("Personel.AdSoyad", "Personel");
        Kolon("Gun", "Gün", "dd.MM.yyyy");
        Kolon("Saat", "Saat", "n2", toplam: true);
        // Puantajlı türlerde mesai kazancın içindedir; ayrı ücret yazılmaz.
        Hesapli("Ucret", "Tahmini Ücret (TL)", m => m.Personel.FazlaMesaiUcreti(m.Dakika) is var u and > 0 ? u : (decimal?)null, "n2", toplam: true);
        Kolon("Aciklama", "Açıklama");
        Kolon("Durum", "Durum");
        Suzgec("Departman", m => m.Personel.Departman?.Ad);

        UstDugme("Ekle", () =>
        {
            using var form = new MesaiForm(Depolar.Personeller.HepsiniGetir());
            if (form.ShowDialog(this) == DialogResult.OK) Calistir(() => servis.Ekle(form.Sonuc));
        }, DugmeTuru.Ana);
        if (yonetebilir)
        {
            UstDugme("Puantajdan Al", () => Calistir(() =>
            {
                var sayi = servis.PuantajdanAktar(DateTime.Today.AddDays(-31), DateTime.Today, DateTime.Now);
                Mesaj.Basari(this, "Mesai", $"Son 31 günden {sayi} mesai kaydı eklendi.");
            }));
            SatirdaDugme("Onayla", DugmeTuru.Ana, m => m.Durum == OnayDurumu.Bekliyor, m => Calistir(() => servis.Onayla(m)));
            SatirdaDugme("Reddet", DugmeTuru.Tehlike, m => m.Durum == OnayDurumu.Bekliyor, m => Calistir(() => servis.Reddet(m)));
        }
        SatirIslemi("Sil", m =>
        {
            if (Mesaj.Sil(this, "Mesai kaydı silinsin mi?")) Calistir(() => Depolar.Mesailer.Sil(m.Id));
        });
        CiktiDugmeleri();
    }

    protected override List<Mesai> Verileri() => Depolar.Mesailer.HepsiniGetir();
}

[System.ComponentModel.DesignerCategory("Code")]
public class SupheModulu : ListeModulu<GirisCikis>
{
    public override string Baslik => "Şüpheli İşlemler";

    public override string Simge => Simgeler.Uyari;

    public SupheModulu(Depolar depolar) : base(depolar)
    {
        Kolon("Personel.AdSoyad", "Personel");
        Kolon("Giris", "Giriş", "dd.MM.yyyy HH:mm");
        Kolon("Cikis", "Çıkış", "dd.MM.yyyy HH:mm");
        Kolon("Yontem", "Yöntem");
        Kolon("Suphe", "Neden");
        SatirdaDugme("İncelendi", DugmeTuru.Ana, _ => true, k =>
        {
            if (Mesaj.Onay(this, "Şüphe işareti kaldırılsın mı? Giriş-çıkış kaydı kalır."))
                Calistir(() => { k.SupheTemizle(); Depolar.GirisCikislar.Guncelle(k); });
        });
        CiktiDugmeleri();
    }

    protected override List<GirisCikis> Verileri() => Depolar.GirisCikislar.HepsiniGetir().Where(k => k.Suphe != "").ToList();
}
