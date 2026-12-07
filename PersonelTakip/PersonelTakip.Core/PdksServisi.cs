namespace PersonelTakip.Core;

public enum IslemTuru { Giris, Cikis, MolaBasla, MolaBitir }

/// <summary>Giriş-çıkış işleminin nereden ve nasıl yapıldığı.</summary>
public record IslemBilgisi(IslemYontemi Yontem, Sube? Sube = null, string CihazKimligi = "", string CihazAdi = "",
    Konum? Konum = null, string Mazeret = "", string KonumDisiNedeni = "");

/// <summary>
/// Bütün giriş-çıkış yollarının (düğme, QR, okuyucu, API) geçtiği tek kapı.
/// Konumu ve cihazı doğrular, şüpheli işlemi işaretler, bildirim yazar.
/// </summary>
public class PdksServisi(Depolar depolar, Func<DateTimeOffset>? saat = null)
{
    private const int AyniKisiBeklemeSaniye = 60;
    private static readonly TimeSpan OrtakCihazSuresi = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SubeDegisimSuresi = TimeSpan.FromMinutes(10);

    // Okuyucu, API ve düğme aynı anda çalışabilir; iki açık kayıt oluşmasını önler.
    private static readonly object Kilit = new();

    private readonly Func<DateTimeOffset> _saat = saat ?? (() => DateTimeOffset.Now);
    private readonly PuantajServisi _puantaj = new(depolar.GirisCikislar);

    /// <summary>İşlem kaydedilince çalışır. Webhook buna bağlanır.</summary>
    public event Action<GirisCikis, IslemTuru, DateTime>? IslemYapildi;

    /// <summary>Şimdi giriş yapılırsa kaç dakika geç kalınmış olur? Sıfırsa geç değildir.</summary>
    public int GecKalmaDakikasi(Personel p)
    {
        var simdi = Simdi;
        var atamalar = depolar.Atamalar.HepsiniGetir().Where(a => a.Personel.Id == p.Id).ToList();
        var gun = VardiyaServisi.IsGunu(atamalar, simdi);
        if (VardiyaServisi.Bul(atamalar, gun) is not { } v) return 0;
        if (depolar.GirisCikislar.HepsiniGetir().Any(k => k.Personel.Id == p.Id && k.Durum != OnayDurumu.Reddedildi
                && VardiyaServisi.IsGunu(atamalar, k.Giris) == gun)) return 0;
        var gec = (int)(simdi - v.BaslangicZamani(gun)).TotalMinutes;
        return gec > v.ToleransDakika ? gec : 0;
    }

    public GirisCikis Isle(Personel p, IslemTuru tur, IslemBilgisi b)
    {
        GirisCikis kayit;
        var simdi = Simdi;
        lock (Kilit)
        {
            var konumDisi = b.KonumDisiNedeni.Trim();
            var supheler = konumDisi == "" ? KonumDenetle(b) : [];
            supheler.AddRange(SupheleriBul(p, b, simdi));

            if (tur == IslemTuru.Giris)
            {
                kayit = new GirisCikis(p, simdi, durum: konumDisi == "" ? OnayDurumu.Onaylandi : OnayDurumu.Bekliyor)
                {
                    Sube = konumDisi == "" ? b.Sube : null, Yontem = b.Yontem, CihazKimligi = b.CihazKimligi,
                    KonumDisiNedeni = konumDisi, Mazeret = b.Mazeret.Trim()
                };
                supheler.ForEach(kayit.SupheEkle);
                _puantaj.GirisYap(kayit);
            }
            else
            {
                kayit = _puantaj.AcikKayit(p) ?? throw new IsKuraliException($"{p.AdSoyad} için açık giriş kaydı yok.");
                if (tur == IslemTuru.Cikis) kayit.CikisYap(simdi);
                else if (tur == IslemTuru.MolaBasla) kayit.MolaBasla(simdi);
                else kayit.MolaBitir(simdi);
                // Kaydın onay durumu girişe aittir; çıkışın konum dışı olması şüphe olarak görünür.
                if (konumDisi != "") kayit.SupheEkle($"Konum dışı işlem: {konumDisi}");
                supheler.ForEach(kayit.SupheEkle);
                depolar.GirisCikislar.Guncelle(kayit);
            }
            Bildir(kayit, tur, simdi, supheler);
        }
        IslemYapildi?.Invoke(kayit, tur, simdi);
        return kayit;
    }

    /// <summary>Okuyucu cihaz: personelin QR kodunu doğrular, içerideyse çıkış, değilse giriş yapar.</summary>
    public (GirisCikis Kayit, IslemTuru Tur) KisiselQrIsle(string qrMetni, Sube? sube, string cihazAdi = "")
    {
        var qr = QrKod.Coz(qrMetni);
        if (qr.Tur == QrTuru.Sube) throw new IsKuraliException("Okuyucu, şube değil personel QR kodu bekler.");
        var p = depolar.Personeller.HepsiniGetir().FirstOrDefault(x => x.Id == qr.Id)
            ?? throw new IsKuraliException("Personel bulunamadı.");
        qr.Dogrula(p.QrAnahtar, _saat());

        lock (Kilit)
        {
            var simdi = Simdi;
            var sonIslem = depolar.GirisCikislar.HepsiniGetir().Where(k => k.Personel.Id == p.Id)
                .Select(k => k.Cikis ?? k.Giris).DefaultIfEmpty().Max();
            if ((simdi - sonIslem).TotalSeconds < AyniKisiBeklemeSaniye)
                throw new IsKuraliException($"{p.AdSoyad}: işlem az önce yapıldı. Bir dakika bekleyin.");
            var tur = _puantaj.AcikKayit(p) is null ? IslemTuru.Giris : IslemTuru.Cikis;
            var yontem = qr.Tur == QrTuru.Kart ? IslemYontemi.KartQr : IslemYontemi.KisiselQr;
            return (Isle(p, tur, new IslemBilgisi(yontem, sube, CihazAdi: cihazAdi)), tur);
        }
    }

