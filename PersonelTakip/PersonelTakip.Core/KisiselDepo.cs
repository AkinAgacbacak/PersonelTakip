namespace PersonelTakip.Core;

/// <summary>
/// Gerçek depoyu sarar (decorator). Yalnızca izin verilen kayıtları gösterir ve değiştirir.
/// Verilmeyen yetki kapalıdır.
/// </summary>
public class KisiselDepo<T>(IDepo<T> ic, Func<T, bool> gorebilir, Func<T, bool>? ekleyebilir = null,
    Func<T, bool>? guncelleyebilir = null, Func<T, bool>? silebilir = null) : IDepo<T> where T : Varlik
{
    public List<T> HepsiniGetir() => ic.HepsiniGetir().Where(gorebilir).ToList();

    public void Ekle(T varlik)
    {
        Denetle(gorebilir(varlik) && ekleyebilir?.Invoke(varlik) == true);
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
