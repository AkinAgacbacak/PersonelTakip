using Microsoft.Data.SqlClient;
using PersonelTakip.Core;

namespace PersonelTakip.Data;

public class SqlPersonelDeposu(Veritabani vt) : SqlDepo<Personel>(vt)
{
    protected override string Tablo => "Personel";

    protected override string SecmeSql => """
        SELECT p.Id, p.Tur, p.Ad, p.Soyad, p.IseGirisTarihi, p.BirimUcret, p.Miktar, d.Id, d.Ad,
               p.QrAnahtar, p.SubeId
        FROM Personel p LEFT JOIN Departman d ON d.Id = p.DepartmanId
        ORDER BY p.Ad, p.Soyad
        """;

    protected override Dictionary<string, object?> Degerler(Personel p) => new()
    {
        ["Tur"] = p.Tur.ToString(),
        ["Ad"] = p.Ad,
        ["Soyad"] = p.Soyad,
        ["DepartmanId"] = p.Departman?.Id,
        ["SubeId"] = p.Sube?.Id,
        ["QrAnahtar"] = p.QrAnahtar,
        ["IseGirisTarihi"] = p.IseGirisTarihi.Date,
        ["BirimUcret"] = p.BirimUcret,
        ["Miktar"] = p is PuantajliPersonel pp ? pp.Miktar : 0m
    };

    protected override List<Personel> Oku(SqlDataReader r)
    {
        var subeler = new SqlSubeDeposu(Vt).HepsiniGetir().ToDictionary(s => s.Id);
        var liste = new List<Personel>();
        while (r.Read())
        {
            var personel = PersonelFabrikasi.Olustur(Enum.Parse<PersonelTuru>(r.GetString(1)));
            personel.Id = r.GetInt32(0);
            personel.Ad = r.GetString(2);
            personel.Soyad = r.GetString(3);
            personel.IseGirisTarihi = r.GetDateTime(4);
            personel.BirimUcret = r.GetDecimal(5);
            if (personel is PuantajliPersonel puantajli) puantajli.Miktar = r.GetDecimal(6);
            if (!r.IsDBNull(7)) personel.Departman = new Departman { Id = r.GetInt32(7), Ad = r.GetString(8) };
            personel.QrAnahtar = (byte[])r["QrAnahtar"];
            if (r["SubeId"] is int subeId) personel.Sube = subeler[subeId];
            liste.Add(personel);
        }
        return liste;
    }
}
