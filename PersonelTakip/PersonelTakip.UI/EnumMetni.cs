using DevExpress.XtraEditors;
using PersonelTakip.Core;

namespace PersonelTakip.UI;

/// <summary>Enum değerlerinin ekranda görünen Türkçe karşılıkları. Veritabanı enum adını saklamaya devam eder.</summary>
public static class EnumMetni
{
    public static string Metin(this Enum deger) => deger switch
    {
        PersonelTuru.TamZamanli => "Tam zamanlı",
        Core.YapayZeka.AnomaliOnemi.Kritik => "Kritik",
        Core.YapayZeka.AnomaliOnemi.Dikkat => "Dikkat",
        Core.YapayZeka.AnomaliOnemi.Bilgi => "Bilgi",
        Core.YapayZeka.YzSaglayici.Kapali => "Kapalı",
        Core.YapayZeka.YzSaglayici.Claude => "Claude (Anthropic)",
        Core.YapayZeka.YzSaglayici.Grok => "Grok (xAI)",
        Core.YapayZeka.YzSaglayici.Ollama => "Ollama (yerel)",
        IzinTuru.Yillik => "Yıllık",
        IzinTuru.Saatlik => "Saatlik",
        IzinTuru.Ucretsiz => "Ücretsiz",
        OnayDurumu.Onaylandi => "Onaylandı",
        Rol.Yonetici => "Yönetici",
        Rol.SubeYetkilisi or Rol.InsanKaynaklari or Rol.Muhasebe or Rol.DepartmanYoneticisi or Rol.VardiyaAmiri
            => YetkiProfili.RolAdi((Rol)deger),
        IslemYontemi.KonumSecimi => "Konum seçimi",
        IslemYontemi.SubeQr => "Şube QR",
        IslemYontemi.KisiselQr => "Kişisel QR",
        IslemYontemi.KartQr => "QR kart",
        IslemYontemi.Api => "API",
        IslemTuru.Giris => "Giriş",
        IslemTuru.Cikis => "Çıkış",
        GunDurumu.Calisti => "Çalıştı",
        GunDurumu.Iceride => "İçeride",
        GunDurumu.Izinli => "İzinli",
        GunDurumu.Devamsiz => "Devamsız",
        GunDurumu.PlanYok => "Plan yok",
        GunDurumu.Tatil => "Tatil",
        DemirbasTuru.Arac => "Araç",
        DemirbasTuru.Diger => "Diğer",
        DemirbasDurumu.Arizali => "Arızalı",
        BelgeTuru.Sozlesme => "Sözleşme",
        BelgeTuru.SaglikRaporu => "Sağlık raporu",
        BelgeTuru.Diger => "Diğer",
        BildirimTuru.GirisCikis => "Giriş-çıkış",
        BildirimTuru.Hatirlatici => "Hatırlatıcı",
        BildirimTuru.Suphe => "Şüphe",
        HaftaGunleri.Sali => "Salı",
        HaftaGunleri.Carsamba => "Çarşamba",
        HaftaGunleri.Persembe => "Perşembe",
        HaftaGunleri.HaftaIci => "Hafta içi",
        HaftaGunleri gunler => string.Join(", ", Enum.GetValues<HaftaGunleri>()
            .Where(g => int.PopCount((int)g) == 1 && gunler.HasFlag(g)).Select(g => g == gunler ? g.ToString() : g.Metin())),
        _ => deger.ToString()
    };

    public static void EnumDoldur<T>(this ComboBoxEdit kutu) where T : struct, Enum
    {
        kutu.Properties.Items.AddRange(Enum.GetValues<T>());
        kutu.Properties.CustomItemDisplayText += (_, e) => { if (e.Item is Enum deger) e.DisplayText = deger.Metin(); };
        kutu.Properties.CustomDisplayText += (_, e) => { if (e.Value is Enum deger) e.DisplayText = deger.Metin(); };
    }
}
