using Microsoft.Data.SqlClient;
using PersonelTakip.Core;

namespace PersonelTakip.Data;

public class SqlDepartmanDeposu(Veritabani vt) : SqlDepo<Departman>(vt)
{
    protected override string Tablo => "Departman";

    protected override string SecmeSql => "SELECT Id, Ad FROM Departman ORDER BY Ad";

    protected override Dictionary<string, object?> Degerler(Departman d) => new() { ["Ad"] = d.Ad };

    protected override List<Departman> Oku(SqlDataReader r)
    {
        var liste = new List<Departman>();
        while (r.Read()) liste.Add(new Departman { Id = r.GetInt32(0), Ad = r.GetString(1) });
        return liste;
    }
}
