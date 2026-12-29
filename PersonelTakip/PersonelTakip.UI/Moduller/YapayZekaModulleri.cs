using System.Text.RegularExpressions;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using Microsoft.Extensions.AI;
using PersonelTakip.Core;
using PersonelTakip.Core.YapayZeka;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>
/// Dönem bulguları ve yapay zekâ yorumu. Bulgular kuralla bulunur ve bağlantı olmadan da listelenir;
/// yapay zekâ yalnızca bunları yöneticiye okunur bir rapora çevirir.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
public class YzRaporModulu : ListeModulu<Anomali>
{
    private readonly Kullanici _kullanici;
    private readonly AyarServisi _ayarlar;
    private readonly DateEdit _bas = new() { Width = 130, Name = "Başlangıç" };
    private readonly DateEdit _son = new() { Width = 130, Name = "Bitiş" };
    private readonly MemoEdit _yorum = new() { Dock = DockStyle.Fill, Name = "Yapay zekâ yorumu" };
    private CancellationTokenSource? _iptal;

    public override string Baslik => "Dönem Analizi";

    public override string Simge => Simgeler.Asistan;

    public YzRaporModulu(Depolar depolar, Kullanici kullanici, AyarServisi ayarlar) : base(depolar)
    {
        _kullanici = kullanici;
        _ayarlar = ayarlar;
        var bugun = DateTime.Today;
        _bas.DateTime = new DateTime(bugun.Year, bugun.Month, 1);
        _son.DateTime = bugun;
        foreach (var t in new[] { _bas, _son })
        {
            t.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.False;
            t.EditValueChanged += (_, _) => Yenile();
            Kontrol(t);
        }
        UstDugme("Yapay Zekâ ile Yorumla", Yorumla, DugmeTuru.Ana);

        Kolon("Onem", "Önem");
        Kolon("AdSoyad", "Personel");
        Kolon("Tur", "Durum");
        Kolon("Aciklama", "Açıklama");

        _yorum.Properties.ScrollBars = ScrollBars.Vertical;
        _yorum.Properties.NullValuePrompt = "Bulguları yöneticiye okunur bir rapora çevirmek için \"Yapay Zekâ ile Yorumla\". Metni düzenleyebilir, sağ tıkla çevirebilir ya da kısaltabilirsiniz.";
        YapayZekaBaglantisi.MetinAraclariEkle(_yorum);
        var kart = Grafik.Kartta("Yapay zekâ yorumu", _yorum);
        kart.Dock = DockStyle.Right;
        kart.Width = 460;
        Govde.Controls.Add(kart);
    }

    protected override List<Anomali> Verileri()
    {
        var (bas, son) = Aralik();
        return new AsistanAraclari(Depolar, _kullanici).Bul(bas, son);
    }

    private (DateTime, DateTime) Aralik()
    {
        var bas = _bas.DateTime.Date;
        var son = _son.DateTime.Date;
        return son < bas ? (son, bas) : (bas, son);
    }

    /// <summary>Model yönergeye rağmen markdown yazabiliyor; metin kutusu için işaretleri temizler.</summary>
    private static string DuzMetin(string markdown) => string.Join(Environment.NewLine, markdown.Replace("\r", "").Split('\n')
        .Select(s => Regex.Replace(s, @"^\s{0,3}#{1,6}\s+", ""))
        .Select(s => Regex.Replace(s, @"^\s*[-*]\s+", "• "))
        .Select(s => s.Replace("**", "").Replace("`", "")));

