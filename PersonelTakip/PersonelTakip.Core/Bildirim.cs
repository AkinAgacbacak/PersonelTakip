namespace PersonelTakip.Core;

public enum BildirimTuru { GirisCikis, Hatirlatici, Duyuru, Suphe, Sistem }

/// <summary>Bildirimin ilgili olduğu kayıt türü; detay ve "ilgili ekrana git" bundan bulunur.</summary>
public enum BildirimKaynagi { Yok, GirisCikis, Belge, Puantaj, Entegrasyon }

/// <summary>Uygulama içi bildirim. Alıcı boşsa yöneticilere aittir.</summary>
public class Bildirim : Varlik
{
    public Personel? Alici { get; init; }
    public BildirimTuru Tur { get; init; }
    public required string Baslik { get; init; }
    public string Metin { get; init; } = "";
    public DateTime Zaman { get; init; } = DateTime.Now;
    public bool Okundu { get; set; }

    /// <summary>Eski bildirimlerde boştur; o zaman <see cref="BildirimDetayi"/> türden ve metinden tahmin eder.</summary>
    public BildirimKaynagi Kaynak { get; init; }

    public int? KaynakId { get; init; }
}

public class BildirimServisi(Depolar depolar)
{
    public const int HatirlatmaGecikmesiDakika = 15;

    /// <summary>Seçilen şubenin (boşsa herkesin) personeline duyuru gönderir. Alıcı sayısını döndürür.</summary>
    public int DuyuruGonder(string baslik, string metin, Sube? sube)
    {
        if (string.IsNullOrWhiteSpace(baslik)) throw new IsKuraliException("Duyuru başlığı boş olamaz.");
        var alicilar = depolar.Personeller.HepsiniGetir().Where(p => sube is null || p.Sube?.Id == sube.Id).ToList();
        if (alicilar.Count == 0) throw new IsKuraliException("Bu seçimde alıcı yok.");
        foreach (var p in alicilar)
            depolar.Bildirimler.Ekle(new Bildirim { Alici = p, Tur = BildirimTuru.Duyuru, Baslik = baslik.Trim(), Metin = metin.Trim() });
        return alicilar.Count;
    }

    /// <summary>Girişi veya çıkışı unutanlara günde bir kez hatırlatma yazar.</summary>
    public void HatirlaticilariOlustur(DateTime simdi)
    {
        var gonderilen = depolar.Bildirimler.HepsiniGetir()
            .Where(b => b.Tur == BildirimTuru.Hatirlatici && b.Alici is not null)
            .Select(b => (b.Alici!.Id, b.Baslik, b.Metin)).ToHashSet();
        foreach (var g in new PuantajHesabi(depolar).Hesapla(simdi.Date.AddDays(-1), simdi.Date, simdi))
        {
            if (g.Vardiya is null) continue;
            var bekleme = TimeSpan.FromMinutes(HatirlatmaGecikmesiDakika);
            if (g.Durum == GunDurumu.Bekleniyor && simdi > g.Vardiya.BaslangicZamani(g.Gun) + bekleme)
                Ekle(g, "Giriş yapmadınız");
            else if (g.Durum == GunDurumu.Iceride && simdi > g.Vardiya.BitisZamani(g.Gun) + bekleme)
                Ekle(g, "Çıkış yapmadınız");
        }

        void Ekle(PuantajGunu g, string baslik)
        {
            var metin = $"{g.Gun:dd.MM.yyyy} - {g.Vardiya}";
            if (gonderilen.Add((g.Personel.Id, baslik, metin)))
                depolar.Bildirimler.Ekle(new Bildirim { Alici = g.Personel, Tur = BildirimTuru.Hatirlatici, Baslik = baslik, Metin = metin, Zaman = simdi,
                    Kaynak = BildirimKaynagi.Puantaj });
        }
    }
}

