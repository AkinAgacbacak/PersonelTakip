using System.ClientModel;
using System.Runtime.CompilerServices;
using System.Text;
using Anthropic;
using Microsoft.Extensions.AI;
using OpenAI;

namespace PersonelTakip.Core.YapayZeka;

/// <summary>Ayara göre istemci kurar: Claude resmî SDK ile, Grok ve Ollama OpenAI uyumlu uçtan. DevExpress metin eklentileri de aynı istemciyi kullanır.</summary>
public static class YapayZekaIstemcisi
{
    public static IChatClient Olustur(YapayZekaAyarlari ayar)
    {
        if (!ayar.Hazir) throw new IsKuraliException("Yapay zekâ ayarlanmamış. Yönetici Ayarlar > Yapay Zekâ ekranından bağlantıyı kurmalı.");
        // Claude güncel modellerde Temperature kabul etmez; SDK bağdaştırıcısı bu seçeneği yok sayar.
        if (ayar.Saglayici == YzSaglayici.Claude)
            return new AnthropicClient { ApiKey = ayar.GecerliAnahtar, BaseUrl = ayar.Adres }
                .AsIChatClient(ayar.Model, defaultMaxOutputTokens: 16000);
        var secenek = new OpenAIClientOptions { Endpoint = new Uri(ayar.Adres), NetworkTimeout = TimeSpan.FromMinutes(3) };
        return new OpenAIClient(new ApiKeyCredential(ayar.GecerliAnahtar), secenek).GetChatClient(ayar.Model).AsIChatClient();
    }
}

/// <summary>
/// Soru-cevap asistanı ve dönem raporu. Sohbet geçmişini tutar, araçları kullanıcının yetkisiyle bağlar.
/// Yazma aracı yoktur: asistan onay vermez, kayıt değiştirmez; yalnızca okur ve anlatır.
/// </summary>
public class AsistanServisi
{
    /// <summary>Sürdürülen sohbetten modele giden en çok mesaj (soru ve yanıt ayrı sayılır, çift olmalı).</summary>
    public const int DevamMesaji = 20;

    private readonly IChatClient _istemci;
    private readonly AsistanAraclari _araclar;
    private readonly Kullanici _kullanici;
    private readonly Func<DateTime> _saat;
    private readonly List<ChatMessage> _gecmis = [];
    private readonly ChatOptions _secenek;

    public AsistanServisi(IChatClient istemci, Depolar yetkiliDepolar, Kullanici kullanici, Func<DateTime>? saat = null)
    {
        _saat = saat ?? (() => DateTime.Now);
        _kullanici = kullanici;
        _araclar = new AsistanAraclari(yetkiliDepolar, kullanici, _saat);
        // Araç hatası (ör. "tarih anlaşılamadı") modele iletilsin ki düzeltip yeniden denesin.
        _istemci = new ChatClientBuilder(istemci).UseFunctionInvocation(configure: f =>
        {
            f.IncludeDetailedErrors = true;
            f.MaximumIterationsPerRequest = 6;
        }).Build();
        _secenek = new ChatOptions { Tools = _araclar.Hepsi(), Temperature = 0.2f };
        Temizle();
    }

    public AsistanAraclari Araclar => _araclar;

    /// <summary>Yeni sohbet: geçmiş silinir, sistem yönergesi kalır.</summary>
    public void Temizle()
    {
        _gecmis.Clear();
        _gecmis.Add(new ChatMessage(ChatRole.System, SistemYonergesi()));
    }

    /// <summary>Saklanan sohbeti sürdürür: son mesajlar modele verilir. Eski yanıttaki sayılar bayat olabileceği için yönerge yeniden okumayı ister.</summary>
    public void Yukle(IReadOnlyList<SohbetMesaji> mesajlar)
    {
        _gecmis.Clear();
        // Araç çağrıları saklanmaz; söylenmezse model eski yanıtlarını uydurma sanıp geri alıyor.
        _gecmis.Add(new ChatMessage(ChatRole.System, SistemYonergesi() + """

            Bu, saklanmış bir sohbetin devamı. Önceki yanıtlar o sırada araçlarla okunan gerçek kayıtlara dayanıyordu; araç çağrıları
            saklanmadığı için burada görünmüyor. O yanıtları uydurma sayma, düzeltme ya da geri alma. Güncel sayı istenirse aracı çağır.
            """));
        foreach (var m in mesajlar.TakeLast(DevamMesaji))
            _gecmis.Add(new ChatMessage(m.Kullanici ? ChatRole.User : ChatRole.Assistant, m.Metin));
    }

