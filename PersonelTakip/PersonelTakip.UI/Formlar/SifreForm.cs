using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Formlar;

/// <summary>Şifre değiştirme. Yönetici başkasının şifresini sıfırlarken eski şifre sorulmaz.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class SifreForm : DuzenlemeFormu
{
    private readonly KullaniciServisi _servis;
    private readonly Kullanici _kullanici;
    private readonly TextEdit? _eski;
    private readonly TextEdit _yeni;
    private readonly TextEdit _tekrar;

    public SifreForm(KullaniciServisi servis, Kullanici kullanici, bool eskiSor)
        : base($"Şifre - {kullanici.KullaniciAdi}", 220)
    {
        Gorunum(Simgeler.Kilit, Tema.AnaRenk, $"En az {Kullanici.EnAzSifreUzunlugu} karakter.", $"Şifre: {kullanici.KullaniciAdi}");
        _servis = servis;
        _kullanici = kullanici;
        if (eskiSor) _eski = Alan("Eski şifre", SifreAlani());
        _yeni = Alan("Yeni şifre", SifreAlani());
        _tekrar = Alan("Yeni şifre tekrar", SifreAlani());
    }

    public static void AyniMi(string sifre, string tekrar)
    {
        if (sifre != tekrar) throw new IsKuraliException("Şifreler aynı değil.");
    }

    protected override void SonucuOlustur()
    {
        AyniMi(_yeni.Text, _tekrar.Text);
        if (_eski is null) _servis.SifreSifirla(_kullanici, _yeni.Text);
        else _servis.SifreDegistir(_kullanici, _eski.Text, _yeni.Text);
    }
}
