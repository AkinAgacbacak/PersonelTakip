namespace PersonelTakip.Core;

public class TamZamanliPersonel : Personel
{
    /// <summary>Aylık ücrette bir ay 30 gün sayılır.</summary>
    public const int AydakiGun = 30;

    /// <summary>Aylık ücretin saat karşılığı için bölen: haftada 45 saat, günde 7,5 saat, ayda 30 gün.</summary>
    public const int AydakiSaat = 225;

    public override PersonelTuru Tur => PersonelTuru.TamZamanli;

    public override decimal MaasHesapla() => BirimUcret;

    public override decimal FazlaMesaiUcreti(int dakika) =>
        Math.Round(BirimUcret / AydakiSaat * 1.5m * dakika / 60, 2);

    public override decimal UcretsizIzinKesintisi(int gun) =>
        Math.Round(BirimUcret / AydakiGun * Math.Min(gun, AydakiGun), 2);
}
