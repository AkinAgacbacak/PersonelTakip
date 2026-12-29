using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Formlar;

[System.ComponentModel.DesignerCategory("Code")]
public class GirisCikisForm : DuzenlemeFormu
{
    private readonly LookUpEdit _personel;
    private readonly DateEdit _gun;
    private readonly TimeEdit _giris;
    private readonly TimeEdit _cikis;
    private readonly SpinEdit _mola;

    public GirisCikis? Sonuc { get; private set; }

    public GirisCikisForm(List<Personel> personeller) : base("Elle Giriş-Çıkış", 290)
    {
        Gorunum(Simgeler.Giris, Tema.AnaRenk, "Unutulan giriş veya çıkışı elle kaydedin.");
        _personel = Alan("Personel", PersonelSecimi(personeller));
        _gun = Alan("Gün", new DateEdit { DateTime = DateTime.Today });
        _giris = Alan("Giriş saati", SaatAlani(9));
        _cikis = Alan("Çıkış saati", SaatAlani(18));
        _mola = Alan("Mola (dakika)", SayiAlani(0, 0, 600));
    }

    protected override void SonucuOlustur()
    {
        var gun = _gun.DateTime.Date;
        var giris = gun + _giris.Time.TimeOfDay;
        var cikis = gun + _cikis.Time.TimeOfDay;
        if (cikis <= giris) cikis = cikis.AddDays(1); // Gece vardiyası ertesi gün biter.
        Sonuc = new GirisCikis(Secilen(_personel), giris, cikis, (int)_mola.Value);
    }
}
