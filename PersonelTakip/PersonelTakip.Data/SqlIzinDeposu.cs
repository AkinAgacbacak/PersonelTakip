using Microsoft.Data.SqlClient;
using PersonelTakip.Core;

namespace PersonelTakip.Data;

public class SqlIzinDeposu(Veritabani vt) : SqlDepo<Izin>(vt)
{
    protected override string Tablo => "Izin";

    protected override string SecmeSql =>
        "SELECT Id, PersonelId, Tur, Baslangic, Bitis, Durum, Aciklama, BasSaat, BitSaat FROM Izin ORDER BY Baslangic DESC";

    protected override Dictionary<string, object?> Degerler(Izin i) => new()
    {
        ["PersonelId"] = i.Personel.Id,
        ["Tur"] = i.Tur.ToString(),
        ["Baslangic"] = i.Baslangic,
        ["Bitis"] = i.Bitis,
        ["Durum"] = i.Durum.ToString(),
        ["Aciklama"] = i.Aciklama,
        ["BasSaat"] = (i as SaatlikIzin)?.BaslangicSaati,
        ["BitSaat"] = (i as SaatlikIzin)?.BitisSaati
    };

    protected override List<Izin> Oku(SqlDataReader r)
    {
        var personeller = new SqlPersonelDeposu(Vt).HepsiniGetir().ToDictionary(p => p.Id);
        var liste = new List<Izin>();
        while (r.Read())
        {
            var izin = Izin.Olustur(Enum.Parse<IzinTuru>(r.GetString(2)), personeller[r.GetInt32(1)],
                r.GetDateTime(3), r.GetDateTime(4), Enum.Parse<OnayDurumu>(r.GetString(5)),
                r["BasSaat"] as TimeSpan?, r["BitSaat"] as TimeSpan?);
            izin.Id = r.GetInt32(0);
            izin.Aciklama = r.GetString(6);
            liste.Add(izin);
        }
        return liste;
    }
}
