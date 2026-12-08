using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Mask;
using DevExpress.XtraLayout;
using DevExpress.XtraLayout.Utils;
using DevExpress.XtraWizard;
using PersonelTakip.Core;

namespace PersonelTakip.UI.Formlar;

/// <summary>
/// Yeni personeli adım adım kaydeder: kimlik, iletişim, görev, ücret, evraklar, giriş hesabı ve özet.
/// Her "İleri"de o adım denetlenir; "Kaydet" bütün bilgileri <see cref="PersonelKayitServisi"/> ile birlikte yazar.
/// Kurgu ve kaynaklar: docs/yeni-personel-kaydi.md
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
public class YeniPersonelSihirbazi : XtraForm
{
    private readonly Depolar _depolar;
    private readonly PersonelKayitServisi _servis;
    private readonly WizardControl _sihirbaz = new() { Dock = DockStyle.Fill };

    // Kimlik
    private readonly TextEdit _ad = new(), _soyad = new(), _tc = new();
    private readonly DateEdit _dogum = new();
    private readonly ComboBoxEdit _cinsiyet = new();
    // İletişim
    private readonly TextEdit _telefon = new(), _eposta = new(), _acilKisi = new(), _acilTelefon = new();
    private readonly MemoEdit _adres = new();
    private readonly ComboBoxEdit _yakinlik = new();
    // Görev
    private readonly ComboBoxEdit _tur = new();
    private readonly LookUpEdit _departman, _sube, _vardiya;
    private readonly TextEdit _unvan = new(), _meslekKodu = new();
    private readonly DateEdit _giris = new();
    // Ücret
    private readonly SpinEdit _ucret = new(), _miktar = new();
    private readonly TextEdit _iban = new();
    private readonly LabelControl _ucretNotu = Not("");
    // Evraklar
    private readonly CheckedListBoxControl _evraklar = new() { CheckOnClick = true };
    // Hesap
    private readonly CheckEdit _hesapAc = new() { Text = "Uygulamaya giriş hesabı aç", Checked = true };
    private readonly ComboBoxEdit _rol = new();
    private readonly TextEdit _kullaniciAdi = new();
    private bool _kullaniciAdiElle;
    // Özet
    private readonly LabelControl _ozet = new() { AutoSizeMode = LabelAutoSizeMode.Vertical, AllowHtmlString = true, Dock = DockStyle.Top };
    private readonly XtraScrollableControl _ozetKutu = new() { AutoScroll = true };

    /// <summary>Kaydedilince dolar.</summary>
    public PersonelKaydiSonucu? Sonuc { get; private set; }

    private readonly IReadOnlyList<Rol> _roller;
    private readonly LabelControl _rolAciklama = Not("");
    private bool _rolElle;

