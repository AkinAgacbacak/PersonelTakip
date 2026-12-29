namespace PersonelTakip.Core.YapayZeka;

public enum YzSaglayici { Kapali, Grok, Ollama, Claude }

/// <summary>
/// Yapay zekâ bağlantısı. Grok (xAI) ve Ollama ikisi de OpenAI uyumlu "/v1/chat/completions" sunduğu için
/// aynı istemciyi paylaşır; Claude resmî Anthropic SDK ile bağlanır.
/// </summary>
public record YapayZekaAyarlari(YzSaglayici Saglayici, string Adres, string Model, string Anahtar)
{
    public const string SaglayiciAnahtari = "YzSaglayici", AdresAnahtari = "YzAdres", ModelAnahtari = "YzModel";

    /// <summary>Anahtar dosyası yoksa anahtar bu ortam değişkeninden okunur; bkz. <see cref="AnahtarDosyasi"/>.</summary>
    public const string GrokOrtamDegiskeni = "XAI_API_KEY", ClaudeOrtamDegiskeni = "ANTHROPIC_API_KEY";

    public static readonly YapayZekaAyarlari Kapali = new(YzSaglayici.Kapali, "", "", "");

    public static YapayZekaAyarlari Varsayilan(YzSaglayici saglayici) => saglayici switch
    {
        YzSaglayici.Grok => new(saglayici, "https://api.x.ai/v1", "grok-4", ""),
        YzSaglayici.Claude => new(saglayici, "https://api.anthropic.com", "claude-haiku-5-5", ""),
        // Yerel modelde araç çağırma desteği olmalı (qwen3, llama3.1, mistral-nemo gibi).
        YzSaglayici.Ollama => new(saglayici, "http://localhost:11434/v1", "qwen3:8b", ""),
        _ => Kapali
    };

    /// <summary>Ollama anahtar istemez; Claude ve Grok için anahtar dosyada ya da ortam değişkeninde olmalı.</summary>
    public bool Hazir => Saglayici switch
    {
        YzSaglayici.Grok or YzSaglayici.Claude => Adres != "" && Model != "" && GecerliAnahtar != "",
        YzSaglayici.Ollama => Adres != "" && Model != "",
        _ => false
    };

    /// <summary>Dosyadaki anahtar boşsa ortam değişkeni. Ollama OpenAI istemcisi boş anahtar kabul etmediği için yer tutucu alır.</summary>
    public string GecerliAnahtar => Saglayici switch
    {
        YzSaglayici.Grok => Anahtar != "" ? Anahtar : Environment.GetEnvironmentVariable(GrokOrtamDegiskeni) ?? "",
        YzSaglayici.Claude => Anahtar != "" ? Anahtar : Environment.GetEnvironmentVariable(ClaudeOrtamDegiskeni) ?? "",
        YzSaglayici.Ollama => Anahtar != "" ? Anahtar : "ollama",
        _ => ""
    };

    /// <summary>Kişisel veri bu bilgisayardan çıkıyor mu? Ollama yerel adreste çalışıyorsa çıkmaz.</summary>
    public bool DisaGider => Saglayici is YzSaglayici.Grok or YzSaglayici.Claude
        || (Saglayici == YzSaglayici.Ollama && Uri.TryCreate(Adres, UriKind.Absolute, out var u) && !u.IsLoopback);

    /// <summary>Sağlayıcı hiç seçilmemişse ve Claude anahtar dosyası varsa Claude kendiliğinden açılır. Bilerek kapatıldıysa kapalı kalır.</summary>
    public static YapayZekaAyarlari Oku(AyarServisi ayarlar, string? anahtarKlasoru = null)
    {
        var secim = ayarlar.Oku(SaglayiciAnahtari);
        if (secim == "" && AnahtarDosyasi.Oku(YzSaglayici.Claude, anahtarKlasoru) != "") secim = nameof(YzSaglayici.Claude);
        if (!Enum.TryParse<YzSaglayici>(secim, out var s) || s == YzSaglayici.Kapali) return Kapali;
        var v = Varsayilan(s);
        return new(s, ayarlar.Oku(AdresAnahtari, v.Adres), ayarlar.Oku(ModelAnahtari, v.Model), AnahtarDosyasi.Oku(s, anahtarKlasoru));
    }

    public void Yaz(AyarServisi ayarlar)
    {
        if (Saglayici != YzSaglayici.Kapali)
        {
            if (!Uri.TryCreate(Adres, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https"))
                throw new IsKuraliException("Yapay zekâ adresi http:// ya da https:// ile başlamalı.");
            // Anahtar ve personel verisi şifresiz ağda gitmesin; yerel Ollama hariç.
            if (u.Scheme == "http" && !u.IsLoopback)
                throw new IsKuraliException("Bu bilgisayar dışındaki yapay zekâ adresi https:// olmalı.");
            if (Model.Trim() == "") throw new IsKuraliException("Model adı boş olamaz.");
        }
        ayarlar.Yaz(SaglayiciAnahtari, Saglayici.ToString());
        ayarlar.Yaz(AdresAnahtari, Adres.Trim());
        ayarlar.Yaz(ModelAnahtari, Model.Trim());
    }
}