/// <summary>
/// Bildirimin ayrıntısı: ilgili kaydın alanları ve gidilecek ekranın türü. Değerler ham gelir (tarih, enum);
/// biçimlendirmeyi arayüz yapar. Kaynağı kaydedilmemiş eski bildirimlerde kayıt türden ve metinden bulunur.
/// </summary>
public record BildirimDetayi(BildirimKaynagi Kaynak, int? KaynakId, List<(string Etiket, object? Deger)> Satirlar)
{
    public static BildirimDetayi Bul(Bildirim b, Depolar d, DateTime bugun)
    {
        var kaynak = b.Kaynak != BildirimKaynagi.Yok ? b.Kaynak : b.Tur switch
        {
            BildirimTuru.Suphe or BildirimTuru.GirisCikis => BildirimKaynagi.GirisCikis,
            BildirimTuru.Hatirlatici => BildirimKaynagi.Puantaj,
            BildirimTuru.Sistem when b.Baslik.StartsWith("Belgenin") => BildirimKaynagi.Belge,
            BildirimTuru.Sistem when b.Baslik.StartsWith("Webhook") => BildirimKaynagi.Entegrasyon,
            _ => BildirimKaynagi.Yok
        };
        var satirlar = new List<(string, object?)>();
        int? id = b.KaynakId;

        switch (kaynak)
        {
            case BildirimKaynagi.GirisCikis:
                var kayitlar = d.GirisCikislar.HepsiniGetir();
                var k = kayitlar.FirstOrDefault(x => x.Id == id)
                    ?? kayitlar.Where(x => b.Baslik.Contains(x.Personel.AdSoyad) && Math.Abs((x.Giris - b.Zaman).TotalHours) < 24)
                        .OrderByDescending(x => b.Tur == BildirimTuru.Suphe && x.Suphe == b.Metin)
                        .ThenBy(x => Math.Abs((x.Giris - b.Zaman).TotalMinutes)).FirstOrDefault();
                id = k?.Id;
                if (k is null) break;
                satirlar.AddRange([
                    ("Personel", k.Personel.AdSoyad), ("Departman", k.Personel.Departman?.Ad), ("Şube", k.Sube?.Ad ?? "Konum dışı"),
                    ("Giriş", k.Giris), ("Çıkış", k.Cikis), ("Mola", k.MolaDakika > 0 ? $"{k.MolaDakika} dk" : null),
                    ("Yöntem", k.Yontem), ("Cihaz", k.CihazKimligi), ("Konum dışı nedeni", k.KonumDisiNedeni),
                    ("Şüphe", k.Suphe), ("Onay", k.Durum), ("Mazeret", k.Mazeret)]);
                break;

            case BildirimKaynagi.Belge:
                var belgeler = d.Belgeler.HepsiniGetir();
                var belge = belgeler.FirstOrDefault(x => x.Id == id)
                    ?? belgeler.FirstOrDefault(x => b.Metin.Contains(x.DosyaAdi) && b.Metin.Contains(x.AdSoyad));
                id = belge?.Id;
                if (belge is null) break;
                var kalan = belge.KalanGun(bugun);
                satirlar.AddRange([
                    ("Personel", belge.AdSoyad), ("Belge türü", belge.Tur), ("Dosya", belge.DosyaAdi), ("Boyut", belge.BoyutMetni),
                    ("Yükleme", belge.YuklemeTarihi), ("Bitiş", belge.BitisTarihi),
                    ("Durum", kalan switch { null => "Süresiz", < 0 => $"{-kalan} gün önce doldu", 0 => "Bugün doluyor", _ => $"{kalan} gün kaldı" }),
                    ("Açıklama", belge.Aciklama)]);
                break;

            case BildirimKaynagi.Puantaj:
                satirlar.AddRange([("Personel", b.Alici?.AdSoyad), ("Gün ve vardiya", b.Metin)]);
                break;

            case BildirimKaynagi.Entegrasyon:
                satirlar.Add(("Hata", b.Metin));
                break;
        }
        if (b.Tur == BildirimTuru.Duyuru) satirlar.Add(("Gönderim", b.Zaman));
        satirlar.RemoveAll(s => s.Item2 is null or "");
        return new BildirimDetayi(kaynak, id, satirlar);
    }
}
