namespace PersonelTakip.Core;

/// <summary>Ücreti çalıştığı saate veya güne bağlı olan personel.</summary>
public abstract class PuantajliPersonel : Personel
{
    private decimal _miktar;

    /// <summary>Elle girilen aylık miktar (saat veya gün). Ayda giriş-çıkış kaydı yoksa kullanılır.</summary>
    public decimal Miktar
    {
        get => _miktar;
        set => _miktar = value >= 0
            ? value
            : throw new ArgumentException("Çalışma miktarı negatif olamaz.");
    }

    public sealed override decimal MaasHesapla() => UcretHesapla(Miktar);

    public sealed override decimal AylikKazanc(IReadOnlyCollection<GirisCikis> aydakiKayitlar) =>
        UcretHesapla(aydakiKayitlar.Count > 0 ? MiktarHesapla(aydakiKayitlar) : Miktar);

    protected abstract decimal UcretHesapla(decimal miktar);

    /// <summary>Kayıtlardan çalışılan miktarı çıkarır: saatlikte saat, stajyerde gün.</summary>
    protected abstract decimal MiktarHesapla(IEnumerable<GirisCikis> kayitlar);
}
