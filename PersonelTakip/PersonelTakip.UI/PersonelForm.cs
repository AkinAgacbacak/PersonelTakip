using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using PersonelTakip.Core;

namespace PersonelTakip.UI;

public partial class PersonelForm : XtraForm
{
    private readonly int _id;
    private readonly byte[]? _qrAnahtar;
    private readonly bool _duzenleme;

    /// <summary>Kaydet'e basılınca oluşan personel; iptal edilirse null.</summary>
    public Personel? Sonuc { get; private set; }

    public PersonelForm()
    {
        InitializeComponent();
        BackColor = Tema.Kart;
        btnKaydet.Tur = Tasarim.DugmeTuru.Ana;
        cmbTur.EnumDoldur<PersonelTuru>();
        cmbTur.SelectedIndex = 0;
        dateIseGiris.DateTime = DateTime.Today;

        // 0 yerine boş başlar; yoksa 0'ın önüne 200 yazmak 2000 olur.
        spinUcret.EditValue = null;
        spinMiktar.EditValue = null;
        BasligiGuncelle();
    }

    public PersonelForm(List<Departman> departmanlar, List<Sube> subeler, Personel? personel = null) : this()
    {
        lkpSube.Properties.DataSource = subeler;
        lkpSube.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Şube"));
        lkpDepartman.Properties.DataSource = departmanlar;
        lkpDepartman.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Departman"));
        if (personel is null) return;

        _duzenleme = true;
        _id = personel.Id;
        _qrAnahtar = personel.QrAnahtar;
        lkpSube.EditValue = personel.Sube?.Id;
        cmbTur.EditValue = personel.Tur;
        txtAd.Text = personel.Ad;
        txtSoyad.Text = personel.Soyad;
        lkpDepartman.EditValue = personel.Departman?.Id;
        dateIseGiris.DateTime = personel.IseGirisTarihi;
        spinUcret.Value = personel.BirimUcret;
        if (personel is PuantajliPersonel puantajli)
            spinMiktar.Value = puantajli.Miktar;
        BasligiGuncelle();
    }

    private PersonelTuru SeciliTur => (PersonelTuru)cmbTur.EditValue;

    private void cmbTur_SelectedIndexChanged(object sender, EventArgs e)
    {
        (lblUcret.Text, lblMiktar.Text) = SeciliTur switch
        {
            PersonelTuru.Saatlik => ("Saatlik ücret", "Çalışılan saat"),
            PersonelTuru.Stajyer => ("Günlük ücret", "Çalışılan gün"),
            _ => ("Aylık ücret", "Çalışma miktarı")
        };
        spinMiktar.Enabled = SeciliTur != PersonelTuru.TamZamanli;
        BasligiGuncelle();
    }

    /// <summary>Liste açılmadan da seçili kaydı verir; GetSelectedDataRow form görünmeden boş dönebilir.</summary>
    private static T? Secili<T>(LookUpEdit secim) where T : Varlik =>
        (secim.Properties.DataSource as List<T>)?.Find(v => Equals(v.Id, secim.EditValue));

    private void Bilgi_Degisti(object? sender, EventArgs e) => BasligiGuncelle();

    /// <summary>Başlık yazılan adı, avatarı ve seçilen tür, departman ve şubeyi canlı gösterir.</summary>
    private void BasligiGuncelle()
    {
        var adSoyad = $"{txtAd.Text.Trim()} {txtSoyad.Text.Trim()}".Trim();
        baslik.Avatar = adSoyad;
        baslik.Baslik = adSoyad != "" ? adSoyad : _duzenleme ? "Personeli Düzenle" : "Yeni Personel";
        var parcalar = new[]
        {
            cmbTur.EditValue is PersonelTuru tur ? tur.Metin() : "",
            Secili<Departman>(lkpDepartman)?.Ad ?? "",
            Secili<Sube>(lkpSube) is { } sube ? $"{sube.Ad} şubesi" : ""
        };
        baslik.Aciklama = string.Join(" · ", parcalar.Where(p => p != "").Prepend(_duzenleme ? "Kaydı düzenleniyor" : "Yeni kayıt"));
    }

    private static decimal SayiOku(SpinEdit alan) => alan.EditValue is null ? 0 : alan.Value;

    private void btnKaydet_Click(object sender, EventArgs e)
    {
        try
        {
            var personel = PersonelFabrikasi.Olustur(SeciliTur);
            personel.Id = _id;
            personel.Ad = txtAd.Text;
            personel.Soyad = txtSoyad.Text;
            personel.Departman = lkpDepartman.GetSelectedDataRow() as Departman;
            personel.Sube = lkpSube.GetSelectedDataRow() as Sube;
            if (_qrAnahtar is not null) personel.QrAnahtar = _qrAnahtar; // Düzenleme QR kartı geçersiz kılmasın.
            personel.IseGirisTarihi = dateIseGiris.DateTime.Date;
            personel.BirimUcret = SayiOku(spinUcret);
            if (personel is PuantajliPersonel puantajli)
                puantajli.Miktar = SayiOku(spinMiktar);

            Sonuc = personel;
            DialogResult = DialogResult.OK;
        }
        catch (ArgumentException hata)
        {
            Mesaj.Uyar(this, hata.Message, "Eksik veya hatalı bilgi");
        }
    }
}
