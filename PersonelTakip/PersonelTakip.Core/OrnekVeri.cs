namespace PersonelTakip.Core;

/// <summary>
/// Sunum için uydurma kayıtlar. Var olanı silmez, yalnızca eksikleri tamamlar; tekrar çalışınca bugüne kadar olan günleri doldurur.
/// Listede olmayan bir personel varsa çalışmaz, böylece gerçek kayıtlara karışmaz.
/// </summary>
public static class OrnekVeri
{
    private const int GecmisGun = 60;

    private record Kisi(string Ad, string Soyad, PersonelTuru Tur, string Departman, string Sube, string Vardiya,
        decimal Ucret, int KidemAy, decimal Miktar = 0)
    {
        public string AdSoyad => $"{Ad} {Soyad}";
    }

    // Ad sırasında ilk kişi Ayşe kalmalı: "Örnek Personel" girişi ilk kişiyle açılır ve bugünkü girişini kullanıcı dener.
    private static readonly Kisi[] Kisiler =
    [
        new("Ayşe", "Örnek", PersonelTuru.TamZamanli, "Yazılım", "Merkez", "Gündüz", 85000, 74),
        new("Mehmet", "Deneme", PersonelTuru.TamZamanli, "Muhasebe", "Merkez", "Gündüz", 62000, 27),
        new("Elif", "Sınama", PersonelTuru.TamZamanli, "Yazılım", "Merkez", "Gündüz", 74000, 192),
        new("Can", "Taslak", PersonelTuru.Saatlik, "Depo", "Depo", "Akşam", 250, 13, 200),
        new("Deniz", "Prova", PersonelTuru.Stajyer, "Yazılım", "Merkez", "Gündüz", 900, 2, 20),
        new("Burak", "Numune", PersonelTuru.TamZamanli, "Satış", "Ankara", "Gündüz", 58000, 31),
        new("Zeynep", "Misal", PersonelTuru.TamZamanli, "İnsan Kaynakları", "Merkez", "Gündüz", 66000, 48),
        new("Emre", "Kurgu", PersonelTuru.TamZamanli, "Yazılım", "Merkez", "Gündüz", 92000, 65),
        new("Selin", "Model", PersonelTuru.TamZamanli, "Satış", "İzmir", "Gündüz", 56000, 19),
        new("Murat", "Temsil", PersonelTuru.TamZamanli, "Üretim", "Depo", "Sabah", 52000, 88),
        new("Gizem", "Şablon", PersonelTuru.TamZamanli, "Muhasebe", "Merkez", "Gündüz", 60000, 15),
        new("Hakan", "Kalıp", PersonelTuru.Saatlik, "Üretim", "Depo", "Gece", 280, 40, 180),
        new("İrem", "Eskiz", PersonelTuru.Stajyer, "Satış", "Ankara", "Gündüz", 900, 3, 20),
        new("Kerem", "Maket", PersonelTuru.Saatlik, "Depo", "Depo", "Akşam", 240, 9, 190),
        new("Leyla", "Kesit", PersonelTuru.TamZamanli, "İnsan Kaynakları", "Ankara", "Gündüz", 61000, 37),
        new("Onur", "Tasarı", PersonelTuru.TamZamanli, "Üretim", "Depo", "Gece", 54000, 52),
        new("Pınar", "Örneklem", PersonelTuru.TamZamanli, "Satış", "İzmir", "Gündüz", 59000, 23),
        new("Serkan", "Varsayım", PersonelTuru.TamZamanli, "Üretim", "Depo", "Sabah", 51000, 110),
        new("Tuğçe", "Senaryo", PersonelTuru.TamZamanli, "Yazılım", "İzmir", "Gündüz", 78000, 14),
        new("Umut", "Simge", PersonelTuru.Stajyer, "Muhasebe", "Merkez", "Gündüz", 900, 4, 20)
    ];

    public static bool Yuklenebilir(Depolar depolar) =>
        depolar.Personeller.HepsiniGetir().All(p => Kisiler.Any(k => k.AdSoyad == p.AdSoyad));

