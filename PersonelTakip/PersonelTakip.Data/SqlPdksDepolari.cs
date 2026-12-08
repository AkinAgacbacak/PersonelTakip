using Microsoft.Data.SqlClient;
using PersonelTakip.Core;

namespace PersonelTakip.Data;

public class SqlSubeDeposu(Veritabani vt) : SqlDepo<Sube>(vt)
{
    protected override string Tablo => "Sube";
    protected override string SecmeSql => "SELECT * FROM Sube ORDER BY Ad";

    protected override Dictionary<string, object?> Degerler(Sube s) => new()
    {
        ["Ad"] = s.Ad, ["Enlem"] = s.Konum?.Enlem, ["Boylam"] = s.Konum?.Boylam,
        ["YaricapMetre"] = s.YaricapMetre, ["QrAnahtar"] = s.QrAnahtar
    };

    protected override List<Sube> Oku(SqlDataReader r)
    {
        var liste = new List<Sube>();
        while (r.Read())
            liste.Add(new Sube
            {
                Id = (int)r["Id"], Ad = (string)r["Ad"], YaricapMetre = (int)r["YaricapMetre"],
                QrAnahtar = (byte[])r["QrAnahtar"],
                Konum = r["Enlem"] is double e && r["Boylam"] is double b ? new Konum(e, b) : null
            });
        return liste;
    }
}

public class SqlVardiyaDeposu(Veritabani vt) : SqlDepo<Vardiya>(vt)
{
    protected override string Tablo => "Vardiya";
    protected override string SecmeSql => "SELECT * FROM Vardiya ORDER BY Ad";

    protected override Dictionary<string, object?> Degerler(Vardiya v) => new()
    {
        ["Ad"] = v.Ad, ["Baslangic"] = v.Baslangic, ["Bitis"] = v.Bitis, ["MolaDakika"] = v.MolaDakika,
        ["ToleransDakika"] = v.ToleransDakika, ["Gunler"] = (int)v.Gunler
    };

    protected override List<Vardiya> Oku(SqlDataReader r)
    {
        var liste = new List<Vardiya>();
        while (r.Read())
            liste.Add(new Vardiya
            {
                Id = (int)r["Id"], Ad = (string)r["Ad"], Baslangic = (TimeSpan)r["Baslangic"], Bitis = (TimeSpan)r["Bitis"],
                MolaDakika = (int)r["MolaDakika"], ToleransDakika = (int)r["ToleransDakika"],
                Gunler = (HaftaGunleri)(int)r["Gunler"]
            });
        return liste;
    }
}

public class SqlAtamaDeposu(Veritabani vt) : SqlDepo<VardiyaAtama>(vt)
{
    protected override string Tablo => "VardiyaAtama";
    protected override string SecmeSql => "SELECT * FROM VardiyaAtama ORDER BY Baslangic DESC";

    protected override Dictionary<string, object?> Degerler(VardiyaAtama a) => new()
    {
        ["PersonelId"] = a.Personel.Id, ["VardiyaId"] = a.Vardiya.Id, ["Baslangic"] = a.Baslangic, ["Bitis"] = a.Bitis
    };

    protected override List<VardiyaAtama> Oku(SqlDataReader r)
    {
        var personeller = Personeller();
        var vardiyalar = new SqlVardiyaDeposu(Vt).HepsiniGetir().ToDictionary(v => v.Id);
        var liste = new List<VardiyaAtama>();
        while (r.Read())
            liste.Add(new VardiyaAtama(personeller[(int)r["PersonelId"]], vardiyalar[(int)r["VardiyaId"]],
                (DateTime)r["Baslangic"], r["Bitis"] as DateTime?) { Id = (int)r["Id"] });
        return liste;
    }
}

public class SqlMesaiDeposu(Veritabani vt) : SqlDepo<Mesai>(vt)
{
    protected override string Tablo => "Mesai";
    protected override string SecmeSql => "SELECT * FROM Mesai ORDER BY Gun DESC";

