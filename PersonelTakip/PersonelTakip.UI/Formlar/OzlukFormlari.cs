using System.IO;
using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Formlar;

[System.ComponentModel.DesignerCategory("Code")]
public class OzlukForm : DuzenlemeFormu
{
    private readonly Personel _personel;
    private readonly TextEdit _tc;
    private readonly DateEdit _dogum;
    private readonly TextEdit _telefon;
    private readonly TextEdit _eposta;
    private readonly MemoEdit _adres;
    private readonly TextEdit _acilKisi;
    private readonly TextEdit _acilTelefon;

    public Ozluk Sonuc { get; private set; } = null!;

    public OzlukForm(Personel personel, Ozluk? ozluk) : base("Özlük Bilgileri", 460)
    {
        _personel = personel;
        Gorunum(Simgeler.Kisiler, Tema.AnaRenk, "TC kimlik no ve belgeler yalnızca yöneticiye görünür.", personel.AdSoyad);
        Ust.Avatar = personel.AdSoyad;
        _tc = Alan("TC kimlik no", Metin(ozluk?.TcKimlikNo, 11));
        _tc.Properties.MaskSettings.Set("MaskManagerType", typeof(DevExpress.Data.Mask.RegExpMaskManager));
        _tc.Properties.MaskSettings.Set("mask", @"\d{0,11}");
        _dogum = Alan("Doğum tarihi", new DateEdit { EditValue = ozluk?.DogumTarihi });
        _dogum.Properties.MaxValue = DateTime.Today;
        _telefon = Alan("Telefon", Metin(ozluk?.Telefon, 30));
        _eposta = Alan("E-posta", Metin(ozluk?.Eposta, 100));
        _adres = Alan("Adres", new MemoEdit { Text = ozluk?.Adres ?? "", Height = 56 });
        _adres.Properties.MaxLength = 300;
        _acilKisi = Alan("Acil durumda aranacak kişi", Metin(ozluk?.AcilKisi, 100));
        _acilTelefon = Alan("Acil durum telefonu", Metin(ozluk?.AcilTelefon, 30));
    }

    private static TextEdit Metin(string? deger, int enCok)
    {
        var alan = new TextEdit { Text = deger ?? "" };
        alan.Properties.MaxLength = enCok;
        return alan;
    }

    protected override void SonucuOlustur()
    {
        var eposta = _eposta.Text.Trim();
        if (eposta != "" && !System.Net.Mail.MailAddress.TryCreate(eposta, out _))
            throw new IsKuraliException("E-posta adresi geçersiz.");
        Sonuc = new Ozluk
        {
            Personel = _personel, TcKimlikNo = _tc.Text, DogumTarihi = _dogum.EditValue is null ? null : _dogum.DateTime.Date,
            Telefon = _telefon.Text.Trim(), Eposta = eposta, Adres = _adres.Text.Trim(), AcilKisi = _acilKisi.Text.Trim(),
            AcilTelefon = _acilTelefon.Text.Trim()
        };
    }
}

/// <summary>Dosya seçip personelin özlük dosyasına ekler.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class BelgeForm : DuzenlemeFormu
{
    private readonly LookUpEdit _personel;
    private readonly ComboBoxEdit _tur;
    private readonly ButtonEdit _dosya;
    private readonly DateEdit _bitis;
    private readonly TextEdit _aciklama;

    public (Personel Personel, BelgeTuru Tur, string Yol, DateTime? Bitis, string Aciklama) Sonuc { get; private set; }

    public BelgeForm(List<Personel> personeller, Personel? secili) : base("Belge Ekle", 360, "Ekle")
    {
        Gorunum(Simgeler.Rapor, Tema.AnaRenk, "En çok 10 MB. Bitiş tarihi yaklaşınca yöneticiye bildirim düşer.");
        _personel = Alan("Personel", PersonelSecimi(personeller));
        if (secili is not null) _personel.EditValue = secili.Id;
        _tur = Alan("Belge türü", DemirbasForm.EnumKutusu(BelgeTuru.Sozlesme));
        _dosya = Alan("Dosya", new ButtonEdit());
        _dosya.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _dosya.Properties.NullText = "Seçmek için tıklayın";
        _dosya.Click += (_, _) => DosyaSec();
        _dosya.ButtonClick += (_, _) => DosyaSec();
        _bitis = Alan("Bitiş tarihi (varsa)", new DateEdit { EditValue = null });
        _bitis.Properties.NullText = "Süresiz";
        _bitis.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        _aciklama = Alan("Açıklama", new TextEdit());
        _aciklama.Properties.MaxLength = 500;
    }

    private void DosyaSec()
    {
        using var pencere = new XtraOpenFileDialog
        {
            Filter = "Belgeler|*.pdf;*.jpg;*.jpeg;*.png;*.docx;*.doc;*.xlsx|Tüm dosyalar|*.*", Title = "Belge seçin"
        };
        if (pencere.ShowDialog(this) == DialogResult.OK) _dosya.EditValue = pencere.FileName;
    }

    protected override void SonucuOlustur()
    {
        var yol = _dosya.EditValue as string ?? throw new IsKuraliException("Dosya seçin.");
        if (new FileInfo(yol).Length > PersonelBelgesi.EnBuyukBoyut) throw new IsKuraliException("Dosya 10 MB'tan büyük olamaz.");
        Sonuc = (Secilen(_personel), (BelgeTuru)_tur.EditValue, yol, _bitis.EditValue is null ? null : _bitis.DateTime.Date, _aciklama.Text);
    }
}
