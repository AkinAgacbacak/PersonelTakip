using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;
using PersonelTakip.UI.Formlar;

namespace PersonelTakip.UI.Moduller;

[System.ComponentModel.DesignerCategory("Code")]
public class KullaniciModulu : ListeModulu<Kullanici>
{
    public override string Baslik => "Kullanıcılar";

    public override string Simge => Simgeler.Kilit;

    public KullaniciModulu(Depolar depolar, Kullanici oturum) : base(depolar)
    {
        var servis = new KullaniciServisi(depolar.Kullanicilar);

        Kolon("KullaniciAdi", "Kullanıcı Adı");
        Kolon("Rol", "Rol");
        Kolon("Personel.AdSoyad", "Personel");

        UstDugme("Ekle", () =>
        {
            using var form = new KullaniciForm(servis, Depolar.Personeller.HepsiniGetir());
            if (form.ShowDialog(this) == DialogResult.OK) Yenile();
        }, DugmeTuru.Ana);
        SatirIslemi("Şifre Sıfırla", k =>
        {
            using var form = new SifreForm(servis, k, eskiSor: false);
            form.ShowDialog(this);
        });
        SatirIslemi("Sil", k =>
        {
            if (Mesaj.Sil(this, $"{k.KullaniciAdi} silinsin mi?")) Calistir(() => servis.Sil(k, oturum));
        });
    }

    protected override List<Kullanici> Verileri() => Depolar.Kullanicilar.HepsiniGetir();
}
