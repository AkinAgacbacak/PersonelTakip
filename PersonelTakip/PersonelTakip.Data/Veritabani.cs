using Microsoft.Data.SqlClient;
using PersonelTakip.Core;

namespace PersonelTakip.Data;

/// <summary>LocalDB bağlantısını açar ve tabloları hazırlar.</summary>
public class Veritabani
{
    private readonly string _ad;

    public Veritabani(string ad = "PersonelTakip")
    {
        _ad = ad;
        using (var master = Ac("master"))
            Calistir(master, $"IF DB_ID(N'{ad}') IS NULL CREATE DATABASE [{ad}]");

        using var baglanti = Ac();
        foreach (var sql in Sema) Calistir(baglanti, sql);
    }

    public SqlConnection Ac() => Ac(_ad);

    public Depolar DepolariOlustur() => new(
        new SqlDepartmanDeposu(this), new SqlPersonelDeposu(this),
        new SqlIzinDeposu(this), new SqlGirisCikisDeposu(this),
        new SqlKullaniciDeposu(this),
        new SqlSubeDeposu(this), new SqlVardiyaDeposu(this), new SqlAtamaDeposu(this), new SqlMesaiDeposu(this),
        new SqlBildirimDeposu(this), new SqlCihazDeposu(this), new SqlAyarDeposu(this), new SqlTatilDeposu(this),
        new SqlDemirbasDeposu(this), new SqlZimmetDeposu(this),
        new SqlOzlukDeposu(this), new SqlBelgeDeposu(this), new SqlSohbetDeposu(this));

    private static SqlConnection Ac(string ad)
    {
        var baglanti = new SqlConnection(
            $@"Server=(localdb)\MSSQLLocalDB;Database={ad};Integrated Security=true;Connect Timeout=30");
        baglanti.Open();
        return baglanti;
    }

    private static void Calistir(SqlConnection baglanti, string sql)
    {
        using var komut = new SqlCommand(sql, baglanti);
        komut.ExecuteNonQuery();
    }