    /// <param name="oturum">Verilebilecek roller ve hesap açma izni buradan gelir (şube müdürü yalnızca personel/vardiya amiri verir).</param>
    public YeniPersonelSihirbazi(Depolar depolar, Kullanici oturum)
    {
        _depolar = depolar;
        _roller = oturum.Var(Yetki.HesapYonet) ? YetkiProfili.Verebilecegi(oturum.Rol) : [];
        _servis = new PersonelKayitServisi(depolar, oturum);
        Text = "Yeni Personel";
        ClientSize = new Size(640, 560);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;

        _departman = Secim(depolar.Departmanlar.HepsiniGetir(), "Departman", "Seçin");
        _sube = Secim(depolar.Subeler.HepsiniGetir(), "Şube", "Seçin");
        // Şube müdürü yalnızca kendi şubesini görür; tek seçenek varsa baştan seçili gelir.
        if (depolar.Subeler.HepsiniGetir() is [var tekSube]) _sube.EditValue = tekSube.Id;
        _vardiya = Secim(depolar.Vardiyalar.HepsiniGetir(), "Vardiya", "Sonra atanacak");
        AlanlariHazirla();

        _sihirbaz.WizardStyle = WizardStyle.WizardAero;
        _sihirbaz.Text = "Yeni Personel";
        _sihirbaz.NextText = "İleri >";
        _sihirbaz.PreviousText = "< Geri";
        _sihirbaz.CancelText = "İptal";
        _sihirbaz.FinishText = "Kaydet";
        _sihirbaz.Pages.AddRange([
            Sayfa("Kimlik bilgileri", "Nüfus cüzdanındaki gibi yazın. TC kimlik numarası SGK bildirgesi için gerekir.",
                ("Ad", _ad, false), ("Soyad", _soyad, false), ("TC kimlik no", _tc, false), ("Doğum tarihi", _dogum, false),
                ("Cinsiyet", _cinsiyet, false)),
            Sayfa("İletişim", "Acil durumda aranacak kişiyi mutlaka alın.",
                ("Cep telefonu", _telefon, false), ("E-posta", _eposta, false), ("Adres", _adres, true),
                ("Acil durum kişisi", _acilKisi, false), ("Yakınlığı", _yakinlik, false), ("Acil durum telefonu", _acilTelefon, false)),
            Sayfa("Görev", "Unvan ve meslek kodu SGK işe giriş bildirgesindekiyle aynı olmalı.",
                ("Personel türü", _tur, false), ("İşe giriş tarihi", _giris, false), ("Departman", _departman, false),
                ("Şube", _sube, false), ("Unvan", _unvan, false), ("SGK meslek kodu", _meslekKodu, false),
                ("Başlangıç vardiyası", _vardiya, false)),
            Sayfa("Ücret ve ödeme", "Maaş bu IBAN'a yatar. IBAN kişinin kendi adına olmalı.",
                ("Ücret", _ucret, false), ("Çalışma miktarı", _miktar, false), ("", _ucretNotu, true), ("IBAN", _iban, true)),
            Sayfa("İşe giriş evrakları", "Teslim aldıklarınızı işaretleyin. Eksikler size bildirim olarak hatırlatılır.",
                ("Teslim alınanlar", _evraklar, true),
                ("", Not("Adli sicil kaydını yalnızca iş gerektiriyorsa isteyin (hassas kişisel veri)."), true)),
            Sayfa("Giriş hesabı", "Kişi kendi izin, mesai ve giriş-çıkış kayıtlarını bu hesapla görür.",
                ("", _hesapAc, true), ("Rol", _rol, false), ("Kullanıcı adı", _kullaniciAdi, false), ("", _rolAciklama, true),
                ("", Not("Geçici şifre kayıtta üretilir ve yalnızca bir kez gösterilir. Kişi ilk girişte kendi şifresini belirler; "
                    + "hesap bilgisi kartını yazdırıp elden verin."), true)),
            Sayfa("Özet", "Bilgileri kontrol edin. \"Kaydet\" ile hepsi birlikte kaydedilir.", ("", _ozetKutu, true))
        ]);
        _sihirbaz.SelectedPageChanging += SayfaDegisiyor;
        _sihirbaz.FinishClick += (_, e) => e.Cancel = !Kaydet();
        _sihirbaz.CancelClick += (_, _) => DialogResult = DialogResult.Cancel;
        Controls.Add(_sihirbaz);
    }

