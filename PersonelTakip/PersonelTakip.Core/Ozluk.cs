namespace PersonelTakip.Core;

/// <summary>Personelin kişisel bilgileri. Ayrı tabloda durur; yalnızca yönetici görür.</summary>
public class Ozluk : Varlik
{
    private string _tcKimlikNo = "";

    public required Personel Personel { get; init; }

    /// <summary>Boş bırakılabilir; girilirse resmî doğrulama algoritmasından geçmelidir.</summary>
    public string TcKimlikNo
    {
        get => _tcKimlikNo;
        set
        {
            var no = (value ?? "").Trim();
            _tcKimlikNo = no == "" || TcKimlik.Gecerli(no) ? no : throw new ArgumentException("TC kimlik numarası geçersiz.");
        }
    }

    public DateTime? DogumTarihi { get; set; }

    public string Telefon { get; set; } = "";

    public string Eposta { get; set; } = "";

    public string Adres { get; set; } = "";

    public string AcilKisi { get; set; } = "";

    public string AcilTelefon { get; set; } = "";

    /// <summary>Acil durum kişisinin yakınlığı (eşi, annesi, kardeşi...).</summary>
    public string AcilYakinlik { get; set; } = "";

    public Cinsiyet Cinsiyet { get; set; }

    /// <summary>Görev unvanı (ör. Muhasebe Uzmanı). SGK bildirgesindeki görevle uyumlu olmalı.</summary>
    public string Unvan { get; set; } = "";

    private string _meslekKodu = "";

    /// <summary>SGK meslek kodu, "1234.56" biçiminde. Boş bırakılabilir.</summary>
    public string SgkMeslekKodu
    {
        get => _meslekKodu;
        set
        {
            var kod = (value ?? "").Trim();
            _meslekKodu = kod == "" || System.Text.RegularExpressions.Regex.IsMatch(kod, @"^\d{4}\.\d{2}$") ? kod
                : throw new ArgumentException("SGK meslek kodu 1234.56 biçiminde olmalı.");
        }
    }

    private string _iban = "";

    /// <summary>Maaşın yatacağı hesap. Boşluksuz, büyük harfle saklanır.</summary>
    public string Iban
    {
        get => _iban;
        set
        {
            var iban = Core.Iban.Sadelestir(value);
            _iban = iban == "" || Core.Iban.Gecerli(iban) ? iban : throw new ArgumentException("IBAN geçersiz (TR ile başlayan 26 karakter).");
        }
    }

    /// <summary>Teslim alınan işe giriş evrakları.</summary>
    public IseGirisEvraki Evraklar { get; set; }

    public IEnumerable<IseGirisEvraki> EksikEvraklar => Enum.GetValues<IseGirisEvraki>()
        .Where(e => int.PopCount((int)e) == 1 && IseGirisEvraki.Zorunlu.HasFlag(e) && !Evraklar.HasFlag(e));

    public string AdSoyad => Personel.AdSoyad;

    public int? Yas(DateTime bugun) => DogumTarihi is not { } d ? null
        : bugun.Year - d.Year - (bugun.Date < d.Date.AddYears(bugun.Year - d.Year) ? 1 : 0);
}

public enum Cinsiyet { Belirtilmedi, Kadin, Erkek }

/// <summary>İşe girişte toplanan evraklar. Adli sicil yalnızca iş gerektiriyorsa istenir, zorunlu sayılmaz.</summary>
[Flags]
public enum IseGirisEvraki
{
    Yok = 0,
    KimlikFotokopisi = 1,
    Ikametgah = 2,
    Diploma = 4,
    SaglikRaporu = 8,
    Fotograf = 16,
    ImzaliSozlesme = 32,
    KvkkAydinlatma = 64,
    AdliSicil = 128,
    Zorunlu = KimlikFotokopisi | Ikametgah | Diploma | SaglikRaporu | Fotograf | ImzaliSozlesme | KvkkAydinlatma
}

