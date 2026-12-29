using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Formlar;

[System.ComponentModel.DesignerCategory("Code")]
public class KullaniciForm : DuzenlemeFormu
{
    private readonly KullaniciServisi _servis;
    private readonly TextEdit _ad;
    private readonly ComboBoxEdit _rol;
    private readonly LookUpEdit _personel;
    private readonly TextEdit _sifre;
    private readonly TextEdit _tekrar;

    /// <param name="roller">Oturumdaki kişinin verebileceği roller (bkz. YetkiProfili.Verebilecegi).</param>
    public KullaniciForm(KullaniciServisi servis, List<Personel> personeller, IReadOnlyList<Rol> roller) : base("Yeni Kullanıcı", 290)
    {
        Gorunum(Simgeler.Kilit, Tema.AnaRenk, "Uygulamaya girebilecek bir hesap oluşturun.");
        _servis = servis;
        _ad = Alan("Kullanıcı adı", new TextEdit());
        _ad.Properties.MaxLength = 50;
        _rol = Alan("Rol", new ComboBoxEdit());
        _rol.EnumDoldur<Rol>();
        foreach (var r in Enum.GetValues<Rol>().Where(r => !roller.Contains(r))) _rol.Properties.Items.Remove(r);
        _rol.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _personel = Alan("Personel", PersonelSecimi(personeller));
        _rol.EditValueChanged += (_, _) => _personel.Enabled = !Equals(_rol.EditValue, Rol.Yonetici);
        _rol.EditValue = Rol.Personel;
        _sifre = Alan("Şifre", SifreAlani());
        _tekrar = Alan("Şifre tekrar", SifreAlani());
    }

    protected override void SonucuOlustur()
    {
        SifreForm.AyniMi(_sifre.Text, _tekrar.Text);
        var rol = (Rol)_rol.EditValue;
        _servis.Ekle(new Kullanici(_ad.Text, rol, rol == Rol.Yonetici ? null : Secilen(_personel)), _sifre.Text,
            gecici: rol != Rol.Yonetici); // personel kendi şifresini ilk girişte belirler
    }
}
