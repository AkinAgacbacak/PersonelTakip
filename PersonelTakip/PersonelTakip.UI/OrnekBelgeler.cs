using System.IO;
using DevExpress.Drawing;
using DevExpress.XtraPrinting;
using DevExpress.XtraPrinting.Drawing;
using DevExpress.XtraReports.UI;
using PersonelTakip.Core;

namespace PersonelTakip.UI;

/// <summary>
/// Örnek veri için gerçeğe yakın belgeler (PDF). Düzenler internetteki örneklerden alındı: belirsiz süreli iş sözleşmesi
/// (4857 sayılı İş Kanunu), EK-2 İşe Giriş / Periyodik Muayene Formu (İSG Hizmetleri Yönetmeliği), lisans diploması ve
/// nüfus kayıt örneği. Kişi, kurum ve numaralar uydurmadır; her sayfada büyük "ÖRNEKTİR" damgası vardır.
/// </summary>
public class OrnekBelgeler : IOrnekBelgeUretici
{
    public const string Isveren = "Örnek Teknoloji ve Danışmanlık A.Ş.";
    private const string IsverenAdresi = "Örnek Mah. Deneme Cad. No: 1, Çankaya / Ankara";
    private const string SgkSicil = "2 6201 01 01 1234567 006 01-00 000";

    public byte[] Uret(BelgeTuru tur, Ozluk ozluk, DateTime tarih)
    {
        using var rapor = new Taslak(tur == BelgeTuru.Diploma);
        switch (tur)
        {
            case BelgeTuru.Sozlesme: Sozlesme(rapor, ozluk, tarih); break;
            case BelgeTuru.SaglikRaporu: Muayene(rapor, ozluk, tarih); break;
            case BelgeTuru.Diploma: Diploma(rapor, ozluk, tarih); break;
            case BelgeTuru.Kimlik: NufusKaydi(rapor, ozluk, tarih); break;
            default: rapor.Baslik("BELGE"); rapor.Paragraf(ozluk.AdSoyad); break;
        }
        rapor.Bitir();
        using var akis = new MemoryStream();
        rapor.ExportToPdf(akis);
        return akis.ToArray();
    }

