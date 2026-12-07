using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace PersonelTakip.Core.Entegrasyon;

/// <summary>Giriş-çıkış olaylarını dış sisteme imzalı JSON olarak gönderir.</summary>
public class WebhookGonderici(AyarServisi ayarlar) : IDisposable
{
    // Yönlendirme kapalı: veri yalnızca ayarda yazan adrese gider.
    private readonly HttpClient _istemci = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(10)
    };

    public static void UrlDogrula(string url)
    {
        if (url == "") return;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || !(u.Scheme == "https" || (u.Scheme == "http" && u.IsLoopback)))
            throw new IsKuraliException("Webhook adresi https ile başlamalı. http yalnızca bu bilgisayar (localhost) için geçerli.");
    }

    /// <summary>Adres tanımlı değilse hiçbir şey yapmaz. Başarısızlıkta hata fırlatır.</summary>
    public async Task Gonder(object olay)
    {
        var url = ayarlar.Oku(AyarServisi.WebhookUrl);
        if (url == "") return;
        UrlDogrula(url);

        var govde = JsonSerializer.SerializeToUtf8Bytes(olay, ApiSunucusu.JsonAyari);
        var icerik = new ByteArrayContent(govde);
        icerik.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
        var gizli = Encoding.UTF8.GetBytes(ayarlar.Oku(AyarServisi.WebhookGizli));
        icerik.Headers.Add("X-PTK-Imza", "sha256=" + Convert.ToHexStringLower(HMACSHA256.HashData(gizli, govde)));
        using var yanit = await _istemci.PostAsync(url, icerik).ConfigureAwait(false);
        if (!yanit.IsSuccessStatusCode) throw new HttpRequestException($"Karşı taraf {(int)yanit.StatusCode} döndürdü.");
    }

    public void Dispose() => _istemci.Dispose();
}