    protected override Dictionary<string, object?> Degerler(Mesai m) => new()
    {
        ["PersonelId"] = m.Personel.Id, ["Gun"] = m.Gun, ["Dakika"] = m.Dakika, ["Aciklama"] = m.Aciklama,
        ["Durum"] = m.Durum.ToString()
    };

    protected override List<Mesai> Oku(SqlDataReader r)
    {
        var personeller = Personeller();
        var liste = new List<Mesai>();
        while (r.Read())
            liste.Add(new Mesai(personeller[(int)r["PersonelId"]], (DateTime)r["Gun"], (int)r["Dakika"],
                (string)r["Aciklama"], EnumOku<OnayDurumu>(r["Durum"])) { Id = (int)r["Id"] });
        return liste;
    }
}

public class SqlBildirimDeposu(Veritabani vt) : SqlDepo<Bildirim>(vt)
{
    protected override string Tablo => "Bildirim";
    protected override string SecmeSql => "SELECT * FROM Bildirim ORDER BY Id DESC";

    protected override Dictionary<string, object?> Degerler(Bildirim b) => new()
    {
        ["PersonelId"] = b.Alici?.Id, ["Tur"] = b.Tur.ToString(), ["Baslik"] = b.Baslik, ["Metin"] = b.Metin,
        ["Zaman"] = b.Zaman, ["Okundu"] = b.Okundu, ["Kaynak"] = b.Kaynak.ToString(), ["KaynakId"] = b.KaynakId
    };

    protected override List<Bildirim> Oku(SqlDataReader r)
    {
        var personeller = Personeller();
        var liste = new List<Bildirim>();
        while (r.Read())
            liste.Add(new Bildirim
            {
                Id = (int)r["Id"], Alici = r["PersonelId"] is int p ? personeller[p] : null,
                Tur = EnumOku<BildirimTuru>(r["Tur"]), Baslik = (string)r["Baslik"], Metin = (string)r["Metin"],
                Zaman = (DateTime)r["Zaman"], Okundu = (bool)r["Okundu"], Kaynak = EnumOku<BildirimKaynagi>(r["Kaynak"]),
                KaynakId = r["KaynakId"] as int?
            });
        return liste;
    }
}

public class SqlCihazDeposu(Veritabani vt) : SqlDepo<Cihaz>(vt)
{
    protected override string Tablo => "Cihaz";

    protected override Dictionary<string, object?> Degerler(Cihaz c) => new()
    {
        ["PersonelId"] = c.Personel.Id, ["Kimlik"] = c.Kimlik, ["Ad"] = c.Ad, ["Durum"] = c.Durum.ToString()
    };

    protected override List<Cihaz> Oku(SqlDataReader r)
    {
        var personeller = Personeller();
        var liste = new List<Cihaz>();
        while (r.Read())
            liste.Add(new Cihaz(personeller[(int)r["PersonelId"]], (string)r["Kimlik"], (string)r["Ad"],
                EnumOku<OnayDurumu>(r["Durum"])) { Id = (int)r["Id"] });
        return liste;
    }
}

public class SqlAyarDeposu(Veritabani vt) : SqlDepo<Ayar>(vt)
{
    protected override string Tablo => "Ayar";

    protected override Dictionary<string, object?> Degerler(Ayar a) => new() { ["Anahtar"] = a.Anahtar, ["Deger"] = a.Deger };

    protected override List<Ayar> Oku(SqlDataReader r)
    {
        var liste = new List<Ayar>();
        while (r.Read())
            liste.Add(new Ayar { Id = (int)r["Id"], Anahtar = (string)r["Anahtar"], Deger = (string)r["Deger"] });
        return liste;
    }
}

/// <summary>Yalnızca şirketin eklediği tatiller saklanır; resmî tatiller koddan gelir.</summary>
public class SqlTatilDeposu(Veritabani vt) : SqlDepo<Tatil>(vt)
{
    protected override string Tablo => "Tatil";

