using System.ClientModel;
using System.Net;
using System.Net.Http;
using Anthropic.Exceptions;
using DevExpress.AIIntegration;
using DevExpress.AIIntegration.Desktop;
using DevExpress.AIIntegration.WinForms;
using DevExpress.Utils.Behaviors;
using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.Core.YapayZeka;

namespace PersonelTakip.UI;

/// <summary>
/// Uygulamanın tek yapay zekâ bağlantısı. Ayar değişince DevExpress metin eklentilerine de aynı istemci verilir,
/// böylece asistan ve metin kutuları aynı sağlayıcıyı kullanır.
/// </summary>
static class YapayZekaBaglantisi
{
    public static YapayZekaAyarlari Ayar { get; private set; } = YapayZekaAyarlari.Kapali;

    public static void Yukle(AyarServisi ayarlar)
    {
        Ayar = YapayZekaAyarlari.Oku(ayarlar);
        if (Ayar.Hazir) AIExtensionsContainerDesktop.Default.RegisterChatClient(YapayZekaIstemcisi.Olustur(Ayar));
        else AIExtensionsContainerDesktop.Default.UnregisterChatClient();
    }

    /// <summary>
    /// Kişisel veri dışarı gidecekse kullanıcıdan bir kez açık onay alınır (KVKK md. 9, yurt dışına aktarım).
    /// Yerel Ollama'da sorulmaz. Onay kullanıcı ve sağlayıcı bazında saklanır: sağlayıcı değişirse yeniden sorulur.
    /// </summary>
    public static bool OnayAl(IWin32Window sahip, AyarServisi ayarlar, Kullanici kullanici)
    {
        if (!Ayar.DisaGider) return true;
        var anahtar = $"YzOnay.{Ayar.Saglayici}.{kullanici.Id}";
        if (ayarlar.Oku(anahtar) == "1") return true;
        var onay = Mesaj.Onay(sahip,
            $"Sorularınız ve yanıt için gereken personel verisi (ad, departman, puantaj, izin; yetkiniz varsa ücret) " +
            $"{Ayar.Saglayici.Metin()} sunucusuna ({new Uri(Ayar.Adres).Host}) gönderilecek. TC kimlik no ve IBAN gönderilmez.\n\n" +
            "Yapay zekâ yanılabilir; önemli kararlardan önce ilgili ekrandan doğrulayın.", "Kabul Ediyorum");
        if (onay) ayarlar.Yaz(anahtar, "1");
        return onay;
    }

    /// <summary>Kullanıcıya gösterilecek hata. Ağ ve sağlayıcı hataları tek cümleye indirilir.</summary>
    public static string? HataMetni(Exception hata) => hata switch
    {
        IsKuraliException or ArgumentException => hata.Message,
        ClientResultException { Status: 401 or 403 } => "Yapay zekâ anahtarı geçersiz ya da yetkisiz.",
        ClientResultException { Status: 404 } => $"Model bulunamadı: {Ayar.Model}. Ayarlardaki model adını kontrol edin.",
        ClientResultException { Status: 429 } => "Sağlayıcı istek sınırına ulaşıldı. Biraz sonra yeniden deneyin.",
        ClientResultException c when c.Message.Contains("does not support tools") =>
            $"{Ayar.Model} modeli araç çağırmayı desteklemiyor; asistan veri okuyamaz. Ayarlardan qwen3 ya da llama3.1 gibi bir model seçin.",
        ClientResultException c => $"Yapay zekâ hizmeti hata verdi ({c.Status}).",
        AnthropicApiException { StatusCode: HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden } => "Yapay zekâ anahtarı geçersiz ya da yetkisiz.",
        AnthropicApiException { StatusCode: HttpStatusCode.NotFound } => "Model bulunamadı. Ayarlardaki model adını kontrol edin.",
        AnthropicApiException { StatusCode: HttpStatusCode.TooManyRequests } => "Sağlayıcı istek sınırına ulaşıldı. Biraz sonra yeniden deneyin.",
        AnthropicApiException a when a.Message.Contains("credit balance") => "Claude hesabında kredi yok. Claude Console > Billing bölümünden kredi ekleyin.",
        AnthropicApiException a => $"Claude hizmeti hata verdi ({(int)a.StatusCode}).",
        AnthropicIOException => "Claude hizmetine ulaşılamadı. İnternet bağlantısını kontrol edin.",
        HttpRequestException when Ayar.Saglayici == YzSaglayici.Ollama => "Ollama'ya ulaşılamadı. Ollama çalışıyor mu? (ollama serve)",
        HttpRequestException => "Yapay zekâ hizmetine ulaşılamadı. İnternet bağlantısını kontrol edin.",
        OperationCanceledException => null,
        _ => $"Beklenmeyen hata: {hata.Message}"
    };

    /// <summary>
    /// Metin kutusuna sağ tık menüsünde yapay zekâ komutları ekler: düzelt, yeniden yaz, kısalt, genişlet, ton, özetle, çevir.
    /// Bağlantı kapalıysa bir şey eklemez.
    /// </summary>
    public static void MetinAraclariEkle(MemoEdit kutu)
    {
        if (!Ayar.Hazir) return;
        var yonetici = new BehaviorManager();
        yonetici.Attach<ProofreadBehavior>(kutu);
        yonetici.Attach<ChangeStyleBehavior>(kutu);
        yonetici.Attach<ChangeToneBehavior>(kutu);
        yonetici.Attach<ShortenBehavior>(kutu);
        yonetici.Attach<ExpandBehavior>(kutu);
        yonetici.Attach<SummarizeBehavior>(kutu);
        yonetici.Attach<TranslateBehavior>(kutu, d => d.Properties.Languages =
            [new LanguageInfo("en-US"), new LanguageInfo("de-DE"), new LanguageInfo("ar-SA"), new LanguageInfo("ru-RU")]);
        kutu.Disposed += (_, _) => yonetici.Dispose();
    }
}
