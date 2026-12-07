using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;
using PersonelTakip.Core.Entegrasyon;

namespace PersonelTakip.UI.Moduller;

/// <summary>API ve webhook ayarları.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class AyarModulu : ModulTabani
{
    private readonly EntegrasyonServisi _servis;
    private readonly ToggleSwitch _apiAcik = new() { Name = "API" };
    private readonly SpinEdit _port = new() { Name = "Port" };
    private readonly LabelControl _durum = new();
    private readonly TextEdit _webhook = new() { Name = "Webhook" };

    public override string Baslik => "API ve Webhook";

    public override string Simge => Simgeler.Baglanti;

    public AyarModulu(Depolar depolar, EntegrasyonServisi servis) : base(depolar)
    {
        _servis = servis;
        _apiAcik.Properties.OnText = "Açık";
        _apiAcik.Properties.OffText = "Kapalı";
        _port.Properties.IsFloatValue = false;
        _port.Properties.MinValue = 1024;
        _port.Properties.MaxValue = 65535;
        _webhook.Properties.MaxLength = 500;
        _webhook.Properties.NullValuePrompt = "https://...";

        var duzen = new LayoutControl { Dock = DockStyle.Fill };
        Satir("API (yalnızca bu bilgisayar)", _apiAcik);
        Satir("API portu", _port);
        Satir("API durumu", _durum);
        Satir("API anahtarı", DugmeYap("Yeni Anahtar Üret", AnahtarUret));
        Satir("Webhook adresi", _webhook);
        Satir("Webhook imza anahtarı", DugmeYap("Göster", () => XtraInputBox.Show(
            "X-PTK-Imza başlığı bu anahtarla HMAC-SHA256 imzalanır:", "Webhook imza anahtarı", _servis.WebhookGizliAnahtari())));
        Satir("Webhook denemesi", DugmeYap("Deneme Gönder", () => CalistirAsync(async () =>
        {
            if (_servis.Ayarlar.Oku(AyarServisi.WebhookUrl) == "") throw new IsKuraliException("Önce webhook adresini kaydedin.");
            await _servis.WebhookDene();
            Mesaj.Basari(this, "Webhook", "Deneme olayı gönderildi.");
        })));
        Satir(" ", DugmeYap("Kaydet", () => Calistir(Kaydet), DugmeTuru.Ana));
        var kart = Grafik.Kartta("API ve Webhook", duzen);
        kart.Dock = DockStyle.Left;
        kart.Width = 640;
        Govde.Controls.Add(kart);

        // Düğme ve anahtar gibi kontrollerde etiket varsayılan olarak gizlidir.
        void Satir(string etiket, Control kontrol) => duzen.AddItem(etiket, kontrol).TextVisible = true;
    }

    public override void Yenile()
    {
        _apiAcik.IsOn = _servis.Ayarlar.Oku(AyarServisi.ApiAcik) == "1";
        _port.Value = int.Parse(_servis.Ayarlar.Oku(AyarServisi.ApiPort, "5080"));
        _webhook.Text = _servis.Ayarlar.Oku(AyarServisi.WebhookUrl);
        _durum.Text = _servis.ApiDurumu;
    }

    private void Kaydet()
    {
        var url = _webhook.Text.Trim();
        WebhookGonderici.UrlDogrula(url);
        if (url != "") _servis.WebhookGizliAnahtari();
        _servis.Ayarlar.Yaz(AyarServisi.WebhookUrl, url);
        _servis.Ayarlar.Yaz(AyarServisi.ApiPort, ((int)_port.Value).ToString());
        _servis.Ayarlar.Yaz(AyarServisi.ApiAcik, _apiAcik.IsOn ? "1" : "0");
        _servis.ApiyiBaslat();
    }

    private void AnahtarUret()
    {
        if (_servis.Ayarlar.Oku(AyarServisi.ApiAnahtarHash) != "" && !Mesaj.Onay(this, "Eski API anahtarı geçersiz olacak. Devam edilsin mi?")) return;
        var (anahtar, hash) = ApiSunucusu.AnahtarUret();
        _servis.Ayarlar.Yaz(AyarServisi.ApiAnahtarHash, hash);
        _servis.ApiyiBaslat();
        _durum.Text = _servis.ApiDurumu;
        XtraInputBox.Show("Bu anahtar bir daha gösterilmez. Şimdi kopyalayın:", "API anahtarı", anahtar);
    }
}