    private static void Sozlesme(Taslak r, Ozluk o, DateTime tarih)
    {
        var p = o.Personel;
        var (ucret, birim) = p.Tur switch
        {
            PersonelTuru.Saatlik => ($"saatlik brüt {p.BirimUcret:n2} TL", "saat"),
            PersonelTuru.Stajyer => ($"günlük brüt {p.BirimUcret:n2} TL", "gün"),
            _ => ($"aylık brüt {p.BirimUcret:n2} TL", "ay")
        };
        r.Baslik("BELİRSİZ SÜRELİ İŞ SÖZLEŞMESİ");
        r.AltBaslik("1. TARAFLAR");
        r.Tablo([
            ("İşveren", Isveren), ("İşveren adresi", IsverenAdresi), ("SGK işyeri sicil no", SgkSicil),
            ("İşçi", p.AdSoyad), ("T.C. kimlik no", o.TcKimlikNo), ("Doğum tarihi", $"{o.DogumTarihi:dd.MM.yyyy}"),
            ("Adres", o.Adres), ("Telefon", o.Telefon)
        ]);
        r.Madde("2. SÖZLEŞMENİN KONUSU VE SÜRESİ",
            $"İşçi, {p.IseGirisTarihi:dd.MM.yyyy} tarihinden başlayarak işverenin {p.Sube?.Ad ?? "merkez"} işyerinde, "
            + $"{p.Departman?.Ad ?? "ilgili"} departmanında görevlendirilmiştir. Sözleşme, 4857 sayılı İş Kanunu'nun 11. maddesi "
            + "uyarınca belirsiz süreli olarak kurulmuştur. İşveren, işçinin onayını almak kaydıyla, unvan ve ücretinde değişiklik "
            + "yapmadan işçiyi aynı il sınırları içindeki başka bir işyerinde görevlendirebilir.");
        r.Madde("3. DENEME SÜRESİ",
            "İş Kanunu'nun 15. maddesi uyarınca iki aylık deneme süresi kararlaştırılmıştır. Bu süre içinde taraflar sözleşmeyi "
            + "bildirim süresine gerek olmaksızın ve tazminatsız feshedebilir. İşçinin deneme süresinde çalıştığı günlerin ücreti ve "
            + "diğer hakları saklıdır.");
        r.Madde("4. ÇALIŞMA SÜRESİ",
            "Haftalık çalışma süresi 45 saattir (İş Kanunu m. 63). Günlük çalışma saatleri, işverenin belirlediği vardiya planına "
            + "göre uygulanır. Ara dinlenmeleri İş Kanunu'nun 68. maddesine göre verilir ve çalışma süresinden sayılmaz. "
            + "İşçinin giriş ve çıkışları işyerindeki personel devam kontrol sistemine (PDKS) kaydedilir.");
        r.Madde("5. ÜCRET",
            $"İşçiye {ucret} ücret ödenir. Ücret, yasal kesintiler yapıldıktan sonra her {birim} sonunda, en geç ayın son iş "
            + "günü işçinin bildirdiği banka hesabına yatırılır (İş Kanunu m. 32). Ücret pusulası işçiye her ödemede verilir.");
        r.Madde("6. FAZLA ÇALIŞMA",
            "Haftalık 45 saati aşan çalışmalar fazla çalışmadır; her saati normal saat ücretinin yüzde elli fazlasıyla ödenir "
            + "(İş Kanunu m. 41). İşçinin yazılı onayı yıl başında alınır; fazla çalışma yılda 270 saati geçemez.");
        r.Madde("7. YILLIK ÜCRETLİ İZİN VE TATİLLER",
            "İşçi, İş Kanunu'nun 53. maddesindeki sürelerle yıllık ücretli izin hakkına sahiptir. Ulusal bayram ve genel tatil "
            + "günlerinde çalışılırsa, çalışılan her gün için ayrıca bir günlük ücret ödenir (İş Kanunu m. 47).");
        r.Madde("8. İŞÇİNİN YÜKÜMLÜLÜKLERİ",
            "İşçi, işyeri kurallarına ve iş sağlığı ve güvenliği talimatlarına uyar; işverenin ticari sırlarını görev süresince ve "
            + "sonrasında saklar. Kendisine zimmetle teslim edilen demirbaşları özenle kullanır ve istendiğinde iade eder.");
        r.Madde("9. SÖZLEŞMENİN SONA ERMESİ",
            "Taraflar, İş Kanunu'nun 17. maddesindeki bildirim sürelerine uyarak sözleşmeyi feshedebilir (hizmet süresine göre "
            + "2, 4, 6 veya 8 hafta). Haklı nedenle derhal fesih hakkı İş Kanunu'nun 24 ve 25. maddelerine göre saklıdır.");
        r.Madde("10. KİŞİSEL VERİLER",
            "İşçinin kişisel verileri 6698 sayılı Kişisel Verilerin Korunması Kanunu'na uygun olarak, yalnızca iş ilişkisinin "
            + "yürütülmesi ve yasal yükümlülükler amacıyla işlenir. İşçiye ayrıca aydınlatma metni verilmiştir.");
        r.Madde("11. UYUŞMAZLIKLAR",
            "Bu sözleşmede hüküm bulunmayan hâllerde 4857 sayılı İş Kanunu ve ilgili mevzuat uygulanır. Uyuşmazlıklarda dava "
            + "açılmadan önce arabulucuya başvurulur (7036 sayılı İş Mahkemeleri Kanunu m. 3); işyerinin bulunduğu yer iş "
            + "mahkemeleri yetkilidir.");
        r.Paragraf($"İşbu sözleşme 11 maddeden ibaret olup {tarih:dd.MM.yyyy} tarihinde iki nüsha olarak düzenlenmiş ve taraflarca "
            + "okunarak imza altına alınmıştır.");
        r.Imzalar(("İŞVEREN", $"{Isveren}\r\nYetkili: Örnek Yönetici"), ("İŞÇİ", p.AdSoyad));
    }