    /// <summary>Personelin okuttuğu şube QR kodunu doğrular.</summary>
    public Sube SubeQrCoz(string qrMetni)
    {
        var qr = QrKod.Coz(qrMetni);
        if (qr.Tur != QrTuru.Sube) throw new IsKuraliException("Şube QR kodunu okutun.");
        var sube = depolar.Subeler.HepsiniGetir().FirstOrDefault(s => s.Id == qr.Id)
            ?? throw new IsKuraliException("Şube bulunamadı.");
        qr.Dogrula(sube.QrAnahtar, _saat());
        return sube;
    }

    public void MazeretEkle(GirisCikis kayit, string mazeret)
    {
        kayit.Mazeret = mazeret.Trim();
        depolar.GirisCikislar.Guncelle(kayit);
    }

    private DateTime Simdi => _saat().LocalDateTime is var t ? new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, t.Second) : default;

    private static List<string> KonumDenetle(IslemBilgisi b)
    {
        // Okuyucu zaten şubededir, API güvenilen sistemdir; konum yalnızca personelin kendi işleminde aranır.
        if (b.Yontem is not (IslemYontemi.KonumSecimi or IslemYontemi.SubeQr) || b.Sube?.Konum is not { } hedef) return [];
        if (b.Konum is null) return ["Konum doğrulanamadı"];
        var uzaklik = hedef.MetreUzaklik(b.Konum);
        return uzaklik <= b.Sube.YaricapMetre
            ? []
            : throw new IsKuraliException($"{b.Sube.Ad} şubesine {uzaklik:n0} metre uzaktasınız. Konum dışı işlem ekleyebilirsiniz.");
    }

    private List<string> SupheleriBul(Personel p, IslemBilgisi b, DateTime simdi)
    {
        var sonuc = new List<string>();
        var kayitlar = depolar.GirisCikislar.HepsiniGetir();

        if (b.CihazKimligi != "")
        {
            var cihazlar = depolar.Cihazlar.HepsiniGetir().Where(c => c.Personel.Id == p.Id).ToList();
            var cihaz = cihazlar.FirstOrDefault(c => c.Kimlik == b.CihazKimligi);
            if (cihaz is { Durum: OnayDurumu.Reddedildi }) throw new IsKuraliException("Bu cihaz sizin için engellenmiş.");
            if (cihaz is null)
                // İlk cihaz kendiliğinden tanınır, sonrakiler yönetici onayı bekler.
                depolar.Cihazlar.Ekle(cihaz = new Cihaz(p, b.CihazKimligi, b.CihazAdi,
                    cihazlar.Count == 0 ? OnayDurumu.Onaylandi : OnayDurumu.Bekliyor));
            if (cihaz.Durum == OnayDurumu.Bekliyor) sonuc.Add("Tanınmayan cihaz");

            if (kayitlar.Any(k => k.Personel.Id != p.Id && k.CihazKimligi == b.CihazKimligi
                    && (simdi - (k.Cikis ?? k.Giris)).Duration() < OrtakCihazSuresi))
                sonuc.Add("Aynı cihazdan kısa sürede başka personel işlem yaptı");
        }

        if (b.Sube is not null && kayitlar.Any(k => k.Personel.Id == p.Id && k.Sube is not null && k.Sube.Id != b.Sube.Id
                && simdi - (k.Cikis ?? k.Giris) < SubeDegisimSuresi))
            sonuc.Add("Kısa sürede farklı şube");

        if (depolar.Izinler.HepsiniGetir().Any(i => i.Personel.Id == p.Id && i is not SaatlikIzin
                && i.Durum == OnayDurumu.Onaylandi && i.Baslangic <= simdi.Date && simdi.Date <= i.Bitis))
            sonuc.Add("İzinli günde işlem");
        return sonuc;
    }

    private void Bildir(GirisCikis k, IslemTuru tur, DateTime simdi, List<string> supheler)
    {
        var islem = tur switch
        {
            IslemTuru.Giris => "giriş yaptı", IslemTuru.Cikis => "çıkış yaptı",
            IslemTuru.MolaBasla => "molaya çıktı", _ => "moladan döndü"
        };
        depolar.Bildirimler.Ekle(new Bildirim
        {
            Tur = BildirimTuru.GirisCikis, Zaman = simdi, Baslik = $"{k.Personel.AdSoyad} {islem}",
            Metin = k.Durum == OnayDurumu.Bekliyor ? $"Konum dışı, onay bekliyor: {k.KonumDisiNedeni}" : k.Sube?.Ad ?? "",
            Kaynak = BildirimKaynagi.GirisCikis, KaynakId = k.Id
        });
        if (supheler.Count > 0)
            depolar.Bildirimler.Ekle(new Bildirim
            {
                Tur = BildirimTuru.Suphe, Zaman = simdi, Baslik = $"Şüpheli işlem: {k.Personel.AdSoyad}",
                Metin = string.Join("; ", supheler), Kaynak = BildirimKaynagi.GirisCikis, KaynakId = k.Id
            });
    }
}