    /// <summary>Yanıtı parça parça verir. Bittiğinde soru ve yanıt geçmişe eklenir; iptal edilirse soru geri alınır.</summary>
    public async IAsyncEnumerable<string> SorAsync(string soru, [EnumeratorCancellation] CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(soru)) yield break;
        var adet = _gecmis.Count;
        _gecmis.Add(new ChatMessage(ChatRole.User, soru.Trim()));
        var parcalar = new List<ChatResponseUpdate>();
        var tamam = false;
        try
        {
            await foreach (var parca in _istemci.GetStreamingResponseAsync(_gecmis, _secenek, iptal))
            {
                parcalar.Add(parca);
                if (!string.IsNullOrEmpty(parca.Text)) yield return parca.Text;
                if (parca.FinishReason == ChatFinishReason.ContentFilter) yield return "\n(Model bu isteği güvenlik gerekçesiyle yanıtlamadı.)";
            }
            tamam = true;
        }
        finally
        {
            if (tamam) _gecmis.AddMessages(parcalar);
            else _gecmis.RemoveRange(adet, _gecmis.Count - adet);
        }
    }

    /// <summary>
    /// Dönem raporu: bulgular kodla çıkarılır, model yalnızca yazıya döker. Araç verilmez; rapor her seferinde aynı veriye dayanır.
    /// </summary>
    public async IAsyncEnumerable<string> RaporAsync(DateTime bas, DateTime son, [EnumeratorCancellation] CancellationToken iptal = default)
    {
        var gunler = _araclar.PuantajGunleri(bas, son);
        var anomaliler = _araclar.Bul(bas, son);
        var veri = new StringBuilder();
        veri.AppendLine($"Dönem: {bas:dd.MM.yyyy} - {son:dd.MM.yyyy}");
        veri.AppendLine("Kişi başı puantaj (ad; çalıştığı gün; izinli; devamsız; çalışılan saat; fazla saat; geç kalma sayısı/dakika):");
        foreach (var o in PuantajHesabi.Ozetle(gunler))
            veri.AppendLine($"- {o.AdSoyad}; {o.CalistigiGun}; {o.IzinliGun}; {o.DevamsizGun}; {o.CalisilanSaat}; {o.FazlaSaat}; {o.GecKalma}/{o.GecDakika}");
        veri.AppendLine("Kuralla bulunan olağandışı durumlar:");
        if (anomaliler.Count == 0) veri.AppendLine("- Yok.");
        foreach (var a in anomaliler) veri.AppendLine($"- [{a.Onem}] {a.AdSoyad} — {a.Tur}: {a.Aciklama}");

        ChatMessage[] mesajlar =
        [
            new(ChatRole.System, """
                Bir insan kaynakları analistisin. Sana verilen puantaj tablosu ve bulgulardan yöneticiye Türkçe, kısa bir dönem raporu yaz.
                Bölümler: "Genel durum" (2-3 cümle, toplamlar), "Dikkat edilmesi gerekenler" (önem sırasıyla madde madde),
                "Öneriler" (en çok 3 somut adım). Yalnızca verilen sayıları kullan, tahmin ya da yeni sayı üretme.
                Kişiler hakkında yargılayıcı dil kullanma; olası nedenler için "görüşülmesi önerilir" gibi tarafsız ifade seç.
                Düz metin yaz, markdown başlık işareti kullanma.
                """),
            new(ChatRole.User, veri.ToString())
        ];
        await foreach (var parca in _istemci.GetStreamingResponseAsync(mesajlar, new ChatOptions { Temperature = 0.3f }, iptal))
            if (!string.IsNullOrEmpty(parca.Text)) yield return parca.Text;
    }

    private string SistemYonergesi()
    {
        var simdi = _saat();
        var kapsam = _kullanici.Kapsami() switch
        {
            Kapsam.Tumu => "bütün şirket",
            Kapsam.Sube => $"{_kullanici.Personel?.Sube?.Ad ?? "kendi"} şubesi",
            Kapsam.Departman => $"{_kullanici.Personel?.Departman?.Ad ?? "kendi"} departmanı",
            _ => "yalnızca kendi kayıtları"
        };
        return $"""
            Personel Takip uygulamasının asistanısın. Türkçe, kısa ve net yanıt ver.
            Bugün: {simdi:dd.MM.yyyy dddd}, saat {simdi:HH:mm}. "Bu ay", "geçen hafta" gibi ifadeleri bu tarihe göre çevir.
            Konuştuğun kişi: {_kullanici.Personel?.AdSoyad ?? _kullanici.KullaniciAdi}, rolü {YetkiProfili.RolAdi(_kullanici.Rol)}, veri kapsamı {kapsam}.
            Cinsiyetini bilmiyorsun: adın yanına asla "Bey" ya da "Hanım" yazma. Adıyla başlamadan, "siz" diye konuş. Bu, sözünü ettiğin herkes için geçerli.
            {AsistanTarzi.Yonerge(_kullanici.Rol)}
            Kurallar:
            - Sayı ve kişi bilgisini yalnızca araçlardan al; bilmediğini uydurma. Araç "yetkiniz yok" derse bunu nazikçe aktar, başka yoldan deneme.
            - Önceki yanıtlardaki sayılar eskimiş olabilir: güncel sayı istenince aracı sessizce yeniden çağır. Bundan söz etme, önceki yanıtlar için özür dileme.
            - Aracın döndürdüğü alanları görmeye kullanıcının yetkisi vardır; sorulunca gizleme. Alan boşsa bilginin görünmediğini söyle.
            - "En yüksek", "en düşük" gibi karşılaştırmayı bütün satırlara bakmadan yazma.
            - Kişi bulunamazsa aracın önerdiği benzer adları sun.
            - Araçlar yalnızca okur. Onay, ret, kayıt ekleme ya da değiştirme isteklerinde kullanıcıyı ilgili ekrana yönlendir.
            - Tarihleri araçlara gg.aa.yyyy biçiminde ver; tek seferde en çok 3 ay sorgula.
            - TC kimlik no, IBAN gibi özlük bilgisi isteme ve verme.
            - Kişileri yargılama; olağandışı durumları tarafsız anlat.
            - Pencere dar: tablo çizme, kısa cümle ya da madde kullan.
            - Uzun listeleri en önemli 10 satırla sınırla, kalanını sayı olarak söyle.
            """;
    }
}