    private static void Muayene(Taslak r, Ozluk o, DateTime tarih)
    {
        var p = o.Personel;
        var iseGiris = Math.Abs((tarih - p.IseGirisTarihi).TotalDays) < 30;
        var rastgele = new Random(Tohum(o));
        r.Sag("EK-2");
        r.Baslik("İŞE GİRİŞ / PERİYODİK MUAYENE FORMU");
        r.AltBaslik("İŞYERİNİN");
        r.Tablo([("Unvanı", Isveren), ("SGK sicil no", SgkSicil), ("Adresi", IsverenAdresi),
            ("Tel ve faks", "0312 000 00 00"), ("E-posta", "isg@example.com")]);
        r.AltBaslik("ÇALIŞANIN");
        r.Tablo([("Adı soyadı", p.AdSoyad), ("T.C. kimlik no", o.TcKimlikNo), ("Doğum tarihi", $"{o.DogumTarihi:dd.MM.yyyy}"),
            ("Görevi / bölümü", $"{p.Tur.Metin()} · {p.Departman?.Ad ?? "-"}"), ("İşe giriş tarihi", $"{p.IseGirisTarihi:dd.MM.yyyy}"),
            ("Adres / telefon", $"{o.Adres} · {o.Telefon}")]);
        r.Paragraf($"Muayene türü:   {(iseGiris ? "[X]" : "[  ]")} İşe giriş      {(iseGiris ? "[  ]" : "[X]")} Periyodik      "
            + $"Muayene tarihi: {tarih:dd.MM.yyyy}");
        r.AltBaslik("ÖZ GEÇMİŞ VE SOY GEÇMİŞ");
        r.Tablo([("Kronik hastalık", "Yok"), ("Sürekli kullanılan ilaç", "Yok"), ("Geçirilmiş ameliyat / kaza", "Yok"),
            ("Sigara / alkol", rastgele.Next(3) == 0 ? "Sigara: günde 10 adet" : "Kullanmıyor"),
            ("Aile öyküsü", rastgele.Next(2) == 0 ? "Annede hipertansiyon" : "Özellik yok")]);
        r.AltBaslik("FİZİK MUAYENE");
        r.Tablo([("Tansiyon", $"{110 + rastgele.Next(25)}/{70 + rastgele.Next(15)} mmHg"), ("Nabız", $"{62 + rastgele.Next(20)} /dk"),
            ("Boy / kilo", $"{160 + rastgele.Next(30)} cm / {55 + rastgele.Next(40)} kg"), ("Görme", "Sağ 10/10, sol 10/10"),
            ("İşitme", "Normal"), ("Solunum ve dolaşım sistemi", "Doğal"), ("Kas-iskelet sistemi", "Doğal")]);
        r.AltBaslik("LABORATUVAR VE TETKİKLER");
        r.Tablo([("Hemogram", "Normal sınırlarda"), ("Tam idrar tetkiki", "Normal"), ("Akciğer grafisi (PA)", "Doğal"),
            ("Odyometri", p.Departman?.Ad is "Üretim" or "Depo" ? "Bilateral normal" : "Gerek görülmedi"),
            ("Solunum fonksiyon testi", p.Departman?.Ad is "Üretim" ? "Normal" : "Gerek görülmedi")]);
        r.AltBaslik("KANAAT VE SONUÇ");
        r.Paragraf($"Yapılan muayene ve tetkikler sonucunda {p.AdSoyad}, {p.Departman?.Ad ?? "mevcut"} bölümündeki işinde "
            + $"çalışmaya ELVERİŞLİDİR. Bir sonraki periyodik muayene tarihi: {tarih.AddYears(1):dd.MM.yyyy}.");
        r.Paragraf("İşe giriş / periyodik muayene olmayı kabul ettiğimi ve muayene sırasında verdiğim bilgilerin doğru ve eksiksiz "
            + "olduğunu beyan ederim.");
        r.Imzalar(("ÇALIŞANIN", $"{p.AdSoyad}\r\nİmza"), ("İŞYERİ HEKİMİ", "Dr. Örnek Hekim\r\nDiploma tescil no: 000000\r\nİmza / kaşe"));
    }