    private async void Yorumla()
    {
        if (_iptal is not null) { _iptal.Cancel(); return; }
        if (!YapayZekaBaglantisi.Ayar.Hazir)
        {
            Mesaj.Uyar(this, "Yapay zekâ bağlantısı kurulmamış. Yönetici Güvenlik ve Ayarlar > Yapay Zekâ ekranından açabilir.");
            return;
        }
        var (bas, son) = Aralik();
        if ((son - bas).TotalDays > 92) { Mesaj.Uyar(this, "En çok 3 aylık dönem yorumlanabilir."); return; }
        if (!YapayZekaBaglantisi.OnayAl(this, _ayarlar, _kullanici)) return;

        var servis = new AsistanServisi(YapayZekaIstemcisi.Olustur(YapayZekaBaglantisi.Ayar), Depolar, _kullanici);
        _iptal = new CancellationTokenSource();
        _yorum.Text = "";
        _yorum.Properties.ReadOnly = true;
        try
        {
            var ham = "";
            await foreach (var parca in servis.RaporAsync(bas, son, _iptal.Token))
            {
                ham += parca;
                _yorum.Text = DuzMetin(ham);
                _yorum.SelectionStart = _yorum.Text.Length;
                _yorum.ScrollToCaret();
            }
        }
        catch (Exception hata) when (hata is not OutOfMemoryException)
        {
            if (YapayZekaBaglantisi.HataMetni(hata) is { } m) Mesaj.Uyar(this, m);
        }
        finally
        {
            _iptal.Dispose();
            _iptal = null;
            _yorum.Properties.ReadOnly = false;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _iptal?.Cancel();
        base.Dispose(disposing);
    }
}

/// <summary>Yapay zekâ sağlayıcısı: Claude (Anthropic), Grok (xAI) ya da yerel Ollama.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class YzAyarModulu : ModulTabani
{
    private readonly AyarServisi _ayarlar;
    private readonly ImageComboBoxEdit _saglayici = new() { Name = "Sağlayıcı" };
    private readonly TextEdit _adres = new() { Name = "Adres" };
    private readonly TextEdit _model = new() { Name = "Model" };
    private readonly LabelControl _not = new() { AutoSizeMode = LabelAutoSizeMode.Vertical, ForeColor = Tema.SolukYazi, Width = 420 };

    public override string Baslik => "Yapay Zekâ";

    public override string Simge => Simgeler.Asistan;

    public YzAyarModulu(Depolar depolar, AyarServisi ayarlar) : base(depolar)
    {
        _ayarlar = ayarlar;
        foreach (var s in Enum.GetValues<YzSaglayici>()) _saglayici.Properties.Items.Add(new(s.Metin(), s, -1));
        _saglayici.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _saglayici.SelectedIndexChanged += (_, _) => SaglayiciDegisti();

        var duzen = new LayoutControl { Dock = DockStyle.Fill };
        Satir("Sağlayıcı", _saglayici);
        Satir("Sunucu adresi", _adres);
        Satir("Model", _model);
        Satir(" ", _not);
        Satir("Bağlantı", DugmeYap("Bağlantıyı Dene", Dene));
        Satir(" ", DugmeYap("Kaydet", () => Calistir(Kaydet), DugmeTuru.Ana));
        var kart = Grafik.Kartta("Yapay zekâ bağlantısı", duzen);
        kart.Dock = DockStyle.Left;
        kart.Width = 640;
        Govde.Controls.Add(kart);

        void Satir(string etiket, Control kontrol) => duzen.AddItem(etiket, kontrol).TextVisible = true;
    }

    private YzSaglayici Secili => _saglayici.EditValue is YzSaglayici s ? s : YzSaglayici.Kapali;

    private YapayZekaAyarlari Formdaki => Secili == YzSaglayici.Kapali
        ? YapayZekaAyarlari.Kapali
        : new(Secili, _adres.Text.Trim(), _model.Text.Trim(), AnahtarDosyasi.Oku(Secili));

    public override void Yenile()
    {
        var ayar = YapayZekaAyarlari.Oku(_ayarlar);
        _saglayici.EditValue = ayar.Saglayici;
        _adres.Text = ayar.Adres;
        _model.Text = ayar.Model;
        Notlar();
    }

    /// <summary>Sağlayıcı değişince adres ve model o sağlayıcının varsayılanına döner. Anahtar sağlayıcının kendi dosyasından okunur.</summary>
    private void SaglayiciDegisti()
    {
        var v = YapayZekaAyarlari.Varsayilan(Secili);
        if (YapayZekaAyarlari.Oku(_ayarlar) is { } kayitli && kayitli.Saglayici == Secili) v = kayitli;
        _adres.Text = v.Adres;
        _model.Text = v.Model;
        Notlar();
    }

    private void Notlar()
    {
        var acik = Secili != YzSaglayici.Kapali;
        _adres.Enabled = _model.Enabled = acik;
        _not.Text = Secili switch
        {
            YzSaglayici.Claude => (Formdaki.Hazir ? "API anahtarı tanımlı. " : $"API anahtarı bulunamadı: {AnahtarDosyasi.Yol(Secili)} dosyasına yazılmalı. ") +
                                  "Personel verisi Anthropic sunucularına gider; kullanıcılardan ilk kullanımda onay alınır.",
            YzSaglayici.Grok => (Formdaki.Hazir ? "API anahtarı tanımlı. " : $"API anahtarı bulunamadı: {AnahtarDosyasi.Yol(Secili)} dosyasına yazılmalı. ") +
                                "Personel verisi xAI sunucularına gider; kullanıcılardan ilk kullanımda onay alınır.",
            YzSaglayici.Ollama => "Veri bu ağdan çıkmaz. Ollama kurulu olmalı ve model indirilmiş olmalı (ör. \"ollama pull qwen3:8b\"). " +
                                  "Asistanın veri okuyabilmesi için araç çağırmayı destekleyen bir model seçin.",
            _ => "Kapalıyken Asistan ve yorum düğmesi çalışmaz; dönem bulguları yine listelenir."
        };
    }

    /// <summary>CalistirAsync kullanmaz: o, bitince Yenile çağırıp henüz kaydedilmemiş seçimi silerdi.</summary>
    private async void Dene()
    {
        var ayar = Formdaki;
        if (!ayar.Hazir)
        {
            Mesaj.Uyar(this, ayar.Saglayici == YzSaglayici.Kapali ? "Önce bir sağlayıcı seçin." : $"Adres ve model dolu olmalı, API anahtarı {AnahtarDosyasi.Yol(ayar.Saglayici)} dosyasında bulunmalı.");
            return;
        }
        Enabled = false;
        using var iptal = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        try
        {
            var yanit = await YapayZekaIstemcisi.Olustur(ayar).GetResponseAsync("Yalnızca 'tamam' yaz.", cancellationToken: iptal.Token);
            Mesaj.Basari(this, "Bağlantı çalışıyor", $"{ayar.Model} yanıt verdi: {yanit.Text.Trim()}");
        }
        catch (Exception hata) when (hata is not OutOfMemoryException)
        {
            Mesaj.Uyar(this, YapayZekaBaglantisi.HataMetni(hata) ?? "Yapay zekâ hizmeti zamanında yanıt vermedi.");
        }
        finally
        {
            Enabled = true;
        }
    }

    private void Kaydet()
    {
        Formdaki.Yaz(_ayarlar);
        YapayZekaBaglantisi.Yukle(_ayarlar);
        Mesaj.Basari(this, "Kaydedildi", "Metin kutularındaki yapay zekâ komutları ekranlar yeniden açılınca (oturumu kapatıp açınca) görünür.");
    }
}
