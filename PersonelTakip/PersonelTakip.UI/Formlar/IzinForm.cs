using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Formlar;

[System.ComponentModel.DesignerCategory("Code")]
public class IzinForm : DuzenlemeFormu
{
    private readonly LookUpEdit _personel;
    private readonly ComboBoxEdit _tur;
    private readonly DateEdit _baslangic;
    private readonly DateEdit _bitis;
    private readonly TimeEdit _basSaat;
    private readonly TimeEdit _bitSaat;
    private readonly TextEdit _aciklama;

    public Izin? Sonuc { get; private set; }

    public IzinForm(List<Personel> personeller) : base("İzin Talebi", 370)
    {
        Gorunum(Simgeler.Ucak, Tema.AnaRenk, "Talep, yönetici onayından sonra puantaja işlenir.");
        _personel = Alan("Personel", PersonelSecimi(personeller));
        _tur = Alan("İzin türü", new ComboBoxEdit());
        _tur.EnumDoldur<IzinTuru>();
        _tur.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _tur.SelectedIndex = 0;
        _baslangic = Alan("Başlangıç", new DateEdit { DateTime = DateTime.Today });
        _bitis = Alan("Bitiş", new DateEdit { DateTime = DateTime.Today });
        _basSaat = Alan("Başlangıç saati", SaatAlani(9));
        _bitSaat = Alan("Bitiş saati", SaatAlani(11));
        _tur.EditValueChanged += (_, _) => TureGoreAyarla();
        TureGoreAyarla();
        _aciklama = Alan("Açıklama", new TextEdit());
        _aciklama.Properties.MaxLength = 200;
    }

    /// <summary>Saatlik izin tek gündür; diğer türlerde saat sorulmaz.</summary>
    private void TureGoreAyarla()
    {
        var saatlik = Equals(_tur.EditValue, IzinTuru.Saatlik);
        _basSaat.Enabled = _bitSaat.Enabled = saatlik;
        _bitis.Enabled = !saatlik;
    }

    protected override void SonucuOlustur()
    {
        Sonuc = Izin.Olustur((IzinTuru)_tur.EditValue, Secilen(_personel), _baslangic.DateTime, _bitis.DateTime,
            basSaat: _basSaat.Time.TimeOfDay, bitSaat: _bitSaat.Time.TimeOfDay);
        Sonuc.Aciklama = _aciklama.Text.Trim();
    }
}