    private static void Diploma(Taslak r, Ozluk o, DateTime tarih)
    {
        var p = o.Personel;
        var bolum = p.Departman?.Ad switch
        {
            "Yazılım" => "Bilgisayar Mühendisliği", "Muhasebe" => "İşletme", "İnsan Kaynakları" => "Çalışma Ekonomisi ve Endüstri İlişkileri",
            "Satış" => "Uluslararası Ticaret ve Pazarlama", "Üretim" => "Makine Mühendisliği", "Depo" => "Lojistik Yönetimi",
            _ => "İktisat"
        };
        r.Bosluk(30);
        r.Baslik("T.C.\r\nÖRNEK ÜNİVERSİTESİ", 20);
        r.Ortali($"{(bolum.Contains("Mühendisliği") ? "Mühendislik Fakültesi" : "İktisadi ve İdari Bilimler Fakültesi")}", 13);
        r.Bosluk(20);
        r.Baslik("DİPLOMA", 30);
        r.Bosluk(10);
        r.Ortali($"{o.DogumTarihi:dd.MM.yyyy} doğumlu, T.C. kimlik numarası {o.TcKimlikNo} olan", 12);
        r.Baslik(p.AdSoyad.ToUpper(new System.Globalization.CultureInfo("tr-TR")), 22);
        r.Ortali($"{bolum} Bölümü'nden {tarih:dd.MM.yyyy} tarihinde mezun olarak", 12);
        r.Ortali("bu LİSANS diplomasını almaya hak kazanmıştır.", 12);
        r.Bosluk(30);
        r.Imzalar(("DEKAN", "Prof. Dr. Örnek Dekan"), ("REKTÖR", "Prof. Dr. Örnek Rektör"));
        r.Ortali($"Diploma no: {tarih.Year}-{Math.Abs(Tohum(o)) % 100000:00000}", 9);
    }

    private static void NufusKaydi(Taslak r, Ozluk o, DateTime tarih)
    {
        var p = o.Personel;
        var rastgele = new Random(Tohum(o));
        string[] babalar = ["Mehmet", "Ali", "Hasan", "Mustafa", "İbrahim", "Osman"];
        string[] analar = ["Ayşe", "Fatma", "Emine", "Hatice", "Zeynep", "Elif"];
        r.Baslik("NÜFUS KAYIT ÖRNEĞİ");
        r.Ortali("(Örnek veri; resmî geçerliliği yoktur)", 9);
        r.Tablo([("İl / ilçe", "Ankara / Çankaya"), ("Mahalle / köy", "Örnek Mahallesi"),
            ("Cilt no / hane no", $"{rastgele.Next(10, 99)} / {rastgele.Next(100, 999)}"), ("Belge tarihi", $"{tarih:dd.MM.yyyy}")]);
        r.AltBaslik("KİŞİ BİLGİLERİ");
        r.Tablo([("T.C. kimlik no", o.TcKimlikNo), ("Adı", p.Ad), ("Soyadı", p.Soyad),
            ("Baba adı", babalar[rastgele.Next(babalar.Length)]), ("Ana adı", analar[rastgele.Next(analar.Length)]),
            ("Doğum yeri ve tarihi", $"Ankara {o.DogumTarihi:dd.MM.yyyy}"), ("Medeni hâli", rastgele.Next(2) == 0 ? "Evli" : "Bekâr"),
            ("Durumu", "Sağ"), ("Sıra no", $"{rastgele.Next(1, 12)}")]);
        r.Paragraf("Yukarıdaki bilgiler örnek veri olarak üretilmiştir. Gerçek belge e-Devlet üzerinden veya nüfus müdürlüğünden alınır.");
    }

    /// <summary>Aynı kişiye her seferinde aynı uydurma değerler (string.GetHashCode her çalıştırmada değişir).</summary>
    private static int Tohum(Ozluk o) => long.TryParse(o.TcKimlikNo, out var n) ? (int)(n % 1_000_003) : o.AdSoyad.Length;

