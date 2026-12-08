using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Formlar;

/// <summary>Hesabı olmayan personele geçici şifreli giriş hesabı açar. Şifreyi yönetici yazmaz, uygulama üretir.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class HesapAcForm : DuzenlemeFormu
{
    private readonly KullaniciServisi _servis;
    private readonly Personel _personel;
    private readonly TextEdit _ad;
    private readonly ComboBoxEdit _rol;

    public Kullanici? Kullanici { get; private set; }
    public string? GeciciSifre { get; private set; }

    /// <param name="olusturan">Hesabı açanın rolü; yalnızca onun verebileceği roller listelenir.</param>
    /// <param name="unvan">Özlükteki ünvan; rol buna göre önerilir.</param>
    public HesapAcForm(KullaniciServisi servis, Personel personel, IEnumerable<string> mevcutAdlar, Rol olusturan, string unvan = "")
        : base($"Hesap Aç - {personel.AdSoyad}", 200, "Hesabı Aç")
    {
        Gorunum(Simgeler.Kilit, Tema.AnaRenk, "Geçici şifre otomatik üretilir; personel ilk girişte kendi şifresini belirler.");
        _servis = servis;
        _personel = personel;
        _ad = Alan("Kullanıcı adı", new TextEdit { Text = HesapBilgisi.KullaniciAdiOner(personel.Ad, personel.Soyad, mevcutAdlar) });
        _ad.Properties.MaxLength = 50;
        _rol = Alan("Rol", new ComboBoxEdit());
        var roller = YetkiProfili.Verebilecegi(olusturan);
        _rol.Properties.Items.AddRange(roller.Cast<object>().ToArray());
        _rol.Properties.CustomItemDisplayText += (_, e) => { if (e.Item is Enum d) e.DisplayText = d.Metin(); };
        _rol.Properties.CustomDisplayText += (_, e) => { if (e.Value is Enum d) e.DisplayText = d.Metin(); };
        _rol.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        var oneri = YetkiProfili.Oner(unvan, personel.Departman?.Ad);
        _rol.EditValue = roller.Contains(oneri) ? oneri : Rol.Personel;
        var aciklama = Alan("", new LabelControl { AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.Vertical });
        void Acikla() => aciklama.Text = _rol.EditValue is Rol r ? $"<color=gray>{YetkiProfili.Aciklama(r)}</color>" : "";
        _rol.EditValueChanged += (_, _) => Acikla();
        Acikla();
    }

    protected override void SonucuOlustur()
    {
        var rol = (Rol)_rol.EditValue;
        var kullanici = new Kullanici(_ad.Text.Trim(), rol, _personel);
        var sifre = HesapBilgisi.GeciciSifre();
        _servis.Ekle(kullanici, sifre, gecici: true);
        (Kullanici, GeciciSifre) = (kullanici, sifre);
    }
}