/// <summary>Türkiye IBAN'ı: TR + 2 kontrol hanesi + 22 hane, ISO 13616 mod-97 denetimi.</summary>
public static class Iban
{
    public static string Sadelestir(string? iban) => string.Concat((iban ?? "").Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();

    public static bool Gecerli(string iban)
    {
        iban = Sadelestir(iban);
        if (iban.Length != 26 || !iban.StartsWith("TR") || !iban[2..].All(char.IsAsciiDigit)) return false;
        // İlk dört karakter sona alınır, harfler sayıya çevrilir (A=10 ... Z=35); kalan 1 olmalı.
        var duzen = iban[4..] + iban[..4];
        var kalan = 0;
        foreach (var c in duzen)
            foreach (var h in char.IsAsciiDigit(c) ? c.ToString() : (c - 'A' + 10).ToString())
                kalan = (kalan * 10 + (h - '0')) % 97;
        return kalan == 1;
    }

    /// <summary>Banka kodu ve hesap numarasından kontrol hanelerini hesaplar. Örnek veri ve testler için.</summary>
    public static string Olustur(string yirmiIkiHane)
    {
        for (var k = 2; k <= 98; k++)
            if (Gecerli($"TR{k:00}{yirmiIkiHane}")) return $"TR{k:00}{yirmiIkiHane}";
        throw new ArgumentException("IBAN oluşturulamadı.");
    }

    /// <summary>Dörtlü gruplar: TR12 0006 4000 ...</summary>
    public static string Bicimle(string iban) => string.Join(" ", Enumerable.Range(0, (iban.Length + 3) / 4)
        .Select(i => iban.Substring(i * 4, Math.Min(4, iban.Length - i * 4))));
}

public static class TcKimlik
{
    /// <summary>
    /// 11 hane, ilk hane 0 değil. 10. hane: (tek sıradakilerin toplamı × 7 − çift sıradakilerin toplamı) mod 10.
    /// 11. hane: ilk 10 hanenin toplamı mod 10.
    /// </summary>
    public static bool Gecerli(string no)
    {
        if (no.Length != 11 || !no.All(char.IsAsciiDigit) || no[0] == '0') return false;
        var h = no.Select(c => c - '0').ToArray();
        var tek = h[0] + h[2] + h[4] + h[6] + h[8];
        var cift = h[1] + h[3] + h[5] + h[7];
        return ((tek * 7 - cift) % 10 + 10) % 10 == h[9] && h.Take(10).Sum() % 10 == h[10];
    }

    /// <summary>İlk dokuz haneye kontrol hanelerini ekler. Örnek veri ve testler için.</summary>
    public static string Tamamla(string ilkDokuz)
    {
        var h = ilkDokuz.Select(c => c - '0').ToList();
        h.Add((((h[0] + h[2] + h[4] + h[6] + h[8]) * 7 - (h[1] + h[3] + h[5] + h[7])) % 10 + 10) % 10);
        h.Add(h.Sum() % 10);
        return string.Concat(h);
    }
}

public enum BelgeTuru { Sozlesme, Diploma, SaglikRaporu, Kimlik, Diger }

/// <summary>Personel dosyasındaki belge. İçerik büyük olabileceği için listede gelmez, istenince okunur.</summary>
public class PersonelBelgesi : Varlik
{
    public const int EnBuyukBoyut = 10 * 1024 * 1024;

    private byte[]? _icerik;

    public required Personel Personel { get; init; }

    public BelgeTuru Tur { get; set; }

    /// <summary>Dosya adı, uzantısıyla. Açarken türü buradan anlaşılır.</summary>
    public required string DosyaAdi { get; init; }

    public int Boyut { get; init; }

    public DateTime YuklemeTarihi { get; init; } = DateTime.Today;

    public DateTime? BitisTarihi { get; set; }

    public string Aciklama { get; set; } = "";

    /// <summary>Depo içeriği sonradan okuyacaksa bunu verir.</summary>
    public Func<byte[]>? IcerikOkuyucu { get; init; }

    public byte[] Icerik
    {
        get => _icerik ??= IcerikOkuyucu?.Invoke() ?? [];
        init => _icerik = value;
    }