    /// <summary>A4 sayfaya yukarıdan aşağı yazan, damgalı rapor.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    private sealed class Taslak : XtraReport
    {
        private static readonly DXFont Yazi = new("Segoe UI", 9.5F);
        private static readonly DXFont Kalin = new("Segoe UI", 9.5F, DXFontStyle.Bold);
        private readonly DetailBand _govde = new() { HeightF = 0 };
        private readonly float _en;
        private float _y;

        public Taslak(bool yatay)
        {
            PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4;
            Landscape = yatay;
            Margins = new DXMargins(60, 60, 50, 50);
            _en = (yatay ? 1169 : 827) - 120;
            Bands.Add(_govde);
            var damga = new XRWatermark
            {
                Text = "ÖRNEKTİR", Font = new DXFont("Segoe UI", 110, DXFontStyle.Bold), ForeColor = Color.Red,
                TextDirection = DirectionMode.ForwardDiagonal, TextTransparency = 170, ShowBehind = false
            };
            Watermarks.Add(damga);
            DrawWatermark = true;
            WatermarkId = damga.Id;
        }

        public void Baslik(string metin, float punto = 15) =>
            Etiket(metin, new DXFont("Segoe UI", punto, DXFontStyle.Bold), TextAlignment.MiddleCenter, punto * 2.2F * (metin.Count(c => c == '\n') + 1));

        public void AltBaslik(string metin) { _y += 6; Etiket(metin, Kalin, TextAlignment.MiddleLeft, 20); }

        public void Ortali(string metin, float punto) => Etiket(metin, new DXFont("Segoe UI", punto), TextAlignment.MiddleCenter, punto * 2.2F);

        public void Sag(string metin) => Etiket(metin, Kalin, TextAlignment.MiddleRight, 18);

        public void Paragraf(string metin) { Etiket(metin, Yazi, TextAlignment.TopJustify, Yukseklik(metin)); _y += 4; }

        public void Madde(string baslik, string metin) { AltBaslik(baslik); Paragraf(metin); }

        public void Bosluk(float y) => _y += y;

        public void Tablo((string Etiket, string Deger)[] satirlar)
        {
            var tablo = new XRTable { BoundsF = new RectangleF(0, _y, _en, 0), Borders = BorderSide.All, BorderColor = Color.Gray };
            tablo.BeginInit();
            foreach (var (etiket, deger) in satirlar)
            {
                var satir = new XRTableRow { HeightF = 20 };
                satir.Cells.Add(new XRTableCell { Text = etiket, Font = Kalin, WidthF = 190, Padding = new PaddingInfo(5, 5, 2, 2), BackColor = Color.FromArgb(242, 242, 242) });
                satir.Cells.Add(new XRTableCell { Text = deger, Font = Yazi, WidthF = _en - 190, Padding = new PaddingInfo(5, 5, 2, 2) });
                tablo.Rows.Add(satir);
            }
            tablo.EndInit();
            tablo.HeightF = 20 * satirlar.Length;
            _govde.Controls.Add(tablo);
            _y += tablo.HeightF + 6;
        }

        public void Imzalar((string Baslik, string Ad) sol, (string Baslik, string Ad) sag)
        {
            _y += 24;
            foreach (var ((baslik, ad), x) in new[] { (sol, 0F), (sag, _en - 260) })
                _govde.Controls.Add(new XRLabel
                {
                    Text = $"{baslik}\r\n{ad}\r\n\r\n......................................", Multiline = true, Font = Yazi,
                    BoundsF = new RectangleF(x, _y, 260, 90), TextAlignment = TextAlignment.TopCenter
                });
            _y += 96;
        }

        public void Bitir()
        {
            if (Landscape) // diploma çerçevesi
                _govde.Controls.Add(new XRPanel
                {
                    BoundsF = new RectangleF(0, 0, _en, _y + 10), Borders = BorderSide.All, BorderWidth = 4,
                    BorderColor = Color.FromArgb(140, 110, 40)
                });
            _govde.HeightF = _y + 10;
        }

        private void Etiket(string metin, DXFont font, TextAlignment hiza, float yukseklik)
        {
            _govde.Controls.Add(new XRLabel
            {
                Text = metin, Font = font, BoundsF = new RectangleF(0, _y, _en, yukseklik), TextAlignment = hiza,
                WordWrap = true, Multiline = true, CanGrow = true
            });
            _y += yukseklik;
        }

        /// <summary>Kabaca: satır başına ~125 karakter (A4 dikey, 9,5 punto).</summary>
        private float Yukseklik(string metin) => 16F * (int)Math.Ceiling(metin.Length / (_en / 5.4F)) + 4;
    }
}
