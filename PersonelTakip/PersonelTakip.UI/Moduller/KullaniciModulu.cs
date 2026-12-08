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
        Kolon("Personel.Departman.Ad", "Departman");
        Kolon("Personel.Sube.Ad", "Şube");
        Suzgec("Rol", k => k.Rol.Metin());

        UstDugme("Ekle", () =>
        {
            using var form = new KullaniciForm(servis, Depolar.Personeller.HepsiniGetir(),
                oturum.Rol == Rol.Yonetici ? [Rol.Yonetici, .. YetkiProfili.Verebilecegi(Rol.Yonetici)] : YetkiProfili.Verebilecegi(oturum.Rol));
            if (form.ShowDialog(this) == DialogResult.OK) Yenile();
        }, DugmeTuru.Ana);
        SatirIslemi("Şifre Sıfırla", k =>
        {
            if (!Mesaj.Onay(this, $"{k.KullaniciAdi} için yeni geçici şifre üretilsin mi? Eski şifre geçersiz olur; kullanıcı ilk girişte kendi şifresini belirler.", "Şifre Üret")) return;
            var sifre = HesapBilgisi.GeciciSifre();
            Calistir(() =>
            {
                servis.SifreSifirla(k, sifre, gecici: true);
                HesapKarti.Goster(this, k, sifre);
            });
        });
        SatirIslemi("Sil", k =>
        {
            if (Mesaj.Sil(this, $"{k.KullaniciAdi} silinsin mi?")) Calistir(() => servis.Sil(k, oturum));
        });
    }

    protected override List<Kullanici> Verileri() => Depolar.Kullanicilar.HepsiniGetir();
}
