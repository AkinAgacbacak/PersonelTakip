using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Formlar;

[System.ComponentModel.DesignerCategory("Code")]
public class DemirbasForm : DuzenlemeFormu
{
    private readonly Demirbas? _eski;
    private readonly TextEdit _ad;
    private readonly ComboBoxEdit _tur;
    private readonly TextEdit _seriNo;
    private readonly SpinEdit _deger;
    private readonly ComboBoxEdit _durum;

    public Demirbas Sonuc { get; private set; } = null!;

    public DemirbasForm(Demirbas? demirbas) : base("Demirbaş", 300)
    {
        _eski = demirbas;
        Gorunum(Simgeler.Cihaz, Tema.AnaRenk, "Personele teslim edilebilecek şirket eşyası.", demirbas is null ? "Yeni Demirbaş" : demirbas.Ad);
        _ad = Alan("Ad", new TextEdit { Text = demirbas?.Ad ?? "" });
        _ad.Properties.MaxLength = 100;
        _tur = Alan("Tür", EnumKutusu<DemirbasTuru>(demirbas?.Tur ?? DemirbasTuru.Bilgisayar));
        _seriNo = Alan("Seri no", new TextEdit { Text = demirbas?.SeriNo ?? "" });
        _seriNo.Properties.MaxLength = 50;
        _deger = Alan("Değer (TL)", new SpinEdit());
        _deger.Properties.MinValue = 0;
        _deger.Properties.MaxValue = 100_000_000;
        _deger.EditValue = demirbas?.Deger ?? 0m;
        _deger.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _deger.Properties.DisplayFormat.FormatString = "n2";
        // Zimmetli olma durumu yalnızca zimmet verilerek ve iade alınarak değişir.
        _durum = Alan("Durum", EnumKutusu<DemirbasDurumu>(demirbas?.Durum ?? DemirbasDurumu.Depoda));
        _durum.Properties.Items.Remove(DemirbasDurumu.Zimmetli);
        _durum.Enabled = demirbas?.Durum != DemirbasDurumu.Zimmetli;
        if (!_durum.Enabled) _durum.EditValue = DemirbasDurumu.Zimmetli;
    }

    internal static ComboBoxEdit EnumKutusu<T>(T secili) where T : struct, Enum
    {
        var kutu = new ComboBoxEdit();
        kutu.EnumDoldur<T>();
        kutu.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        kutu.EditValue = secili;
        return kutu;
    }

    protected override void SonucuOlustur() => Sonuc = new Demirbas
    {
        Id = _eski?.Id ?? 0, Ad = _ad.Text, Tur = (DemirbasTuru)_tur.EditValue, SeriNo = _seriNo.Text.Trim(),
        Deger = _deger.Value, Durum = (DemirbasDurumu)_durum.EditValue
    };
}

/// <summary>Depodaki bir demirbaşı personele teslim eder.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class ZimmetForm : DuzenlemeFormu
{
    private readonly LookUpEdit _demirbas;
    private readonly LookUpEdit _personel;
    private readonly DateEdit _tarih;
    private readonly TextEdit _aciklama;

    public (Demirbas Demirbas, Personel Personel, DateTime Tarih, string Aciklama) Sonuc { get; private set; }

    public ZimmetForm(List<Demirbas> depodakiler, List<Personel> personeller, Demirbas? secili = null, Personel? personel = null)
        : base("Zimmet Ver", 300, "Teslim Et")
    {
        Gorunum(Simgeler.Cihaz, Tema.AnaRenk, "Teslimden sonra tutanağı yazdırıp imzalatın.");
        _demirbas = Alan("Demirbaş", Secim(depodakiler, "Demirbaş", "Depodaki demirbaşı seçin"));
        if (secili is not null) _demirbas.EditValue = secili.Id;
        _personel = Alan("Personel", PersonelSecimi(personeller));
        if (personel is not null) _personel.EditValue = personel.Id;
        _tarih = Alan("Teslim tarihi", new DateEdit { DateTime = DateTime.Today });
        _aciklama = Alan("Açıklama", new TextEdit());
        _aciklama.Properties.MaxLength = 500;
    }

    protected override void SonucuOlustur()
    {
        var demirbas = _demirbas.GetSelectedDataRow() as Demirbas ?? throw new IsKuraliException("Demirbaş seçin.");
        Sonuc = (demirbas, Secilen(_personel), _tarih.DateTime, _aciklama.Text);
    }
}

[System.ComponentModel.DesignerCategory("Code")]
public class IadeForm : DuzenlemeFormu
{
    private readonly DateEdit _tarih;
    private readonly CheckEdit _arizali;

    public (DateTime Tarih, bool Arizali) Sonuc { get; private set; }

    public IadeForm(Zimmet zimmet) : base("İade Al", 220, "İade Al")
    {
        Gorunum(Simgeler.Cihaz, Tema.AnaRenk, $"{zimmet.AdSoyad} · {zimmet.VerisTarihi:dd.MM.yyyy} tarihinde verildi.", zimmet.DemirbasAdi);
        _tarih = Alan("İade tarihi", new DateEdit { DateTime = DateTime.Today });
        _arizali = Alan("Durum", new CheckEdit { Text = "Arızalı teslim alındı" });
    }

    protected override void SonucuOlustur() => Sonuc = (_tarih.DateTime, _arizali.Checked);
}