    protected override string SecmeSql => "SELECT * FROM Tatil ORDER BY Gun";

    protected override Dictionary<string, object?> Degerler(Tatil t) =>
        new() { ["Gun"] = t.Gun.Date, ["Ad"] = t.Ad, ["YarimGun"] = t.YarimGun };

    protected override List<Tatil> Oku(SqlDataReader r)
    {
        var liste = new List<Tatil>();
        while (r.Read())
            liste.Add(new Tatil { Id = (int)r["Id"], Gun = (DateTime)r["Gun"], Ad = (string)r["Ad"], YarimGun = (bool)r["YarimGun"] });
        return liste;
    }
}

public class SqlDemirbasDeposu(Veritabani vt) : SqlDepo<Demirbas>(vt)
{
    protected override string Tablo => "Demirbas";

    protected override string SecmeSql => "SELECT * FROM Demirbas ORDER BY Ad";

    protected override Dictionary<string, object?> Degerler(Demirbas d) => new()
    {
        ["Ad"] = d.Ad, ["Tur"] = d.Tur.ToString(), ["SeriNo"] = d.SeriNo, ["Deger"] = d.Deger, ["Durum"] = d.Durum.ToString()
    };

    protected override List<Demirbas> Oku(SqlDataReader r)
    {
        var liste = new List<Demirbas>();
        while (r.Read()) liste.Add(Satir(r, ""));
        return liste;
    }

    /// <summary>Zimmet sorgusundaki birleştirilmiş satırdan da okunur; o zaman kolonlar "D" ön ekiyle gelir.</summary>
    internal static Demirbas Satir(SqlDataReader r, string onEk) => new()
    {
        Id = (int)r[onEk + "Id"], Ad = (string)r[onEk + "Ad"], Tur = EnumOku<DemirbasTuru>(r[onEk + "Tur"]),
        SeriNo = (string)r[onEk + "SeriNo"], Deger = (decimal)r[onEk + "Deger"], Durum = EnumOku<DemirbasDurumu>(r[onEk + "Durum"])
    };
}

public class SqlZimmetDeposu(Veritabani vt) : SqlDepo<Zimmet>(vt)
{
    protected override string Tablo => "Zimmet";

    protected override string SecmeSql => """
        SELECT z.*, d.Id AS DId, d.Ad AS DAd, d.Tur AS DTur, d.SeriNo AS DSeriNo, d.Deger AS DDeger, d.Durum AS DDurum
        FROM Zimmet z JOIN Demirbas d ON d.Id = z.DemirbasId ORDER BY z.VerisTarihi DESC, z.Id DESC
        """;

    protected override Dictionary<string, object?> Degerler(Zimmet z) => new()
    {
        ["DemirbasId"] = z.Demirbas.Id, ["PersonelId"] = z.Personel.Id, ["VerisTarihi"] = z.VerisTarihi,
        ["IadeTarihi"] = z.IadeTarihi, ["Aciklama"] = z.Aciklama
    };

    protected override List<Zimmet> Oku(SqlDataReader r)
    {
        var personeller = Personeller();
        var liste = new List<Zimmet>();
        while (r.Read())
            liste.Add(new Zimmet
            {
                Id = (int)r["Id"], Demirbas = SqlDemirbasDeposu.Satir(r, "D"), Personel = personeller[(int)r["PersonelId"]],
                VerisTarihi = (DateTime)r["VerisTarihi"], IadeTarihi = r["IadeTarihi"] as DateTime?, Aciklama = (string)r["Aciklama"]
            });
        return liste;
    }
}

public class SqlOzlukDeposu(Veritabani vt) : SqlDepo<Ozluk>(vt)
{
    protected override string Tablo => "Ozluk";

