namespace PersonelTakip.Core;

/// <summary>Sihirbazda toplanan bütün bilgiler. Personel ve özlük henüz kaydedilmemiştir (Id = 0).</summary>
public record YeniPersonelTalebi(Personel Personel, Ozluk Ozluk, Vardiya? Vardiya, bool HesapAc, Rol Rol, string KullaniciAdi);

/// <param name="GeciciSifre">Yalnızca bu sonuçta görünür; veritabanında hash'i saklanır.</param>
public record PersonelKaydiSonucu(Personel Personel, Kullanici? Kullanici, string? GeciciSifre, IReadOnlyList<string> Hatirlatmalar);

/// <summary>
/// Yeni personeli özlük, vardiya ataması ve giriş hesabıyla birlikte kaydeder. Bütün denetimler yazmadan önce yapılır;
/// böylece bir adım reddedilirse yarım kayıt kalmaz.
/// </summary>
/// <param name="oturum">Kaydı açan. Verilirse hesap rolü onun verebileceği rollerle sınırlanır (yazmadan önce denetlenir).</param>
public class PersonelKayitServisi(Depolar depolar, Kullanici? oturum = null)
{
    public PersonelKaydiSonucu Kaydet(YeniPersonelTalebi talep, DateTime simdi)
    {
        Denetle(talep, simdi);
        var p = talep.Personel;

        depolar.Personeller.Ekle(p);
        new OzlukServisi(depolar).Kaydet(talep.Ozluk);
        if (talep.Vardiya is { } vardiya) new VardiyaServisi(depolar).Ata(new VardiyaAtama(p, vardiya, p.IseGirisTarihi));

        Kullanici? kullanici = null;
        string? sifre = null;
        if (talep.HesapAc)
        {
            kullanici = new Kullanici(talep.KullaniciAdi, talep.Rol, p);
            sifre = HesapBilgisi.GeciciSifre();
            new KullaniciServisi(depolar.Kullanicilar).Ekle(kullanici, sifre, gecici: true);
        }

        var hatirlatmalar = Hatirlatmalar(talep, simdi);
        foreach (var metin in hatirlatmalar)
            depolar.Bildirimler.Ekle(new Bildirim
            {
                Tur = BildirimTuru.Sistem, Baslik = $"{p.AdSoyad}: işe giriş", Metin = metin, Zaman = simdi
            });
        return new PersonelKaydiSonucu(p, kullanici, sifre, hatirlatmalar);
    }

    /// <summary>Sihirbaz her adımda da çağırır; ilk hatada durur.</summary>
    public void Denetle(YeniPersonelTalebi talep, DateTime simdi)
    {
        var p = talep.Personel;
        var o = talep.Ozluk;
        if (o.TcKimlikNo != "" && depolar.Ozlukler.Tumu().Any(x => x.TcKimlikNo == o.TcKimlikNo))
            throw new IsKuraliException("Bu TC kimlik numarası başka bir personelde kayıtlı.");
        if (o.DogumTarihi is { } dogum)
        {
            if (dogum > simdi.Date) throw new IsKuraliException("Doğum tarihi ileri bir tarih olamaz.");
            if (o.Yas(p.IseGirisTarihi) < 15)
                throw new IsKuraliException("15 yaşını doldurmamış kişi çalıştırılamaz (4857 m. 71).");
        }
        if (talep.HesapAc)
        {
            if (string.IsNullOrWhiteSpace(talep.KullaniciAdi)) throw new IsKuraliException("Kullanıcı adı boş olamaz.");
            if (depolar.Kullanicilar.Tumu().Any(k =>
                    string.Equals(k.KullaniciAdi, talep.KullaniciAdi.Trim(), StringComparison.CurrentCultureIgnoreCase)))
                throw new IsKuraliException($"\"{talep.KullaniciAdi.Trim()}\" kullanıcı adı alınmış.");
            if (talep.Rol == Rol.Yonetici) throw new IsKuraliException("Yönetici hesabı Kullanıcılar ekranından açılır.");
            if (oturum is not null && (!oturum.Var(Yetki.HesapYonet) || !YetkiProfili.Verebilecegi(oturum.Rol).Contains(talep.Rol)))
                throw new IsKuraliException($"{YetkiProfili.RolAdi(talep.Rol)} rolünü verme yetkiniz yok.");
            YetkiProfili.Denetle(talep.Rol, p);
        }
    }

    /// <summary>Eksik evraklar ve SGK bildirgesi (5510 m. 8: sigortalı çalışmaya başlamadan önce verilir).</summary>
    public static List<string> Hatirlatmalar(YeniPersonelTalebi talep, DateTime simdi)
    {
        var liste = new List<string>();
        var eksik = talep.Ozluk.EksikEvraklar.Select(EvrakAdi).ToList();
        if (eksik.Count > 0) liste.Add($"Eksik işe giriş evrakı: {string.Join(", ", eksik)}.");
        var giris = talep.Personel.IseGirisTarihi;
        liste.Add(giris >= simdi.Date
            ? $"SGK işe giriş bildirgesini {(giris == simdi.Date ? "bugün" : giris.ToString("dd.MM.yyyy") + " tarihinde")} işe başlamadan önce verin."
            : "SGK işe giriş bildirgesinin süresi geçmiş olabilir; bildirgeyi hemen kontrol edin.");
        if (talep.Ozluk.Iban == "") liste.Add("Maaş ödemesi için IBAN alınmadı.");
        return liste;
    }

    public static string EvrakAdi(IseGirisEvraki evrak) => evrak switch
    {
        IseGirisEvraki.KimlikFotokopisi => "kimlik fotokopisi",
        IseGirisEvraki.Ikametgah => "ikametgâh",
        IseGirisEvraki.Diploma => "diploma",
        IseGirisEvraki.SaglikRaporu => "sağlık raporu",
        IseGirisEvraki.Fotograf => "fotoğraf",
        IseGirisEvraki.ImzaliSozlesme => "imzalı iş sözleşmesi",
        IseGirisEvraki.KvkkAydinlatma => "KVKK aydınlatma metni",
        IseGirisEvraki.AdliSicil => "adli sicil kaydı",
        _ => evrak.ToString()
    };
}
