using System.Net;
using System.Security.Cryptography;

namespace PersonelTakip.Core.Entegrasyon;

/// <summary>Uygulama açık olduğu sürece API'yi çalıştırır ve giriş-çıkışları webhook'a iletir.</summary>
public sealed class EntegrasyonServisi : IDisposable
{
    private readonly Depolar _depolar;
    private readonly WebhookGonderici _webhook;
    private ApiSunucusu? _api;

    public EntegrasyonServisi(Depolar depolar)
    {
        _depolar = depolar;
        Ayarlar = new AyarServisi(depolar.Ayarlar);
        Pdks = new PdksServisi(depolar);
        _webhook = new WebhookGonderici(Ayarlar);
        Pdks.IslemYapildi += (k, tur, zaman) => _ = Task.Run(() => WebhookGonder(new
        {
            Olay = tur, Zaman = zaman, PersonelId = k.Personel.Id, k.Personel.AdSoyad, Sube = k.Sube?.Ad, k.Yontem, k.Durum
        }));
    }

    public AyarServisi Ayarlar { get; }
    public PdksServisi Pdks { get; }
    public string ApiDurumu { get; private set; } = "Kapalı";

    /// <summary>Ayarlara göre API'yi açar veya kapatır.</summary>
    public void ApiyiBaslat()
    {
        _api?.Dispose();
        _api = null;
        ApiDurumu = "Kapalı";
        if (Ayarlar.Oku(AyarServisi.ApiAcik) != "1") return;
        var port = int.Parse(Ayarlar.Oku(AyarServisi.ApiPort, "5080"));
        try
        {
            _api = new ApiSunucusu(_depolar, Pdks, port, Ayarlar.Oku(AyarServisi.ApiAnahtarHash));
            ApiDurumu = $"Açık: http://localhost:{port}/api";
        }
        catch (Exception e) when (e is HttpListenerException or IsKuraliException)
        {
            ApiDurumu = $"Açılamadı: {e.Message}";
        }
    }

    /// <summary>Webhook imza anahtarı yoksa üretir.</summary>
    public string WebhookGizliAnahtari()
    {
        var gizli = Ayarlar.Oku(AyarServisi.WebhookGizli);
        if (gizli != "") return gizli;
        gizli = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        Ayarlar.Yaz(AyarServisi.WebhookGizli, gizli);
        return gizli;
    }

    public Task WebhookDene() => _webhook.Gonder(new { Olay = "Deneme", Zaman = DateTime.Now });

    public void Dispose()
    {
        _api?.Dispose();
        _webhook.Dispose();
    }

    private async Task WebhookGonder(object olay)
    {
        try
        {
            await _webhook.Gonder(olay);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IsKuraliException or ObjectDisposedException)
        {
            // Giriş-çıkış zaten kaydedildi; gönderilemediği yöneticiye bildirilir.
            _depolar.Bildirimler.Ekle(new Bildirim { Tur = BildirimTuru.Sistem, Kaynak = BildirimKaynagi.Entegrasyon, Baslik = "Webhook gönderilemedi", Metin = e.Message });
        }
    }
}
