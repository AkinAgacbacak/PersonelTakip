using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PersonelTakip.Core.Entegrasyon;

/// <summary>
/// Yalnızca bu bilgisayardan erişilen küçük REST API. Her istek X-Api-Key başlığı ister. Ücret bilgisi vermez.
/// GET /api/personeller, GET /api/giris-cikis?gun=2026-12-07, POST /api/giris-cikis {"personelId":1,"islem":"Giris"}
/// </summary>
public sealed class ApiSunucusu : IDisposable
{
    private const int EnBuyukGovde = 4096;

    public static readonly JsonSerializerOptions JsonAyari = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly Depolar _depolar;
    private readonly PdksServisi _pdks;
    private readonly byte[] _anahtarHash;
    private readonly HttpListener _dinleyici = new();

    private record IslemIstegi(int PersonelId, IslemTuru Islem);

    public ApiSunucusu(Depolar depolar, PdksServisi pdks, int port, string anahtarHash)
    {
        if (anahtarHash == "") throw new IsKuraliException("Önce API anahtarı üretin.");
        _depolar = depolar;
        _pdks = pdks;
        _anahtarHash = Convert.FromHexString(anahtarHash);
        _dinleyici.Prefixes.Add($"http://localhost:{port}/");
        _dinleyici.Start();
        _ = Task.Run(Dinle);
    }

    /// <summary>Anahtarın kendisi bir kez gösterilir, veritabanında yalnızca hash'i saklanır.</summary>
    public static (string Anahtar, string Hash) AnahtarUret()
    {
        var anahtar = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        return (anahtar, Hash(anahtar));
    }

    public void Dispose() => _dinleyici.Close();

    private static string Hash(string anahtar) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));

    private async Task Dinle()
    {
        while (_dinleyici.IsListening)
        {
            HttpListenerContext istek;
            try { istek = await _dinleyici.GetContextAsync(); }
            catch (Exception e) when (e is HttpListenerException or ObjectDisposedException or InvalidOperationException) { return; }
            _ = Task.Run(() => Isle(istek));
        }
    }

    private void Isle(HttpListenerContext baglam)
    {
        try
        {
            var (kod, govde) = Yanitla(baglam.Request);
            var veri = JsonSerializer.SerializeToUtf8Bytes(govde, JsonAyari);
            baglam.Response.StatusCode = kod;
            baglam.Response.ContentType = "application/json; charset=utf-8";
            baglam.Response.ContentLength64 = veri.Length;
            baglam.Response.OutputStream.Write(veri);
            baglam.Response.Close();
        }
        catch (Exception e) when (e is HttpListenerException or ObjectDisposedException or IOException)
        {
            // İstemci bağlantıyı kesti; yapılacak bir şey yok.
        }
    }

    private (int Kod, object Govde) Yanitla(HttpListenerRequest istek)
    {
        try
        {
            var gelen = Convert.FromHexString(Hash(istek.Headers["X-Api-Key"] ?? ""));
            if (!CryptographicOperations.FixedTimeEquals(gelen, _anahtarHash)) return (401, new { hata = "Geçersiz API anahtarı." });

            return (istek.HttpMethod, istek.Url!.AbsolutePath) switch
            {
                ("GET", "/api/personeller") => (200, _depolar.Personeller.HepsiniGetir()
                    .Select(p => new { p.Id, p.AdSoyad, Departman = p.Departman?.Ad, Sube = p.Sube?.Ad })),
                ("GET", "/api/giris-cikis") => (200, Kayitlar(istek.QueryString["gun"])),
                ("POST", "/api/giris-cikis") => (200, IslemYap(istek)),
                _ => (404, new { hata = "Bulunamadı." })
            };
        }
        catch (Exception e) when (e is IsKuraliException or JsonException)
        {
            return (400, new { hata = e is JsonException ? "Geçersiz JSON." : e.Message });
        }
        catch (Exception)
        {
            return (500, new { hata = "Sunucu hatası." }); // Ayrıntı dışarı verilmez.
        }
    }

    private object Kayitlar(string? gunMetni)
    {
        var gun = DateTime.Today;
        if (gunMetni is not null && !DateTime.TryParseExact(gunMetni, "yyyy-MM-dd", null, 0, out gun))
            throw new IsKuraliException("gun, yyyy-AA-gg biçiminde olmalı.");
        return _depolar.GirisCikislar.HepsiniGetir().Where(k => k.Giris.Date == gun).Select(Ozet).ToList();
    }

    private object IslemYap(HttpListenerRequest istek)
    {
        if (istek.ContentLength64 is <= 0 or > EnBuyukGovde) throw new IsKuraliException("Gövde boş veya çok büyük.");
        var veri = JsonSerializer.Deserialize<IslemIstegi>(istek.InputStream, JsonAyari) ?? throw new JsonException();
        var p = _depolar.Personeller.HepsiniGetir().FirstOrDefault(x => x.Id == veri.PersonelId)
            ?? throw new IsKuraliException("Personel bulunamadı.");
        return Ozet(_pdks.Isle(p, veri.Islem, new IslemBilgisi(IslemYontemi.Api)));
    }

    private static object Ozet(GirisCikis k) => new
    {
        k.Id, PersonelId = k.Personel.Id, k.Personel.AdSoyad, k.Giris, k.Cikis, k.MolaDakika, Sube = k.Sube?.Ad, k.Yontem, k.Durum
    };
}