    private void AlanlariHazirla()
    {
        _ad.Properties.MaxLength = _soyad.Properties.MaxLength = 50;
        _tc.Properties.MaxLength = 11;
        _tc.KeyPress += (_, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsAsciiDigit(e.KeyChar);
        _dogum.EditValue = null;
        _dogum.Properties.MaxValue = DateTime.Today;
        _ozetKutu.Controls.Add(_ozet);
        _cinsiyet.EnumDoldur<Cinsiyet>();
        _cinsiyet.EditValue = Cinsiyet.Belirtilmedi;
        Sabit(_cinsiyet);

        Maske(_telefon, "(000) 000 00 00");
        Maske(_acilTelefon, "(000) 000 00 00");
        _eposta.Properties.MaxLength = 100;
        _adres.Properties.MaxLength = 300;
        _adres.Height = 54;
        _yakinlik.Properties.Items.AddRange(new[] { "Eşi", "Annesi", "Babası", "Kardeşi", "Çocuğu", "Arkadaşı" });
        _yakinlik.Properties.MaxLength = 30;

        _tur.EnumDoldur<PersonelTuru>();
        _tur.EditValue = PersonelTuru.TamZamanli;
        Sabit(_tur);
        _tur.EditValueChanged += (_, _) => UcretEtiketleri();
        _giris.DateTime = DateTime.Today;
        _unvan.Properties.MaxLength = 100;
        Maske(_meslekKodu, "0000.00");

        foreach (var s in new[] { _ucret, _miktar })
        {
            s.EditValue = null; // 0 yerine boş başlar.
            s.Properties.MinValue = 0;
            s.Properties.MaxValue = 10_000_000;
        }
        Maske(_iban, @"TR00 0000 0000 0000 0000 0000 00");

        foreach (var evrak in Enum.GetValues<IseGirisEvraki>().Where(e => e is not (IseGirisEvraki.Yok or IseGirisEvraki.Zorunlu)))
            _evraklar.Items.Add(evrak, PersonelKayitServisi.EvrakAdi(evrak).ToUpperFirst(), CheckState.Unchecked, true);
        _evraklar.Height = 220;

        _rol.Properties.Items.AddRange(_roller.Cast<object>().ToArray());
        _rol.Properties.CustomDisplayText += (_, e) => { if (e.Value is Rol r) e.DisplayText = r.Metin(); };
        _rol.Properties.CustomItemDisplayText += (_, e) => { if (e.Item is Rol r) e.DisplayText = r.Metin(); };
        _rol.EditValue = Rol.Personel;
        _rol.EditValueChanged += (_, _) =>
        {
            if (_rol.Focused) _rolElle = true;
            _rolAciklama.Text = _rol.EditValue is Rol r ? $"<b>{r.Metin()}:</b> {YetkiProfili.Aciklama(r)}" : "";
        };
        _rolAciklama.AllowHtmlString = true;
        _rolAciklama.Text = $"<b>{Rol.Personel.Metin()}:</b> {YetkiProfili.Aciklama(Rol.Personel)}";
        if (_roller.Count == 0)
        {
            // Hesap açma yetkisi yoksa kayıt yine yapılır; hesabı yetkili biri sonra "Hesap Aç" ile açar.
            _hesapAc.Checked = false;
            _hesapAc.Enabled = false;
            _hesapAc.Text = "Giriş hesabını yetkili biri sonra açar";
        }
        Sabit(_rol);
        _kullaniciAdi.Properties.MaxLength = 50;
        _kullaniciAdi.EditValueChanging += (_, _) => { if (_kullaniciAdi.Focused) _kullaniciAdiElle = true; };
        _hesapAc.CheckedChanged += (_, _) => _rol.Enabled = _kullaniciAdi.Enabled = _hesapAc.Checked;
        _rol.Enabled = _kullaniciAdi.Enabled = _hesapAc.Checked;
        UcretEtiketleri();
    }

    private PersonelTuru Tur => (PersonelTuru)_tur.EditValue;

    private void UcretEtiketleri()
    {
        _ucretNotu.Text = Tur switch
        {
            PersonelTuru.Saatlik => "Saatlik brüt ücret; çalışma miktarı aylık beklenen saattir.",
            PersonelTuru.Stajyer => "Günlük brüt ücret; çalışma miktarı aylık beklenen gündür.",
            _ => "Aylık brüt ücret. Net tutar bordroda hesaplanır."
        };
        _miktar.Enabled = Tur != PersonelTuru.TamZamanli;
    }

    /// <summary>"İleri"de o sayfanın bilgileri denetlenir; hata varsa sayfada kalınır.</summary>
    private void SayfaDegisiyor(object? sender, WizardPageChangingEventArgs e)
    {
        if (e.Direction != Direction.Forward) return;
        try
        {
            Denetle(_sihirbaz.Pages.IndexOf(e.PrevPage));
            if (e.Page == _sihirbaz.Pages[5] && !_kullaniciAdiElle) KullaniciAdiOner();
            if (e.Page == _sihirbaz.Pages[^1]) _ozet.Text = Ozet();
        }
        catch (Exception hata) when (hata is IsKuraliException or ArgumentException)
        {
            e.Cancel = true;
            Mesaj.Uyar(this, hata.Message, "Eksik veya hatalı bilgi");
        }
    }

    private void Denetle(int sayfa)
    {
        switch (sayfa)
        {
            case 0:
                _ = Talep(); // Ad, soyad ve TC algoritması nesne kurulurken denetlenir.
                if (_tc.Text.Trim() == "") throw new IsKuraliException("TC kimlik numarası SGK bildirgesi için gerekli.");
                if (_dogum.EditValue is null) throw new IsKuraliException("Doğum tarihini girin.");
                break;
            case 1:
                if (Rakamlar(_telefon).Length != 10) throw new IsKuraliException("Cep telefonunu 10 hane olarak girin.");
                if (_eposta.Text.Trim() is { Length: > 0 } eposta && !System.Net.Mail.MailAddress.TryCreate(eposta, out _))
                    throw new IsKuraliException("E-posta adresi geçersiz.");
                if (_acilKisi.Text.Trim() == "" || Rakamlar(_acilTelefon).Length != 10)
                    throw new IsKuraliException("Acil durum kişisini ve telefonunu girin.");
                break;
            case 2:
                if (_departman.EditValue is null) throw new IsKuraliException("Departman seçin.");
                if (_unvan.Text.Trim() == "") throw new IsKuraliException("Unvanı girin.");
                _ = Talep();
                break;
            case 3:
                if (_ucret.EditValue is null || _ucret.Value <= 0) throw new IsKuraliException("Ücreti girin.");
                if (Tur != PersonelTuru.TamZamanli && (_miktar.EditValue is null || _miktar.Value <= 0))
                    throw new IsKuraliException("Çalışma miktarını girin.");
                _ = Talep();
                break;
            case 5:
                _servis.Denetle(Talep(), DateTime.Now);
                break;
        }
    }

    private void KullaniciAdiOner()
    {
        _kullaniciAdi.Text = HesapBilgisi.KullaniciAdiOner(_ad.Text, _soyad.Text, _depolar.Kullanicilar.AlinmisKullaniciAdlari());
        // Rol ünvandan önerilir (ör. "Vardiya Amiri" → vardiya amiri); elle seçildiyse ve verilemeyen rolse dokunulmaz.
        if (!_rolElle && YetkiProfili.Oner(_unvan.Text, Secili<Departman>(_departman)?.Ad) is var oneri && _roller.Contains(oneri))
            _rol.EditValue = oneri;
    }

    /// <summary>Formdaki bilgilerden kayıt isteği. Geçersiz değer nesne kurulurken hata verir.</summary>
    private YeniPersonelTalebi Talep()
    {
        var p = PersonelFabrikasi.Olustur(Tur);
        p.Ad = _ad.Text;
        p.Soyad = _soyad.Text;
        p.Departman = Secili<Departman>(_departman);
        p.Sube = Secili<Sube>(_sube);
        p.IseGirisTarihi = _giris.DateTime.Date;
        p.BirimUcret = _ucret.EditValue is null ? 0 : _ucret.Value;
        if (p is PuantajliPersonel puantajli) puantajli.Miktar = _miktar.EditValue is null ? 0 : _miktar.Value;

        var evraklar = IseGirisEvraki.Yok;
        foreach (CheckedListBoxItem oge in _evraklar.CheckedItems) evraklar |= (IseGirisEvraki)oge.Value;
        var o = new Ozluk
        {
            Personel = p, TcKimlikNo = _tc.Text, DogumTarihi = _dogum.EditValue as DateTime?, Cinsiyet = (Cinsiyet)_cinsiyet.EditValue,
            Telefon = _telefon.Text.Trim(), Eposta = _eposta.Text.Trim(), Adres = _adres.Text.Trim(),
            AcilKisi = _acilKisi.Text.Trim(), AcilYakinlik = _yakinlik.Text.Trim(), AcilTelefon = _acilTelefon.Text.Trim(),
            Unvan = _unvan.Text.Trim(), SgkMeslekKodu = Rakamlar(_meslekKodu) == "" ? "" : _meslekKodu.Text.Trim(),
            Iban = Rakamlar(_iban) == "" ? "" : _iban.Text, Evraklar = evraklar
        };
        return new YeniPersonelTalebi(p, o, Secili<Vardiya>(_vardiya), _hesapAc.Checked, (Rol)_rol.EditValue, _kullaniciAdi.Text.Trim());
    }

    private string Ozet()
    {
        var t = Talep();
        var p = t.Personel;
        var o = t.Ozluk;
        var eksik = o.EksikEvraklar.Select(PersonelKayitServisi.EvrakAdi).ToList();
        string Satir(string etiket, string deger) => $"<color=gray>{etiket}:</color> {deger.Replace('<', '‹').Replace('>', '›')}<br>";
        return "<b>KİMLİK</b><br>"
            + Satir("Ad soyad", p.AdSoyad) + Satir("TC kimlik no", o.TcKimlikNo) + Satir("Doğum tarihi", $"{o.DogumTarihi:dd.MM.yyyy}")
            + "<br><b>İLETİŞİM</b><br>"
            + Satir("Telefon", o.Telefon) + Satir("E-posta", o.Eposta == "" ? "-" : o.Eposta)
            + Satir("Acil durum", $"{o.AcilKisi}{(o.AcilYakinlik == "" ? "" : $" ({o.AcilYakinlik})")}, {o.AcilTelefon}")
            + "<br><b>GÖREV VE ÜCRET</b><br>"
            + Satir("Görev", $"{o.Unvan} · {p.Departman?.Ad} · {p.Sube?.Ad ?? "şube yok"} · {p.Tur.Metin()}")
            + Satir("İşe giriş", $"{p.IseGirisTarihi:dd.MM.yyyy}" + (t.Vardiya is { } v ? $", {v.Ad} vardiyası" : ", vardiya sonra"))
            + Satir("Ücret", $"{p.BirimUcret:n2} TL") + Satir("IBAN", o.Iban == "" ? "alınmadı" : Iban.Bicimle(o.Iban))
            + "<br><b>EVRAK VE HESAP</b><br>"
            + Satir("Eksik evrak", eksik.Count == 0 ? "yok" : string.Join(", ", eksik))
            + Satir("Giriş hesabı", t.HesapAc ? $"{t.KullaniciAdi} ({t.Rol.Metin()}), geçici şifre kayıtta üretilir" : "açılmayacak");
    }

    private bool Kaydet()
    {
        try
        {
            Sonuc = _servis.Kaydet(Talep(), DateTime.Now);
            DialogResult = DialogResult.OK;
            return true;
        }
        catch (Exception hata) when (hata is IsKuraliException or ArgumentException)
        {
            Mesaj.Uyar(this, hata.Message, "Kaydedilemedi");
            return false;
        }
    }

    // --- Yardımcılar ---

    private static WizardPage Sayfa(string baslik, string aciklama, params (string Etiket, Control Alan, bool Tam)[] alanlar)
    {
        var sayfa = new WizardPage { Text = baslik, DescriptionText = aciklama };
        var duzen = new LayoutControl { Dock = DockStyle.Fill, BackColor = Tema.Kart };
        duzen.Root.GroupBordersVisible = false;
        duzen.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(6, 6, 6, 6);
        LayoutControlItem? solda = null;
        foreach (var (etiket, alan, tam) in alanlar)
        {
            var oge = new LayoutControlItem { Control = alan, Text = etiket, TextVisible = etiket != "", TextLocation = DevExpress.Utils.Locations.Top };
            if (alan is XtraScrollableControl)
            {
                oge.SizeConstraintsType = SizeConstraintsType.Custom;
                oge.MinSize = new Size(100, 200);
                oge.MaxSize = new Size(0, 0);
            }
            else if (alan is CheckedListBoxControl or MemoEdit or LabelControl)
            {
                oge.SizeConstraintsType = SizeConstraintsType.Custom;
                oge.MinSize = new Size(100, alan is LabelControl ? 20 : alan.Height);
                oge.MaxSize = new Size(0, alan is LabelControl ? 0 : alan.Height + 30);
            }
            if (!tam && solda is not null)
            {
                duzen.Root.AddItem(oge, solda, InsertType.Right); // İki sütun: sağına koy.
                solda = null;
            }
            else
            {
                duzen.Root.AddItem(oge);
                solda = tam ? null : oge;
            }
        }
        duzen.Root.AddItem(new EmptySpaceItem());
        sayfa.Controls.Add(duzen);
        return sayfa;
    }

    private static LabelControl Not(string metin)
    {
        var not = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.Vertical };
        not.Appearance.ForeColor = Tema.SolukYazi;
        not.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        return not;
    }