    /// <param name="uretici">Verilirse örnek belgeler bu üreticinin PDF'leridir; verilmezse kısa metin dosyalarıdır (testler).</param>
    public static void Yukle(Depolar depolar, DateTime? an = null, IOrnekBelgeUretici? uretici = null)
    {
        if (!Yuklenebilir(depolar))
            throw new IsKuraliException("Örnek veri, örnek olmayan personel varken yüklenmez.");

        var simdi = an ?? DateTime.Now;
        TanimlariEkle(depolar);
        PersonelleriEkle(depolar, simdi.Date);
        IzinleriEkle(depolar, simdi.Date);
        GirisCikislariEkle(depolar, simdi);
        MesaileriEkle(depolar, simdi);
        BildirimleriEkle(depolar, simdi);
        CihazlariEkle(depolar);
        ZimmetleriEkle(depolar, simdi.Date);
        OzlukleriEkle(depolar, simdi.Date, uretici);
        IseGirisBilgileriniDoldur(depolar);
        if (uretici is not null) EskiBelgeleriYenile(depolar, simdi.Date, uretici);
    }

    /// <summary>
    /// Özlük boşsa ekler. TC numaraları 1000000 ile başlayan uydurma ama algoritmaya uyan numaralardır.
    /// İki kişinin bilgisi eksik bırakılır; bazı belgelerin süresi yakında dolar.
    /// </summary>
    private static void OzlukleriEkle(Depolar depolar, DateTime bugun, IOrnekBelgeUretici? uretici)
    {
        if (depolar.Ozlukler.HepsiniGetir().Count > 0) return;
        var personeller = depolar.Personeller.HepsiniGetir().OrderBy(p => p.AdSoyad).ToList();
        var servis = new OzlukServisi(depolar);
        for (var i = 0; i < personeller.Count - 2; i++)
        {
            var p = personeller[i];
            var rastgele = new Random(p.AdSoyad.Length * 31 + i);
            servis.Kaydet(new Ozluk
            {
                Personel = p, TcKimlikNo = TcKimlik.Tamamla($"1000000{i + 10:00}"),
                DogumTarihi = new DateTime(1975 + rastgele.Next(28), 1 + rastgele.Next(12), 1 + rastgele.Next(28)),
                Telefon = $"0555 000 {i + 10:00} {i * 7 % 100:00}", Eposta = $"{Ascii(p.Ad)}.{Ascii(p.Soyad)}@example.com",
                Adres = $"Örnek Mah. {i + 1}. Sok. No {rastgele.Next(1, 60)}, {p.Sube?.Ad ?? "Merkez"}",
                AcilKisi = $"{personeller[(i + 3) % personeller.Count].Ad} {p.Soyad}", AcilTelefon = $"0532 000 {i + 20:00} {i * 3 % 100:00}"
            });
        }
        BelgeleriEkle(depolar, bugun, uretici);
    }

    /// <summary>
    /// Özlükteki işe giriş alanlarını (unvan, acil kişi yakınlığı, IBAN, teslim alınan evraklar) doldurur.
    /// Yalnızca bu alanları hiç doldurulmamış kayıtlara dokunur; böylece eski veritabanları da güncellenir.
    /// IBAN'lar mod-97 kuralına uyan uydurma numaralardır. Bazı kişilerde evrak veya IBAN bilerek eksik bırakılır.
    /// </summary>
    private static void IseGirisBilgileriniDoldur(Depolar depolar)
    {
        string[] unvanlar = ["Uzmanı", "Kıdemli Uzmanı", "Teknisyeni", "Operatörü", "Sorumlusu", "Asistanı"];
        string[] yakinliklar = ["Eşi", "Annesi", "Babası", "Kardeşi"];
        var ozlukler = depolar.Ozlukler.HepsiniGetir().OrderBy(o => o.AdSoyad).ToList();
        for (var i = 0; i < ozlukler.Count; i++)
        {
            var o = ozlukler[i];
            if (o.Unvan != "" || o.Iban != "" || o.Evraklar != IseGirisEvraki.Yok) continue;
            var departman = o.Personel.Departman?.Ad ?? "Merkez";
            o.Unvan = $"{departman} {unvanlar[i % unvanlar.Length]}";
            o.AcilYakinlik = yakinliklar[i % yakinliklar.Length];
            if (i % 6 != 5) o.Iban = Iban.Olustur($"000{10 + i % 5 * 2}0{4_712_385_906_000_000L + i * 793_117_029_311L:0000000000000000}");
            o.Evraklar = IseGirisEvraki.Zorunlu;
            if (i % 5 == 3) o.Evraklar &= ~IseGirisEvraki.Diploma;
            if (i % 7 == 4) o.Evraklar &= ~(IseGirisEvraki.SaglikRaporu | IseGirisEvraki.Fotograf);
            depolar.Ozlukler.Guncelle(o);
        }
    }