    protected override Dictionary<string, object?> Degerler(Ozluk o) => new()
    {
        ["PersonelId"] = o.Personel.Id, ["TcKimlikNo"] = o.TcKimlikNo, ["DogumTarihi"] = o.DogumTarihi, ["Telefon"] = o.Telefon,
        ["Eposta"] = o.Eposta, ["Adres"] = o.Adres, ["AcilKisi"] = o.AcilKisi, ["AcilTelefon"] = o.AcilTelefon,
        ["AcilYakinlik"] = o.AcilYakinlik, ["Cinsiyet"] = o.Cinsiyet.ToString(), ["Unvan"] = o.Unvan,
        ["SgkMeslekKodu"] = o.SgkMeslekKodu, ["Iban"] = o.Iban, ["Evraklar"] = (int)o.Evraklar
    };

    protected override List<Ozluk> Oku(SqlDataReader r)
    {
        var personeller = Personeller();
        var liste = new List<Ozluk>();
        while (r.Read())
            liste.Add(new Ozluk
            {
                Id = (int)r["Id"], Personel = personeller[(int)r["PersonelId"]], TcKimlikNo = (string)r["TcKimlikNo"],
                DogumTarihi = r["DogumTarihi"] as DateTime?, Telefon = (string)r["Telefon"], Eposta = (string)r["Eposta"],
                Adres = (string)r["Adres"], AcilKisi = (string)r["AcilKisi"], AcilTelefon = (string)r["AcilTelefon"],
                AcilYakinlik = (string)r["AcilYakinlik"], Cinsiyet = EnumOku<Cinsiyet>(r["Cinsiyet"]), Unvan = (string)r["Unvan"],
                SgkMeslekKodu = (string)r["SgkMeslekKodu"], Iban = (string)r["Iban"], Evraklar = (IseGirisEvraki)(int)r["Evraklar"]
            });
        return liste;
    }
}

/// <summary>Liste sorgusu dosya içeriğini getirmez; içerik belge açılınca tek sorguyla okunur.</summary>
public class SqlBelgeDeposu(Veritabani vt) : SqlDepo<PersonelBelgesi>(vt)
{
    protected override string Tablo => "Belge";

    protected override string SecmeSql =>
        "SELECT Id, PersonelId, Tur, DosyaAdi, Boyut, YuklemeTarihi, BitisTarihi, Aciklama FROM Belge ORDER BY YuklemeTarihi DESC, Id DESC";

    protected override Dictionary<string, object?> Degerler(PersonelBelgesi b) => new()
    {
        ["PersonelId"] = b.Personel.Id, ["Tur"] = b.Tur.ToString(), ["DosyaAdi"] = b.DosyaAdi, ["Boyut"] = b.Boyut,
        ["Icerik"] = b.Icerik, ["YuklemeTarihi"] = b.YuklemeTarihi, ["BitisTarihi"] = b.BitisTarihi, ["Aciklama"] = b.Aciklama
    };

    protected override List<PersonelBelgesi> Oku(SqlDataReader r)
    {
        var personeller = Personeller();
        var liste = new List<PersonelBelgesi>();
        while (r.Read())
        {
            var id = (int)r["Id"];
            liste.Add(new PersonelBelgesi
            {
                Id = id, Personel = personeller[(int)r["PersonelId"]], Tur = EnumOku<BelgeTuru>(r["Tur"]),
                DosyaAdi = (string)r["DosyaAdi"], Boyut = (int)r["Boyut"], YuklemeTarihi = (DateTime)r["YuklemeTarihi"],
                BitisTarihi = r["BitisTarihi"] as DateTime?, Aciklama = (string)r["Aciklama"], IcerikOkuyucu = () => IcerikOku(id)
            });
        }
        return liste;
    }

    private byte[] IcerikOku(int id)
    {
        using var baglanti = Vt.Ac();
        using var komut = new SqlCommand("SELECT Icerik FROM Belge WHERE Id = @Id", baglanti);
        komut.Parameters.AddWithValue("@Id", id);
        return komut.ExecuteScalar() as byte[] ?? [];
    }
}
