using Microsoft.Data.SqlClient;
using PersonelTakip.Core;

namespace PersonelTakip.Data;

/// <summary>Ortak SQL işlemleri. Alt sınıf yalnızca tablosunu, kolonlarını ve dönüşümü tanımlar.</summary>
public abstract class SqlDepo<T>(Veritabani vt) : IDepo<T> where T : Varlik
{
    private const int YabanciAnahtarHatasi = 547;
    private const int TekrarHatasi = 2627;

    protected Veritabani Vt { get; } = vt;

    protected abstract string Tablo { get; }

    /// <summary>Id dışındaki kolonlar ve nesneden alınan değerleri.</summary>
    protected abstract Dictionary<string, object?> Degerler(T varlik);

    protected abstract List<T> Oku(SqlDataReader okuyucu);

    protected virtual string SecmeSql => $"SELECT * FROM [{Tablo}] ORDER BY Id";

    public List<T> HepsiniGetir()
    {
        using var baglanti = Vt.Ac();
        using var komut = new SqlCommand(SecmeSql, baglanti);
        using var okuyucu = komut.ExecuteReader();
        return Oku(okuyucu);
    }

    public void Ekle(T varlik)
    {
        var degerler = Degerler(varlik);
        var kolonlar = string.Join(", ", degerler.Keys);
        var parametreler = string.Join(", ", degerler.Keys.Select(k => "@" + k));
        varlik.Id = (int)Calistir(
            $"INSERT INTO [{Tablo}] ({kolonlar}) OUTPUT INSERTED.Id VALUES ({parametreler})", degerler)!;
    }

    public void Guncelle(T varlik)
    {
        var degerler = Degerler(varlik);
        var atamalar = string.Join(", ", degerler.Keys.Select(k => $"{k} = @{k}"));
        degerler["Id"] = varlik.Id;
        Calistir($"UPDATE [{Tablo}] SET {atamalar} WHERE Id = @Id", degerler);
    }

    public void Sil(int id) => Calistir($"DELETE FROM [{Tablo}] WHERE Id = @Id", new() { ["Id"] = id });

    protected Dictionary<int, Personel> Personeller() =>
        new SqlPersonelDeposu(Vt).HepsiniGetir().ToDictionary(p => p.Id);

    protected static TEnum EnumOku<TEnum>(object deger) where TEnum : struct, Enum => Enum.Parse<TEnum>((string)deger);

    // Değerler SQL metnine eklenmez, parametreyle gönderilir: SQL injection'ı önler.
    private object? Calistir(string sql, Dictionary<string, object?> degerler)
    {
        using var baglanti = Vt.Ac();
        using var komut = new SqlCommand(sql, baglanti);
        foreach (var (ad, deger) in degerler)
            komut.Parameters.AddWithValue("@" + ad, deger ?? DBNull.Value);
        try
        {
            return komut.ExecuteScalar();
        }
        catch (SqlException e) when (e.Number == YabanciAnahtarHatasi)
        {
            throw new IsKuraliException("Bu kayıt başka kayıtlarda kullanılıyor, silinemez.");
        }
        catch (SqlException e) when (e.Number == TekrarHatasi)
        {
            throw new IsKuraliException("Aynı adda bir kayıt zaten var.");
        }
    }
}