    /// <summary>
    /// Herkese iş sözleşmesi; bazılarına sağlık raporu (EK-2 muayene formu), diploma ve nüfus kayıt örneği.
    /// Bazı sağlık raporlarının süresi yakında dolar veya dolmuştur.
    /// </summary>
    private static void BelgeleriEkle(Depolar depolar, DateTime bugun, IOrnekBelgeUretici? uretici)
    {
        var servis = new OzlukServisi(depolar);
        var ozlukler = depolar.Ozlukler.HepsiniGetir().OrderBy(o => o.AdSoyad).ToList();
        for (var i = 0; i < ozlukler.Count; i++)
        {
            var o = ozlukler[i];
            var p = o.Personel;
            void Ekle(BelgeTuru tur, string ad, DateTime tarih, DateTime? bitis, string aciklama)
            {
                var icerik = uretici?.Uret(tur, o, tarih)
                    ?? System.Text.Encoding.UTF8.GetBytes($"{aciklama} (örnek)\r\n{p.AdSoyad}\r\n{tarih:dd.MM.yyyy}");
                servis.BelgeEkle(p, tur, $"{ad}-{Ascii(p.Ad)}-{Ascii(p.Soyad)}.{(uretici is null ? "txt" : "pdf")}", icerik, bitis, aciklama);
            }

            Ekle(BelgeTuru.Sozlesme, "is-sozlesmesi", p.IseGirisTarihi, null, "Belirsiz süreli iş sözleşmesi");
            if (i % 4 == 0)
            {
                // Periyodik muayene yılda bir; bitişi bugüne göre dağıtılır (bazısı dolmuş, bazısı yaklaşıyor).
                var bitis = bugun.AddDays(i * 3 - 5);
                Ekle(BelgeTuru.SaglikRaporu, "periyodik-muayene", bitis.AddYears(-1), bitis, "Periyodik muayene");
            }
            else if (i % 4 == 2)
                Ekle(BelgeTuru.SaglikRaporu, "ise-giris-muayenesi", p.IseGirisTarihi.AddDays(-3), p.IseGirisTarihi.AddDays(-3).AddYears(5),
                    "İşe giriş muayenesi");
            if (i % 3 == 1) Ekle(BelgeTuru.Diploma, "diploma", new DateTime(Math.Max(1995, p.IseGirisTarihi.Year - 1), 6, 30), null, "Lisans diploması");
            if (i % 3 == 2) Ekle(BelgeTuru.Kimlik, "nufus-kayit-ornegi", p.IseGirisTarihi.AddDays(-7), null, "Nüfus kayıt örneği");
        }
    }

