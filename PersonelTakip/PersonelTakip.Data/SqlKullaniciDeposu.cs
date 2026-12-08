using Microsoft.Data.SqlClient;
using PersonelTakip.Core;

namespace PersonelTakip.Data;

public class SqlKullaniciDeposu(Veritabani vt) : SqlDepo<Kullanici>(vt)
{
    protected override string Tablo => "Kullanici";

    protected override string SecmeSql =>
        "SELECT Id, KullaniciAdi, Rol, PersonelId, SifreHash, SifreDegistirmeli FROM Kullanici ORDER BY KullaniciAdi";

    protected override Dictionary<string, object?> Degerler(Kullanici k) => new()
    {
        ["KullaniciAdi"] = k.KullaniciAdi,
        ["Rol"] = k.Rol.ToString(),
        ["PersonelId"] = k.Personel?.Id,
        ["SifreHash"] = k.SifreHash,
        ["SifreDegistirmeli"] = k.SifreDegistirmeli
    };

    protected override List<Kullanici> Oku(SqlDataReader r)
    {
        var personeller = new SqlPersonelDeposu(Vt).HepsiniGetir().ToDictionary(p => p.Id);
        var liste = new List<Kullanici>();
        while (r.Read())
            liste.Add(new Kullanici(r.GetString(1), Enum.Parse<Rol>(r.GetString(2)),
                r.IsDBNull(3) ? null : personeller[r.GetInt32(3)], r.GetString(4), r.GetBoolean(5)) { Id = r.GetInt32(0) });
        return liste;
    }
}
