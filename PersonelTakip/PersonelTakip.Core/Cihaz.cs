namespace PersonelTakip.Core;

/// <summary>Personelin giriş-çıkış yaptığı bilgisayar.</summary>
public class Cihaz : Varlik
{
    public Cihaz(Personel personel, string kimlik, string ad, OnayDurumu durum)
    {
        Personel = personel;
        Kimlik = kimlik;
        Ad = ad;
        Durum = durum;
    }

    public Personel Personel { get; }
    public string Kimlik { get; }
    public string Ad { get; }
    public OnayDurumu Durum { get; set; }
}

/// <summary>Anahtar-değer biçiminde uygulama ayarı.</summary>
public class Ayar : Varlik
{
    public required string Anahtar { get; init; }
    public string Deger { get; set; } = "";
}

public class AyarServisi(IDepo<Ayar> depo)
{
    public const string ApiAcik = "ApiAcik", ApiAnahtarHash = "ApiAnahtarHash", ApiPort = "ApiPort",
        WebhookUrl = "WebhookUrl", WebhookGizli = "WebhookGizli";

    public string Oku(string anahtar, string varsayilan = "") =>
        depo.HepsiniGetir().FirstOrDefault(a => a.Anahtar == anahtar)?.Deger ?? varsayilan;

    public void Yaz(string anahtar, string deger)
    {
        if (depo.HepsiniGetir().FirstOrDefault(a => a.Anahtar == anahtar) is { } ayar)
        {
            ayar.Deger = deger;
            depo.Guncelle(ayar);
        }
        else depo.Ekle(new Ayar { Anahtar = anahtar, Deger = deger });
    }
}
