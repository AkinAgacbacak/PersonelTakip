using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Formlar;

[System.ComponentModel.DesignerCategory("Code")]
public class SubeForm : DuzenlemeFormu
{
    private readonly Sube _sube;
    private readonly TextEdit _ad;
    private readonly SpinEdit _enlem;
    private readonly SpinEdit _boylam;
    private readonly SpinEdit _yaricap;

    /// <summary>Yeni nesne döner; iptal edilirse listedeki nesne değişmemiş olur.</summary>
    public Sube Sonuc { get; private set; } = null!;

    public SubeForm(Sube? sube) : base("Şube", 250)
    {
        Gorunum(Simgeler.Konum, Tema.AnaRenk, "Giriş-çıkışın yapılacağı yer ve izinli uzaklık.", sube is null ? "Yeni Şube" : sube.Ad);
        _sube = sube ?? new Sube();
        _ad = Alan("Şube adı", new TextEdit { Text = _sube.Ad });
        _ad.Properties.MaxLength = 50;
        _enlem = Alan("Enlem", KonumAlani(_sube.Konum?.Enlem, 90));
        _boylam = Alan("Boylam", KonumAlani(_sube.Konum?.Boylam, 180));
        _yaricap = Alan("İzinli uzaklık (m)", SayiAlani(_sube.YaricapMetre, 10, 100_000));

        var konum = new Dugme("Bu bilgisayarın konumunu al");
        konum.Click += async (_, _) =>
        {
            konum.Enabled = false;
            var yer = await Donanim.KonumAl();
            if (IsDisposed) return;
            konum.Enabled = true;
            if (yer is null) { Mesaj.Uyar(this, "Konum alınamadı. Windows konum ayarını kontrol edin."); return; }
            _enlem.EditValue = Math.Round((decimal)yer.Enlem, 6);
            _boylam.EditValue = Math.Round((decimal)yer.Boylam, 6);
        };
        AltSatir("Konum boşsa konum doğrulaması yapılmaz", konum);
    }

    protected override void SonucuOlustur()
    {
        if (_enlem.EditValue is null != _boylam.EditValue is null)
            throw new IsKuraliException("Enlem ve boylamı birlikte girin veya ikisini de boş bırakın.");
        Sonuc = new Sube
        {
            Id = _sube.Id, QrAnahtar = _sube.QrAnahtar, Ad = _ad.Text, YaricapMetre = (int)_yaricap.Value,
            Konum = _enlem.EditValue is null ? null : new Konum((double)_enlem.Value, (double)_boylam.Value)
        };
    }

    private static SpinEdit KonumAlani(double? deger, int sinir)
    {
        var alan = new SpinEdit();
        alan.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
        alan.Properties.MinValue = -sinir;
        alan.Properties.MaxValue = sinir;
        alan.Properties.MaskSettings.Set("mask", "n6");
        alan.EditValue = deger is { } d ? (decimal)d : null;
        return alan;
    }
}

[System.ComponentModel.DesignerCategory("Code")]
public class VardiyaForm : DuzenlemeFormu
{
    private static readonly HaftaGunleri[] Gunler =
    [
        HaftaGunleri.Pazartesi, HaftaGunleri.Sali, HaftaGunleri.Carsamba, HaftaGunleri.Persembe,
        HaftaGunleri.Cuma, HaftaGunleri.Cumartesi, HaftaGunleri.Pazar
    ];

    private readonly int _id;
    private readonly TextEdit _ad;
    private readonly TimeEdit _baslangic;
    private readonly TimeEdit _bitis;
    private readonly SpinEdit _mola;
    private readonly SpinEdit _tolerans;
    private readonly CheckedComboBoxEdit _gunler;

    public Vardiya Sonuc { get; private set; } = null!;

