using Microsoft.Data.SqlClient;
using PersonelTakip.Core;

namespace PersonelTakip.Data;

public class SqlGirisCikisDeposu(Veritabani vt) : SqlDepo<GirisCikis>(vt)
{
    protected override string Tablo => "GirisCikis";

    protected override string SecmeSql => "SELECT * FROM GirisCikis ORDER BY Giris DESC";

    protected override Dictionary<string, object?> Degerler(GirisCikis k) => new()
    {
        ["PersonelId"] = k.Personel.Id,
        ["Giris"] = k.Giris,
        ["Cikis"] = k.Cikis,
        ["SubeId"] = k.Sube?.Id,
        ["Yontem"] = k.Yontem.ToString(),
        ["CihazKimligi"] = k.CihazKimligi,
        ["KonumDisiNedeni"] = k.KonumDisiNedeni,
        ["Mazeret"] = k.Mazeret,
        ["Suphe"] = k.Suphe,
        ["Durum"] = k.Durum.ToString(),
        ["MolaDakika"] = k.MolaDakika,
        ["MolaBaslangic"] = k.MolaBaslangic
    };

    protected override List<GirisCikis> Oku(SqlDataReader r)
    {
        var personeller = Personeller();
        var subeler = new SqlSubeDeposu(Vt).HepsiniGetir().ToDictionary(s => s.Id);
        var liste = new List<GirisCikis>();
        while (r.Read())
        {
            var kayit = new GirisCikis(personeller[(int)r["PersonelId"]], (DateTime)r["Giris"], r["Cikis"] as DateTime?,
                (int)r["MolaDakika"], r["MolaBaslangic"] as DateTime?, EnumOku<OnayDurumu>(r["Durum"]))
            {
                Id = (int)r["Id"],
                Sube = r["SubeId"] is int s ? subeler[s] : null,
                Yontem = EnumOku<IslemYontemi>(r["Yontem"]),
                CihazKimligi = (string)r["CihazKimligi"],
                KonumDisiNedeni = (string)r["KonumDisiNedeni"],
                Mazeret = (string)r["Mazeret"]
            };
            kayit.SupheEkle((string)r["Suphe"]);
            liste.Add(kayit);
        }
        return liste;
    }
}