    private static void Sabit(ComboBoxEdit kutu) => kutu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;

    internal static void Maske(TextEdit alan, string maske)
    {
        alan.Properties.MaskSettings.Configure<MaskSettings.Simple>(m => m.MaskExpression = maske);
        alan.Properties.UseMaskAsDisplayFormat = true;
    }

    private static string Rakamlar(TextEdit alan) => string.Concat(alan.Text.Where(char.IsAsciiDigit));

    private static LookUpEdit Secim<T>(List<T> liste, string baslik, string bos) where T : Varlik
    {
        var secim = new LookUpEdit();
        secim.Properties.DataSource = liste;
        secim.Properties.DisplayMember = "Ad";
        secim.Properties.ValueMember = nameof(Varlik.Id);
        secim.Properties.NullText = bos;
        secim.Properties.Columns.Add(new LookUpColumnInfo("Ad", baslik));
        return secim;
    }

    private static T? Secili<T>(LookUpEdit secim) where T : Varlik =>
        (secim.Properties.DataSource as List<T>)?.Find(v => Equals(v.Id, secim.EditValue));
}

static class MetinUzantilari
{
    public static string ToUpperFirst(this string metin) => metin == "" ? metin : char.ToUpper(metin[0], new System.Globalization.CultureInfo("tr-TR")) + metin[1..];
}