    public string AdSoyad => Personel.AdSoyad;

    public string BoyutMetni => Boyut >= 1024 * 1024 ? $"{Boyut / 1024.0 / 1024:0.0} MB" : $"{Math.Max(1, Boyut / 1024)} KB";

    public int? KalanGun(DateTime bugun) => BitisTarihi is { } b ? (int)(b.Date - bugun.Date).TotalDays : null;
}

public class OzlukServisi(Depolar depolar)
{
    public const int UyariGunu = 30;

    public Ozluk? Bul(Personel personel) => depolar.Ozlukler.HepsiniGetir().FirstOrDefault(o => o.Personel.Id == personel.Id);

    /// <summary>Kişinin özlüğü yoksa ekler, varsa günceller. Aynı TC iki kişide olamaz.</summary>
    public void Kaydet(Ozluk ozluk)
    {
        if (ozluk.TcKimlikNo != "" && depolar.Ozlukler.Tumu()
                .Any(o => o.TcKimlikNo == ozluk.TcKimlikNo && o.Personel.Id != ozluk.Personel.Id))
            throw new IsKuraliException("Bu TC kimlik numarası başka bir personelde kayıtlı.");
        if (ozluk.DogumTarihi > DateTime.Today) throw new IsKuraliException("Doğum tarihi ileri bir tarih olamaz.");

        var eski = Bul(ozluk.Personel);
        if (eski is null) depolar.Ozlukler.Ekle(ozluk);
        else
        {
            ozluk.Id = eski.Id;
            depolar.Ozlukler.Guncelle(ozluk);
        }
    }

    public PersonelBelgesi BelgeEkle(Personel personel, BelgeTuru tur, string dosyaAdi, byte[] icerik, DateTime? bitis, string aciklama = "")
    {
        if (icerik.Length == 0) throw new IsKuraliException("Dosya boş.");
        if (icerik.Length > PersonelBelgesi.EnBuyukBoyut) throw new IsKuraliException("Dosya 10 MB'tan büyük olamaz.");
        var belge = new PersonelBelgesi
        {
            Personel = personel, Tur = tur, DosyaAdi = Path.GetFileName(dosyaAdi), Icerik = icerik, Boyut = icerik.Length,
            BitisTarihi = bitis?.Date, Aciklama = aciklama.Trim()
        };
        depolar.Belgeler.Ekle(belge);
        return belge;
    }

    /// <summary>Süresi <see cref="UyariGunu"/> gün içinde dolacak veya dolmuş belgeler, en acil önce.</summary>
    public List<PersonelBelgesi> SuresiDolanlar(DateTime bugun) =>
    [
        .. depolar.Belgeler.HepsiniGetir().Where(b => b.KalanGun(bugun) <= UyariGunu).OrderBy(b => b.BitisTarihi)
    ];

    /// <summary>Her belge için yöneticiye bir kez bildirim düşer. Eklenen bildirim sayısını döndürür.</summary>
    public int BelgeUyarilariniOlustur(DateTime bugun)
    {
        var gonderilmis = depolar.Bildirimler.HepsiniGetir().Where(b => b.Tur == BildirimTuru.Sistem && b.Alici is null)
            .Select(b => b.Metin).ToHashSet();
        var sayi = 0;
        foreach (var b in SuresiDolanlar(bugun))
        {
            var metin = $"{b.AdSoyad} · {b.DosyaAdi} · bitiş {b.BitisTarihi:dd.MM.yyyy}";
            if (!gonderilmis.Add(metin)) continue;
            var kalan = b.KalanGun(bugun)!.Value;
            depolar.Bildirimler.Ekle(new Bildirim
            {
                Tur = BildirimTuru.Sistem, Baslik = kalan < 0 ? "Belgenin süresi doldu" : $"Belgenin süresi {kalan} gün sonra doluyor",
                Metin = metin, Kaynak = BildirimKaynagi.Belge, KaynakId = b.Id
            });
            sayi++;
        }
        return sayi;
    }
}