    public VardiyaForm(Vardiya? vardiya) : base("Vardiya", 310)
    {
        Gorunum(Simgeler.Saat, Tema.AnaRenk, "Çalışma saatleri, mola, tolerans ve günler.", vardiya is null ? "Yeni Vardiya" : vardiya.Ad);
        var v = vardiya ?? new Vardiya();
        _id = v.Id;
        _ad = Alan("Vardiya adı", new TextEdit { Text = v.Ad });
        _ad.Properties.MaxLength = 50;
        _baslangic = Alan("Başlangıç", SaatAlani(v.Baslangic.TotalHours));
        _bitis = Alan("Bitiş", SaatAlani(v.Bitis.TotalHours));
        _mola = Alan("Mola (dakika)", SayiAlani(v.MolaDakika, 0, 480));
        _tolerans = Alan("Gecikme toleransı (dakika)", SayiAlani(v.ToleransDakika, 0, 120));
        _gunler = Alan("Günler", new CheckedComboBoxEdit());
        _gunler.Properties.SelectAllItemCaption = "(Hepsi)";
        foreach (var g in Gunler) _gunler.Properties.Items.Add(g, g.Metin(), v.Gunler.HasFlag(g) ? CheckState.Checked : CheckState.Unchecked, true);
    }

    protected override void SonucuOlustur()
    {
        var v = new Vardiya
        {
            Id = _id, Ad = _ad.Text, Baslangic = _baslangic.Time.TimeOfDay, Bitis = _bitis.Time.TimeOfDay,
            MolaDakika = (int)_mola.Value, ToleransDakika = (int)_tolerans.Value,
            Gunler = _gunler.Properties.Items.GetCheckedValues().Cast<HaftaGunleri>().Aggregate(HaftaGunleri.Yok, (a, b) => a | b)
        };
        v.Dogrula();
        Sonuc = v;
    }
}

[System.ComponentModel.DesignerCategory("Code")]
public class AtamaForm : DuzenlemeFormu
{
    private readonly LookUpEdit _personel;
    private readonly LookUpEdit _vardiya;
    private readonly DateEdit _baslangic;
    private readonly DateEdit _bitis;

    public VardiyaAtama Sonuc { get; private set; } = null!;

    /// <param name="personel">Verilirse kişi seçili gelir (listeden "Yeni Vardiya" ile açılınca).</param>
    /// <param name="baslangic">Verilmezse bugün.</param>
    public AtamaForm(List<Personel> personeller, List<Vardiya> vardiyalar, Personel? personel = null, DateTime? baslangic = null)
        : base("Vardiya Atama", 240)
    {
        Gorunum(Simgeler.Vardiya, Tema.AnaRenk, personel is null
            ? "Personele belirli tarihler için vardiya verin."
            : "Süren ataması varsa yeni başlangıçtan bir gün önce biter.", personel?.AdSoyad);
        _personel = Alan("Personel", PersonelSecimi(personeller));
        if (personel is not null) _personel.EditValue = personel.Id;
        _vardiya = Alan("Vardiya", Secim(vardiyalar, "Vardiya"));
        _baslangic = Alan("Başlangıç", new DateEdit { DateTime = baslangic ?? DateTime.Today });
        _bitis = Alan("Bitiş (boş: süresiz)", new DateEdit { EditValue = null });
    }

    protected override void SonucuOlustur() => Sonuc = new VardiyaAtama(Secilen(_personel),
        _vardiya.GetSelectedDataRow() as Vardiya ?? throw new IsKuraliException("Vardiya seçin."),
        _baslangic.DateTime, _bitis.EditValue as DateTime?);
}

[System.ComponentModel.DesignerCategory("Code")]
public class MesaiForm : DuzenlemeFormu
{
    private readonly LookUpEdit _personel;
    private readonly DateEdit _gun;
    private readonly SpinEdit _dakika;
    private readonly TextEdit _aciklama;

    public Mesai Sonuc { get; private set; } = null!;

    public MesaiForm(List<Personel> personeller) : base("Fazla Mesai", 240)
    {
        Gorunum(Simgeler.Kronometre, Tema.AnaRenk, "Onaylanan mesai bordroya eklenir.");
        _personel = Alan("Personel", PersonelSecimi(personeller));
        _gun = Alan("Gün", new DateEdit { DateTime = DateTime.Today });
        _dakika = Alan("Süre (dakika)", SayiAlani(60, 1, 1440));
        _aciklama = Alan("Açıklama", new TextEdit());
        _aciklama.Properties.MaxLength = 200;
    }

    protected override void SonucuOlustur() =>
        Sonuc = new Mesai(Secilen(_personel), _gun.DateTime, (int)_dakika.Value, _aciklama.Text.Trim());
}