    /// <summary>
    /// Önceki sürümün yüklediği metin (.txt) örnek belgeleri PDF'leriyle değiştirir. Kullanıcının eklediği belgelere dokunmaz.
    /// </summary>
    private static void EskiBelgeleriYenile(Depolar depolar, DateTime bugun, IOrnekBelgeUretici uretici)
    {
        var eskiler = depolar.Belgeler.HepsiniGetir().Where(b => b.DosyaAdi.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)
            && (b.DosyaAdi.StartsWith("is-sozlesmesi-") || b.DosyaAdi.StartsWith("saglik-raporu-"))).ToList();
        if (eskiler.Count == 0) return;
        foreach (var b in eskiler) depolar.Belgeler.Sil(b.Id);
        if (!depolar.Belgeler.HepsiniGetir().Any(b => b.DosyaAdi.EndsWith(".pdf"))) BelgeleriEkle(depolar, bugun, uretici);
    }

    private static string Ascii(string metin) => string.Concat(metin.Replace('İ', 'i').Replace('I', 'ı').ToLowerInvariant().Select(c => c switch
    {
        'ç' => 'c', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ş' => 's', 'ü' => 'u', _ => c
    }));

    /// <summary>Demirbaş listesi boşsa eşya ekler ve bir kısmını personele verir; biri iade edilmiş, biri arızalıdır.</summary>
    private static void ZimmetleriEkle(Depolar depolar, DateTime bugun)
    {
        if (depolar.Demirbaslar.HepsiniGetir().Count > 0) return;
        (string Ad, DemirbasTuru Tur, string Seri, decimal Deger)[] esyalar =
        [
            ("Dizüstü bilgisayar", DemirbasTuru.Bilgisayar, "NB-2401", 42_000), ("Dizüstü bilgisayar", DemirbasTuru.Bilgisayar, "NB-2402", 42_000),
            ("Dizüstü bilgisayar", DemirbasTuru.Bilgisayar, "NB-2403", 42_000), ("Masaüstü bilgisayar", DemirbasTuru.Bilgisayar, "PC-1107", 31_500),
            ("Cep telefonu", DemirbasTuru.Telefon, "TEL-0311", 18_000), ("Cep telefonu", DemirbasTuru.Telefon, "TEL-0312", 18_000),
            ("Şirket aracı", DemirbasTuru.Arac, "06 ABC 123", 1_150_000), ("Forklift", DemirbasTuru.Arac, "FL-02", 640_000),
            ("Giriş kartı", DemirbasTuru.Kart, "KART-501", 150), ("Giriş kartı", DemirbasTuru.Kart, "KART-502", 150),
            ("El terminali", DemirbasTuru.Diger, "ET-09", 9_800), ("Projeksiyon cihazı", DemirbasTuru.Diger, "PJ-01", 14_500)
        ];
        foreach (var e in esyalar) depolar.Demirbaslar.Ekle(new Demirbas { Ad = e.Ad, Tur = e.Tur, SeriNo = e.Seri, Deger = e.Deger });

        var demirbaslar = depolar.Demirbaslar.HepsiniGetir().ToDictionary(d => d.SeriNo);
        var personeller = depolar.Personeller.HepsiniGetir().OrderBy(p => p.AdSoyad).ToList();
        var servis = new ZimmetServisi(depolar);
        (string Seri, int Kisi, int GunOnce)[] verilenler =
            [("NB-2401", 0, 40), ("TEL-0311", 0, 40), ("NB-2402", 1, 30), ("06 ABC 123", 2, 25), ("FL-02", 5, 50), ("KART-501", 3, 20), ("ET-09", 5, 50)];
        foreach (var (seri, kisi, gunOnce) in verilenler)
            if (kisi < personeller.Count) servis.Ver(demirbaslar[seri], personeller[kisi], Tarih(personeller[kisi], gunOnce));

        if (personeller.Count > 4)
        {
            servis.IadeAl(servis.Ver(demirbaslar["NB-2403"], personeller[4], Tarih(personeller[4], 55)), bugun);
            servis.IadeAl(servis.Ver(demirbaslar["TEL-0312"], personeller[4], Tarih(personeller[4], 55)), bugun, arizali: true);
        }

        // Yeni başlayan kişiye işe girişten önce zimmet verilemez.
        DateTime Tarih(Personel p, int gunOnce) => bugun.AddDays(-gunOnce) < p.IseGirisTarihi.Date ? p.IseGirisTarihi.Date : bugun.AddDays(-gunOnce);
    }

    private static void TanimlariEkle(Depolar depolar)
    {
        Tamamla(depolar.Departmanlar, d => d.Ad, Kisiler.Select(k => k.Departman).Distinct().Select(ad => new Departman { Ad = ad }));
        // Merkez ve Depo konumsuzdur: bu şubelerde konum doğrulaması olmadan giriş denenebilir.
        Tamamla(depolar.Subeler, s => s.Ad,
        [
            new Sube { Ad = "Merkez" }, new Sube { Ad = "Depo" },
            new Sube { Ad = "Ankara", Konum = new Konum(39.9208, 32.8541) },
            new Sube { Ad = "İzmir", Konum = new Konum(38.4189, 27.1287), YaricapMetre = 150 }
        ]);
        Tamamla(depolar.Vardiyalar, v => v.Ad,
        [
            new Vardiya { Ad = "Gündüz" },
            new Vardiya { Ad = "Akşam", Baslangic = TimeSpan.FromHours(16), Bitis = TimeSpan.Zero, MolaDakika = 30 },
            new Vardiya
            {
                Ad = "Sabah", Baslangic = TimeSpan.FromHours(7), Bitis = TimeSpan.FromHours(15), MolaDakika = 30,
                Gunler = HaftaGunleri.HaftaIci | HaftaGunleri.Cumartesi
            },
            new Vardiya { Ad = "Gece", Baslangic = TimeSpan.FromHours(23), Bitis = TimeSpan.FromHours(7), MolaDakika = 30 }
        ]);
    }

    private static void PersonelleriEkle(Depolar depolar, DateTime bugun)
    {
        var departmanlar = depolar.Departmanlar.HepsiniGetir();
        var subeler = depolar.Subeler.HepsiniGetir();
        Tamamla(depolar.Personeller, p => p.AdSoyad, Kisiler.Select(k =>
        {
            var p = PersonelFabrikasi.Olustur(k.Tur);
            (p.Ad, p.Soyad, p.BirimUcret, p.IseGirisTarihi) = (k.Ad, k.Soyad, k.Ucret, bugun.AddMonths(-k.KidemAy));
            p.Departman = departmanlar.First(d => d.Ad == k.Departman);
            p.Sube = subeler.First(s => s.Ad == k.Sube);
            if (p is PuantajliPersonel puantajli) puantajli.Miktar = k.Miktar;
            return p;
        }));

        var vardiyalar = depolar.Vardiyalar.HepsiniGetir();
        var atamalar = depolar.Atamalar.HepsiniGetir();
        foreach (var p in depolar.Personeller.HepsiniGetir())
        {
            var bas = bugun.AddDays(-GecmisGun);
            if (bas < p.IseGirisTarihi.Date) bas = p.IseGirisTarihi.Date;
            var vardiya = vardiyalar.First(v => v.Ad == Kisiler.First(k => k.AdSoyad == p.AdSoyad).Vardiya);
            var ilk = atamalar.Where(a => a.Personel.Id == p.Id).MinBy(a => a.Baslangic);
            if (ilk is null) depolar.Atamalar.Ekle(new VardiyaAtama(p, vardiya, bas));
            else if (bas < ilk.Baslangic) depolar.Atamalar.Ekle(new VardiyaAtama(p, vardiya, bas, ilk.Baslangic.AddDays(-1)));
        }
    }

    /// <summary>Yalnızca hiç izni olmayan kişilere eklenir. Gün sayıları bugüne göredir.</summary>
    private static void IzinleriEkle(Depolar depolar, DateTime bugun)
    {
        const OnayDurumu onayli = OnayDurumu.Onaylandi, bekliyor = OnayDurumu.Bekliyor, ret = OnayDurumu.Reddedildi;
        (string Ad, IzinTuru Tur, int Bas, int Bit, OnayDurumu Durum, string Aciklama)[] plan =
        [
            ("Ayşe", IzinTuru.Yillik, 10, 14, bekliyor, "Aile ziyareti"),
            ("Mehmet", IzinTuru.Yillik, 7, 11, bekliyor, "Tatil"),
            ("Elif", IzinTuru.Ucretsiz, 2, 3, onayli, "Taşınma"),
            ("Burak", IzinTuru.Raporlu, -1, 2, onayli, "Doktor raporu"),
            ("Zeynep", IzinTuru.Yillik, -24, -18, onayli, "Tatil"),
            ("Emre", IzinTuru.Yillik, 0, 4, onayli, "Tatil"),
            ("Emre", IzinTuru.Raporlu, -35, -34, onayli, "Grip"),
            ("Selin", IzinTuru.Yillik, 18, 24, bekliyor, "Düğün"),
            ("Murat", IzinTuru.Ucretsiz, -12, -11, onayli, "Özel iş"),
            ("Gizem", IzinTuru.Yillik, -40, -38, onayli, "Kısa tatil"),
            ("Gizem", IzinTuru.Yillik, 5, 6, ret, "Dönem kapanışına denk geliyor"),
            ("İrem", IzinTuru.Ucretsiz, 4, 5, bekliyor, "Sınav"),
            ("Onur", IzinTuru.Raporlu, -8, -6, onayli, "Doktor raporu"),
            ("Pınar", IzinTuru.Yillik, -1, 3, onayli, "Tatil"),
            ("Serkan", IzinTuru.Yillik, 25, 35, onayli, "Yıllık izin")
        ];
        var izinliler = depolar.Izinler.HepsiniGetir().Select(i => i.Personel.Id).ToHashSet();
        var personeller = depolar.Personeller.HepsiniGetir().Where(p => !izinliler.Contains(p.Id)).ToList();
        foreach (var (ad, tur, bas, bit, durum, aciklama) in plan)
            if (personeller.Find(p => p.Ad == ad) is { } p)
            {
                var izin = Izin.Olustur(tur, p, bugun.AddDays(bas), bugun.AddDays(bit), durum);
                izin.Aciklama = aciklama;
                depolar.Izinler.Ekle(izin);
            }

        foreach (var (ad, gun, saat, durum) in new[] { ("Leyla", 1, 10, bekliyor), ("Tuğçe", -5, 9, onayli) })
            if (personeller.Find(p => p.Ad == ad) is { } p)
                depolar.Izinler.Ekle(new SaatlikIzin(p, bugun.AddDays(gun), TimeSpan.FromHours(saat), TimeSpan.FromHours(saat + 2), durum)
                {
                    Aciklama = "Hastane randevusu"
                });
    }

    private static void GirisCikislariEkle(Depolar depolar, DateTime simdi)
    {
        var atamalar = depolar.Atamalar.HepsiniGetir().ToLookup(a => a.Personel.Id);
        AcikKalanlariKapat(depolar, atamalar, simdi);
        var kayitlar = depolar.GirisCikislar.HepsiniGetir().ToLookup(k => k.Personel.Id);
        var izinler = depolar.Izinler.HepsiniGetir()
            .Where(i => i is not SaatlikIzin && i.Durum == OnayDurumu.Onaylandi).ToLookup(i => i.Personel.Id);
        var tatiller = TatilTakvimi.Olustur(depolar);

        foreach (var p in depolar.Personeller.HepsiniGetir())
            for (var gun = simdi.Date.AddDays(-GecmisGun); gun <= simdi.Date; gun = gun.AddDays(1))
            {
                if (VardiyaServisi.Bul(atamalar[p.Id], gun) is not { } vardiya) continue;
                if (izinler[p.Id].Any(i => i.Baslangic <= gun && gun <= i.Bitis)) continue;
                if (tatiller.TamGunTatil(gun)) continue; // Örnek personel bayramda çalışmaz.
                if (GunuUret(p, vardiya, gun, simdi) is not { } yeni) continue;
                if (yeni.Cikis is null && p.AdSoyad == Kisiler[0].AdSoyad) continue;
                var son = yeni.Cikis ?? DateTime.MaxValue;
                var dolu = kayitlar[p.Id].Any(k => VardiyaServisi.IsGunu(atamalar[p.Id], k.Giris) == gun
                    || (k.Giris < son && yeni.Giris < (k.Cikis ?? DateTime.MaxValue)));
                if (!dolu) depolar.GirisCikislar.Ekle(yeni);
            }
    }

    /// <summary>Önceki yüklemede "içeride" kalanların çıkışı, vardiyası bittiyse tamamlanır.</summary>
    private static void AcikKalanlariKapat(Depolar depolar, ILookup<int, VardiyaAtama> atamalar, DateTime simdi)
    {
        foreach (var k in depolar.GirisCikislar.HepsiniGetir().Where(k => k.Cikis is null))
        {
            var gun = VardiyaServisi.IsGunu(atamalar[k.Personel.Id], k.Giris);
            var bitis = VardiyaServisi.Bul(atamalar[k.Personel.Id], gun)?.BitisZamani(gun);
            var cikis = bitis > k.Giris ? bitis.Value : k.Giris.AddHours(8);
            if (cikis > simdi || k.MolaBaslangic > cikis) continue;
            k.CikisYap(cikis);
            depolar.GirisCikislar.Guncelle(k);
        }
    }

    /// <summary>Aynı kişi ve gün hep aynı sonucu verir. Devamsız günde veya vardiya başlamadıysa null döner.</summary>
    private static GirisCikis? GunuUret(Personel p, Vardiya vardiya, DateTime gun, DateTime simdi)
    {
        var sira = Array.FindIndex(Kisiler, k => k.AdSoyad == p.AdSoyad);
        var rastgele = new Random(gun.DayOfYear * 100 + sira);
        var zar = rastgele.Next(100);
        if (zar < 3) return null;

        var kayma = rastgele.Next(-3, 5); // Tolerans içinde kalır.
        var giris = vardiya.BaslangicZamani(gun).AddMinutes(kayma);
        var cikis = vardiya.BitisZamani(gun).AddMinutes(kayma);
        var mola = vardiya.MolaDakika;
        string mazeret = "", konumDisi = "";
        switch (zar)
        {
            case < 14:
                giris = giris.AddMinutes(rastgele.Next(10, 46));
                mazeret = new[] { "", "Trafik", "Servis gecikti", "Çocuğu okula bıraktım" }[rastgele.Next(4)];
                break;
            case < 18: cikis = cikis.AddMinutes(-rastgele.Next(15, 61)); break;
            case < 28: cikis = cikis.AddMinutes(rastgele.Next(2, 9) * 15); break;
            case < 33: mola += 15; break;
            case < 36: konumDisi = new[] { "Müşteri ziyareti", "Saha çalışması" }[rastgele.Next(2)]; break;
        }
        if (giris > simdi) return null;

        // Eski konum dışı kayıtlar onaylanmış, son bir haftadakiler yönetici onayı bekliyor.
        var durum = konumDisi != "" && gun > simdi.Date.AddDays(-7) ? OnayDurumu.Bekliyor : OnayDurumu.Onaylandi;
        var kayit = new GirisCikis(p, giris, cikis <= simdi ? cikis : null, cikis <= simdi ? mola : 0, durum: durum)
        {
            Sube = p.Sube, Mazeret = mazeret, KonumDisiNedeni = konumDisi,
            Yontem = new[] { IslemYontemi.SubeQr, IslemYontemi.KisiselQr, IslemYontemi.KonumSecimi }[rastgele.Next(3)]
        };
        if (durum == OnayDurumu.Bekliyor) kayit.SupheEkle($"Konum dışı işlem: {konumDisi}");
        return kayit;
    }

    private static void MesaileriEkle(Depolar depolar, DateTime simdi)
    {
        var eskiler = depolar.Mesailer.HepsiniGetir().Select(m => m.Id).ToHashSet();
        var servis = new MesaiServisi(depolar);
        servis.PuantajdanAktar(simdi.Date.AddDays(-GecmisGun), simdi.Date.AddDays(-1), simdi);
        var sonuclanacak = depolar.Mesailer.HepsiniGetir().Where(m => !eskiler.Contains(m.Id) && m.Gun < simdi.Date.AddDays(-10)).ToList();
        for (var i = 0; i < sonuclanacak.Count; i++)
            if (i % 8 == 7) servis.Reddet(sonuclanacak[i]);
            else servis.Onayla(sonuclanacak[i]);
    }

    private static void BildirimleriEkle(Depolar depolar, DateTime simdi)
    {
        var varOlanlar = depolar.Bildirimler.HepsiniGetir();
        if (varOlanlar.All(b => b.Tur != BildirimTuru.Duyuru))
            foreach (var p in depolar.Personeller.HepsiniGetir())
            {
                depolar.Bildirimler.Ekle(new Bildirim
                {
                    Alici = p, Tur = BildirimTuru.Duyuru, Zaman = simdi.AddDays(-9), Okundu = true,
                    Baslik = "Yangın tatbikatı", Metin = "Cuma 14.00'te tatbikat yapılacak. Toplanma alanı: otopark."
                });
                depolar.Bildirimler.Ekle(new Bildirim
                {
                    Alici = p, Tur = BildirimTuru.Duyuru, Zaman = simdi.AddHours(-5),
                    Baslik = "Yıl sonu izin planı", Metin = "Yıl sonu izin taleplerinizi bu ay içinde girin."
                });
            }

        if (varOlanlar.Any(b => b.Tur == BildirimTuru.Suphe)) return;
        foreach (var k in depolar.GirisCikislar.HepsiniGetir().Where(k => k.Suphe != "").OrderBy(k => k.Giris))
            depolar.Bildirimler.Ekle(new Bildirim
            {
                Tur = BildirimTuru.Suphe, Zaman = k.Giris, Baslik = $"Şüpheli işlem: {k.Personel.AdSoyad}", Metin = k.Suphe,
                Kaynak = BildirimKaynagi.GirisCikis, KaynakId = k.Id
            });
    }

    private static void CihazlariEkle(Depolar depolar)
    {
        var cihazlilar = depolar.Cihazlar.HepsiniGetir().Select(c => c.Personel.Id).ToHashSet();
        var sira = 0;
        // Ayşe'ye eklenmez: kullanıcının kendi bilgisayarı ilk cihaz olarak onaylanabilsin.
        foreach (var p in depolar.Personeller.HepsiniGetir().Where(p => p.AdSoyad != Kisiler[0].AdSoyad).Take(8))
        {
            sira++;
            if (cihazlilar.Contains(p.Id)) continue;
            depolar.Cihazlar.Ekle(new Cihaz(p, $"ornek-{p.Id}", $"ORNEK-PC-{sira:00}",
                sira % 4 == 0 ? OnayDurumu.Bekliyor : OnayDurumu.Onaylandi));
        }
    }

    private static void Tamamla<T>(IDepo<T> depo, Func<T, string> ad, IEnumerable<T> ornekler) where T : Varlik
    {
        var varOlanlar = depo.HepsiniGetir().Select(ad).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
        foreach (var ornek in ornekler)
            if (varOlanlar.Add(ad(ornek))) depo.Ekle(ornek);
    }
}

/// <summary>
/// Örnek belgelerin dosya içeriğini üretir. Çekirdek katman PDF çizemediği için arayüz katmanı (DevExpress) uygular.
/// Üretilen her belge "ÖRNEKTİR" damgası taşımalıdır.
/// </summary>
public interface IOrnekBelgeUretici
{
    /// <param name="tarih">Belgenin düzenlendiği gün.</param>
    byte[] Uret(BelgeTuru tur, Ozluk ozluk, DateTime tarih);
}