    private static readonly string[] Sema =
    [
        """
        IF OBJECT_ID(N'Departman') IS NULL
        CREATE TABLE Departman (Id INT IDENTITY PRIMARY KEY, Ad NVARCHAR(50) NOT NULL UNIQUE)
        """,
        """
        IF OBJECT_ID(N'Personel') IS NULL
        CREATE TABLE Personel (
            Id INT IDENTITY PRIMARY KEY,
            Tur NVARCHAR(20) NOT NULL,
            Ad NVARCHAR(50) NOT NULL,
            Soyad NVARCHAR(50) NOT NULL,
            DepartmanId INT NULL REFERENCES Departman(Id),
            IseGirisTarihi DATE NOT NULL,
            BirimUcret DECIMAL(18,2) NOT NULL,
            Miktar DECIMAL(18,2) NOT NULL)
        """,
        // İlk sürümde departman düz metindi. Adlar Departman tablosuna taşınır, sonra eski kolon kaldırılır.
        """
        IF COL_LENGTH(N'Personel', N'DepartmanId') IS NULL
        BEGIN
            SET XACT_ABORT ON;
            BEGIN TRAN;
            ALTER TABLE Personel ADD DepartmanId INT NULL REFERENCES Departman(Id);
            EXEC(N'INSERT INTO Departman (Ad)
                   SELECT DISTINCT Departman FROM Personel
                   WHERE Departman <> N'''' AND Departman NOT IN (SELECT Ad FROM Departman);
                   UPDATE p SET DepartmanId = d.Id FROM Personel p JOIN Departman d ON d.Ad = p.Departman;
                   ALTER TABLE Personel DROP COLUMN Departman;');
            COMMIT;
        END
        """,
        """
        IF OBJECT_ID(N'Izin') IS NULL
        CREATE TABLE Izin (
            Id INT IDENTITY PRIMARY KEY,
            PersonelId INT NOT NULL REFERENCES Personel(Id) ON DELETE CASCADE,
            Tur NVARCHAR(20) NOT NULL,
            Baslangic DATE NOT NULL,
            Bitis DATE NOT NULL,
            Durum NVARCHAR(20) NOT NULL,
            Aciklama NVARCHAR(200) NOT NULL)
        """,
        """
        IF OBJECT_ID(N'GirisCikis') IS NULL
        CREATE TABLE GirisCikis (
            Id INT IDENTITY PRIMARY KEY,
            PersonelId INT NOT NULL REFERENCES Personel(Id) ON DELETE CASCADE,
            Giris DATETIME2(0) NOT NULL,
            Cikis DATETIME2(0) NULL)
        """,
        """
        IF OBJECT_ID(N'Kullanici') IS NULL
        CREATE TABLE Kullanici (
            Id INT IDENTITY PRIMARY KEY,
            KullaniciAdi NVARCHAR(50) NOT NULL UNIQUE,
            Rol NVARCHAR(20) NOT NULL,
            PersonelId INT NULL REFERENCES Personel(Id) ON DELETE CASCADE,
            SifreHash NVARCHAR(200) NOT NULL)
        """,
        """
        IF OBJECT_ID(N'Sube') IS NULL
        CREATE TABLE Sube (
            Id INT IDENTITY PRIMARY KEY,
            Ad NVARCHAR(50) NOT NULL UNIQUE,
            Enlem FLOAT NULL,
            Boylam FLOAT NULL,
            YaricapMetre INT NOT NULL,
            QrAnahtar VARBINARY(64) NOT NULL)
        """,
        """
        IF COL_LENGTH(N'Personel', N'QrAnahtar') IS NULL
        BEGIN
            SET XACT_ABORT ON;
            BEGIN TRAN;
            ALTER TABLE Personel ADD SubeId INT NULL REFERENCES Sube(Id), QrAnahtar VARBINARY(64) NULL;
            EXEC(N'UPDATE Personel SET QrAnahtar = CRYPT_GEN_RANDOM(20);
                   ALTER TABLE Personel ALTER COLUMN QrAnahtar VARBINARY(64) NOT NULL;');
            COMMIT;
        END
        """,
        """
        IF COL_LENGTH(N'GirisCikis', N'Durum') IS NULL
        ALTER TABLE GirisCikis ADD
            SubeId INT NULL REFERENCES Sube(Id),
            Yontem NVARCHAR(20) NOT NULL DEFAULT N'Elle',
            CihazKimligi NVARCHAR(64) NOT NULL DEFAULT N'',
            KonumDisiNedeni NVARCHAR(200) NOT NULL DEFAULT N'',
            Mazeret NVARCHAR(200) NOT NULL DEFAULT N'',
            Suphe NVARCHAR(MAX) NOT NULL DEFAULT N'',
            Durum NVARCHAR(20) NOT NULL DEFAULT N'Onaylandi',
            MolaDakika INT NOT NULL DEFAULT 0,
            MolaBaslangic DATETIME2(0) NULL
        """,
        "IF COL_LENGTH(N'Izin', N'BasSaat') IS NULL ALTER TABLE Izin ADD BasSaat TIME(0) NULL, BitSaat TIME(0) NULL",
        """
        IF OBJECT_ID(N'Vardiya') IS NULL
        CREATE TABLE Vardiya (
            Id INT IDENTITY PRIMARY KEY,
            Ad NVARCHAR(50) NOT NULL UNIQUE,
            Baslangic TIME(0) NOT NULL,
            Bitis TIME(0) NOT NULL,
            MolaDakika INT NOT NULL,
            ToleransDakika INT NOT NULL,
            Gunler INT NOT NULL)
        """,
        """
        IF OBJECT_ID(N'VardiyaAtama') IS NULL
        CREATE TABLE VardiyaAtama (
            Id INT IDENTITY PRIMARY KEY,
            PersonelId INT NOT NULL REFERENCES Personel(Id) ON DELETE CASCADE,
            VardiyaId INT NOT NULL REFERENCES Vardiya(Id),
            Baslangic DATE NOT NULL,
            Bitis DATE NULL)
        """,
        """
        IF OBJECT_ID(N'Mesai') IS NULL
        CREATE TABLE Mesai (
            Id INT IDENTITY PRIMARY KEY,
            PersonelId INT NOT NULL REFERENCES Personel(Id) ON DELETE CASCADE,
            Gun DATE NOT NULL,
            Dakika INT NOT NULL,
            Aciklama NVARCHAR(200) NOT NULL,
            Durum NVARCHAR(20) NOT NULL)
        """,
        """
        IF OBJECT_ID(N'Bildirim') IS NULL
        CREATE TABLE Bildirim (
            Id INT IDENTITY PRIMARY KEY,
            PersonelId INT NULL REFERENCES Personel(Id) ON DELETE CASCADE,
            Tur NVARCHAR(20) NOT NULL,
            Baslik NVARCHAR(200) NOT NULL,
            Metin NVARCHAR(MAX) NOT NULL,
            Zaman DATETIME2(0) NOT NULL,
            Okundu BIT NOT NULL)
        """,
        // Sonradan eklenen kolonlar: var olan veritabanında da eklenir, eski satırlar "Yok" olur.
        """
        IF COL_LENGTH(N'Bildirim', N'Kaynak') IS NULL
        ALTER TABLE Bildirim ADD Kaynak NVARCHAR(20) NOT NULL CONSTRAINT DF_Bildirim_Kaynak DEFAULT N'Yok', KaynakId INT NULL
        """,
        """
        IF OBJECT_ID(N'Cihaz') IS NULL
        CREATE TABLE Cihaz (
            Id INT IDENTITY PRIMARY KEY,
            PersonelId INT NOT NULL REFERENCES Personel(Id) ON DELETE CASCADE,
            Kimlik NVARCHAR(64) NOT NULL,
            Ad NVARCHAR(100) NOT NULL,
            Durum NVARCHAR(20) NOT NULL,
            UNIQUE (PersonelId, Kimlik))
        """,
        """
        IF OBJECT_ID(N'Ayar') IS NULL
        CREATE TABLE Ayar (Id INT IDENTITY PRIMARY KEY, Anahtar NVARCHAR(50) NOT NULL UNIQUE, Deger NVARCHAR(500) NOT NULL)
        """,
        """
        IF OBJECT_ID(N'Tatil') IS NULL
        CREATE TABLE Tatil (Id INT IDENTITY PRIMARY KEY, Gun DATE NOT NULL UNIQUE, Ad NVARCHAR(100) NOT NULL, YarimGun BIT NOT NULL)
        """,
        """
        IF OBJECT_ID(N'Demirbas') IS NULL
        CREATE TABLE Demirbas (
            Id INT IDENTITY PRIMARY KEY,
            Ad NVARCHAR(100) NOT NULL,
            Tur NVARCHAR(20) NOT NULL,
            SeriNo NVARCHAR(50) NOT NULL,
            Deger DECIMAL(18, 2) NOT NULL,
            Durum NVARCHAR(20) NOT NULL)
        """,
        // Personel silinince geçmiş zimmetleri de gider; açık zimmetli personel ZimmetServisi'nce silinmez.
        """
        IF OBJECT_ID(N'Zimmet') IS NULL
        CREATE TABLE Zimmet (
            Id INT IDENTITY PRIMARY KEY,
            DemirbasId INT NOT NULL REFERENCES Demirbas(Id),
            PersonelId INT NOT NULL REFERENCES Personel(Id) ON DELETE CASCADE,
            VerisTarihi DATE NOT NULL,
            IadeTarihi DATE NULL,
            Aciklama NVARCHAR(500) NOT NULL)
        """,
        """
        IF OBJECT_ID(N'Ozluk') IS NULL
        CREATE TABLE Ozluk (
            Id INT IDENTITY PRIMARY KEY,
            PersonelId INT NOT NULL UNIQUE REFERENCES Personel(Id) ON DELETE CASCADE,
            TcKimlikNo NVARCHAR(11) NOT NULL,
            DogumTarihi DATE NULL,
            Telefon NVARCHAR(30) NOT NULL,
            Eposta NVARCHAR(100) NOT NULL,
            Adres NVARCHAR(300) NOT NULL,
            AcilKisi NVARCHAR(100) NOT NULL,
            AcilTelefon NVARCHAR(30) NOT NULL)
        """,
        """
        IF OBJECT_ID(N'Belge') IS NULL
        CREATE TABLE Belge (
            Id INT IDENTITY PRIMARY KEY,
            PersonelId INT NOT NULL REFERENCES Personel(Id) ON DELETE CASCADE,
            Tur NVARCHAR(20) NOT NULL,
            DosyaAdi NVARCHAR(260) NOT NULL,
            Boyut INT NOT NULL CHECK (Boyut <= 10485760),
            Icerik VARBINARY(MAX) NOT NULL,
            YuklemeTarihi DATE NOT NULL,
            BitisTarihi DATE NULL,
            Aciklama NVARCHAR(500) NOT NULL)
        """,
        // Yeni personel sihirbazı: özlüğe görev, ödeme ve evrak bilgisi; geçici şifreli hesap.
        """
        IF COL_LENGTH(N'Ozluk', N'Iban') IS NULL
        ALTER TABLE Ozluk ADD AcilYakinlik NVARCHAR(30) NOT NULL CONSTRAINT DF_Ozluk_AcilYakinlik DEFAULT N'',
            Cinsiyet NVARCHAR(20) NOT NULL CONSTRAINT DF_Ozluk_Cinsiyet DEFAULT N'Belirtilmedi',
            Unvan NVARCHAR(100) NOT NULL CONSTRAINT DF_Ozluk_Unvan DEFAULT N'',
            SgkMeslekKodu NVARCHAR(7) NOT NULL CONSTRAINT DF_Ozluk_Meslek DEFAULT N'',
            Iban NVARCHAR(26) NOT NULL CONSTRAINT DF_Ozluk_Iban DEFAULT N'',
            Evraklar INT NOT NULL CONSTRAINT DF_Ozluk_Evraklar DEFAULT 0
        """,
        "IF COL_LENGTH(N'Kullanici', N'SifreDegistirmeli') IS NULL ALTER TABLE Kullanici ADD SifreDegistirmeli BIT NOT NULL CONSTRAINT DF_Kullanici_SifreDegistirmeli DEFAULT 0",
        // Yöneticinin asistan sohbetleri. Mesajlar JSON; hesap silinince sohbetleri de gider.
        """
        IF OBJECT_ID(N'Sohbet') IS NULL
        CREATE TABLE Sohbet (
            Id INT IDENTITY PRIMARY KEY,
            KullaniciId INT NOT NULL REFERENCES Kullanici(Id) ON DELETE CASCADE,
            Baslik NVARCHAR(100) NOT NULL,
            Guncelleme DATETIME2 NOT NULL,
            Mesajlar NVARCHAR(MAX) NOT NULL)
        """
    ];
}
