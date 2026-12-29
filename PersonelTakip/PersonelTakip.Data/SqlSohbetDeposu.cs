using System.Text.Json;
using Microsoft.Data.SqlClient;
using PersonelTakip.Core.YapayZeka;

namespace PersonelTakip.Data;

public class SqlSohbetDeposu(Veritabani vt) : SqlDepo<Sohbet>(vt)
{
    protected override string Tablo => "Sohbet";

    protected override Dictionary<string, object?> Degerler(Sohbet s) => new()
    {
        ["KullaniciId"] = s.KullaniciId, ["Baslik"] = s.Baslik, ["Guncelleme"] = s.Guncelleme,
        ["Mesajlar"] = JsonSerializer.Serialize(s.Mesajlar)
    };

    protected override List<Sohbet> Oku(SqlDataReader r)
    {
        var liste = new List<Sohbet>();
        while (r.Read())
            liste.Add(new Sohbet
            {
                Id = (int)r["Id"], KullaniciId = (int)r["KullaniciId"], Baslik = (string)r["Baslik"], Guncelleme = (DateTime)r["Guncelleme"],
                Mesajlar = JsonSerializer.Deserialize<List<SohbetMesaji>>((string)r["Mesajlar"]) ?? []
            });
        return liste;
    }
}
