namespace PersonelTakip.Core;

/// <summary>Tür bilgisinden doğru sınıfın nesnesini üretir. Yeni tür eklenince yalnızca burası değişir.</summary>
public static class PersonelFabrikasi
{
    public static Personel Olustur(PersonelTuru tur) => tur switch
    {
        PersonelTuru.TamZamanli => new TamZamanliPersonel(),
        PersonelTuru.Saatlik => new SaatlikPersonel(),
        PersonelTuru.Stajyer => new Stajyer(),
        _ => throw new ArgumentOutOfRangeException(nameof(tur))
    };
}
