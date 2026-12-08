namespace PersonelTakip.Core;

/// <summary>
/// Gerçek depoyu sarar (decorator). Yalnızca izin verilen kayıtları gösterir ve değiştirir.
/// Verilmeyen yetki kapalıdır.
/// </summary>
public class KisiselDepo<T>(IDepo<T> ic, Func<T, bool> gorebilir, Func<T, bool>? ekleyebilir = null,
    Func<T, bool>? guncelleyebilir = null, Func<T, bool>? silebilir = null) : IDepo<T> where T : Varlik
{
    public List<T> HepsiniGetir() => ic.HepsiniGetir().Where(gorebilir).ToList();

    /// <summary>Süzgeçsiz iç depo. Yalnızca benzersizlik denetimleri kullanır; bkz. <see cref="DepoUzantilari.Tumu{T}"/>.</summary>
    internal IDepo<T> Ic => ic;

    public void Ekle(T varlik)
    {
        // Ekleme kuralı görünürlüğü kendisi içerir; böylece yalnızca yazılabilen kayıt da olur (ör. genel bildirim).
        Denetle(ekleyebilir?.Invoke(varlik) == true);
        ic.Ekle(varlik);
    }

    public void Guncelle(T varlik)
    {
        Denetle(guncelleyebilir is not null && HepsiniGetir().Any(v => v.Id == varlik.Id && guncelleyebilir(v)));
        ic.Guncelle(varlik);
    }

    public void Sil(int id)
    {
        Denetle(silebilir is not null && HepsiniGetir().Any(v => v.Id == id && silebilir(v)));
        ic.Sil(id);
    }

    private static void Denetle(bool yetkili)
    {
        if (!yetkili) throw new IsKuraliException("Bu işlem için yetkiniz yok.");
    }
}

/// <summary>
/// Benzersizlik kuralları (aynı TC, aynı kullanıcı adı, kişi başına tek hesap) bütün kayıtlara bakmalıdır:
/// şube müdürü başka şubedeki kaydı göremez ama onunla çakışan kayıt da açamamalı. Sonuç yalnızca evet/hayır olarak kullanılır.
/// </summary>
public static class DepoUzantilari
{
    internal static List<T> Tumu<T>(this IDepo<T> depo) where T : Varlik =>
        depo is KisiselDepo<T> kisisel ? kisisel.Ic.HepsiniGetir() : depo.HepsiniGetir();

    /// <summary>Alınmış kullanıcı adları (öneri çakışmasın diye). Hesabın kime ait olduğu verilmez.</summary>
    public static List<string> AlinmisKullaniciAdlari(this IDepo<Kullanici> depo) => depo.Tumu().Select(k => k.KullaniciAdi).ToList();
}
