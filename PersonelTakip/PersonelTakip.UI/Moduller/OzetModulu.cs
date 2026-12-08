using DevExpress.XtraCharts;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>Açılış ekranı: sayılar, grafikler ve son hareketler.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class OzetModulu : ModulTabani
{
    private readonly SayiKarti[] _sayilar =
    [
        new("Toplam Personel", Simgeler.Kisiler, Tema.Yesil), new("Şu An İçeride", Simgeler.Giris, Tema.Mavi),
        new("Bugün İzinli", Simgeler.Ucak, Tema.Turuncu), new("Bekleyen İzin", Simgeler.Saat, Tema.Mor)
    ];
    private readonly ChartControl _departman = Grafik.Olustur(ViewType.Doughnut, "Personel");
    private readonly ChartControl _hafta = Grafik.Olustur(ViewType.Line, "Zamanında", "Geç", "İzinli");
    private readonly HareketKarti _hareketler = new() { Dock = DockStyle.Right, Width = 320 };
    private readonly Dugme _ornekVeri;
    private readonly Dictionary<string, DateTime> _haftaGunleri = [];
    private bool _baglandi;

    public override string Baslik => "Özet Paneli";

    public override string Simge => Simgeler.Ev;

    private readonly bool _ornekVeriYukler;

    /// <param name="ornekVeriYukler">"Örnek Veriyi Tamamla" yalnızca yöneticide görünür (tanımlara yazar).</param>
    public OzetModulu(Depolar depolar, bool ornekVeriYukler = true) : base(depolar)
    {
        _ornekVeriYukler = ornekVeriYukler;
        _departman.Series[0].LegendTextPattern = "{A}: {V}";
        _departman.Series[0].LabelsVisibility = DevExpress.Utils.DefaultBoolean.False;
        var halka = (DoughnutSeriesView)_departman.Series[0].View;
        halka.HoleRadiusPercent = 68;
        halka.TotalLabel.Visible = true;
        halka.TotalLabel.TextPattern = "{TV}";

        var sayilar = Grafik.Izgara(_sayilar.Length, 1);
        sayilar.Dock = DockStyle.Top;
        sayilar.Height = 116;
        foreach (var kart in _sayilar)
        {
            kart.Dock = DockStyle.Fill;
            kart.Margin = Padding.Empty;
            sayilar.Controls.Add(kart);
        }
        var grafikler = Grafik.Izgara(1, 2);
        grafikler.Controls.Add(Grafik.Kartta("Departmana Göre Personel", _departman));
        grafikler.Controls.Add(Grafik.Kartta("Son 7 Gün", _hafta));

        _ornekVeri = DugmeYap("Örnek Veriyi Tamamla", () => Calistir(() => OrnekVeri.Yukle(Depolar, uretici: new OrnekBelgeler())), DugmeTuru.Ana);
        Kontrol(_ornekVeri);

        Govde.Controls.Add(grafikler);
        Govde.Controls.Add(_hareketler);
        Govde.Controls.Add(sayilar);
    }

    /// <summary>
    /// Kartlar, grafikler ve son hareketler ayrıntı ekranına götürür. Kullanıcının göremediği ekrana bağlantı kurulmaz;
    /// bu yüzden ekran bulucu bağlandıktan sonra, ilk yenilemede kurulur.
    /// </summary>
    private void Bagla()
    {
        var gun = PuantajDetayi(DateTime.Today);
        if (Gidilebilir<PersonelModulu>())
        {
            _sayilar[0].Tiklaninca("Personel listesini aç", () => Git<PersonelModulu>());
            Grafik.Tiklaninca(_departman, "Tıklayın: departmanın personeli",
                (departman, _) => Git<PersonelModulu>(m => { m.Suz("Departman", departman); }));
            _hareketler.Tiklandi = p => KaydaGit(p);
        }
        if (Gidilebilir<PuantajDetayModulu>())
        {
            _sayilar[1].Tiklaninca("Bugün içeride olanları aç", () => gun(GunDurumu.Iceride));
            _sayilar[2].Tiklaninca("Bugün izinli olanları aç", () => gun(GunDurumu.Izinli));
            Grafik.Tiklaninca(_hafta, "Tıklayın: o günün puantajı", (arguman, seri) =>
            {
                if (!_haftaGunleri.TryGetValue(arguman, out var tarih)) return;
                PuantajDetayi(tarih)(seri == "İzinli" ? GunDurumu.Izinli : null);
            });
        }
        if (Gidilebilir<IzinModulu>())
            _sayilar[3].Tiklaninca("Onay bekleyen izinleri aç", () => Git<IzinModulu>(m => { m.SekmeSec("Bekleyenler"); }));

        Action<GunDurumu?> PuantajDetayi(DateTime tarih) => durum => Git<PuantajDetayModulu>(m =>
        {
            m.Donem(0, tarih);
            if (durum is { } d) m.Suz("Durum", d.Metin());
        });
    }

    public override void Yenile()
    {
        if (!_baglandi && EkranBul is not null)
        {
            _baglandi = true;
            Bagla();
        }
        var personeller = Depolar.Personeller.HepsiniGetir();
        var izinler = Depolar.Izinler.HepsiniGetir();
        var kayitlar = Depolar.GirisCikislar.HepsiniGetir();
        var gunler = new PuantajHesabi(Depolar).Hesapla(DateTime.Today.AddDays(-6), DateTime.Today, DateTime.Now);

        _sayilar[0].Goster(personeller.Count, $"{Depolar.Departmanlar.HepsiniGetir().Count} departman");
        _sayilar[1].Goster(kayitlar.Count(k => k.Cikis is null), $"{gunler.Count(g => g.Gun == DateTime.Today && g.GecDakika > 0)} kişi geç geldi");
        _sayilar[2].Goster(izinler.Count(i => i.Durum == OnayDurumu.Onaylandi && i.Baslangic <= DateTime.Today && DateTime.Today <= i.Bitis), "Onaylı izinler");
        _sayilar[3].Goster(izinler.Count(i => i.Durum == OnayDurumu.Bekliyor), "Onay bekliyor");

        Grafik.Doldur(_departman, 0, personeller.GroupBy(p => p.Departman?.Ad ?? "Departmansız").Select(g => (g.Key, (double)g.Count())));
        Func<PuantajGunu, bool>[] olcutler =
        [
            g => g.Durum is GunDurumu.Calisti or GunDurumu.Iceride && g.GecDakika == 0, g => g.GecDakika > 0, g => g.Durum == GunDurumu.Izinli
        ];
        _haftaGunleri.Clear();
        foreach (var gun in Enumerable.Range(0, 7).Select(n => DateTime.Today.AddDays(n - 6))) _haftaGunleri[$"{gun:ddd d}"] = gun;
        for (var i = 0; i < olcutler.Length; i++)
            Grafik.Doldur(_hafta, i, _haftaGunleri.Select(h => (h.Key, (double)gunler.Count(g => g.Gun == h.Value && olcutler[i](g)))));

        _hareketler.Goster(kayitlar);
        _ornekVeri.Visible = _ornekVeri.Parent!.Visible = _ornekVeriYukler && OrnekVeri.Yuklenebilir(Depolar);
    }

    /// <summary>Son giriş ve çıkışlar. Sığdığı kadarını gösterir.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    private sealed class HareketKarti() : Kart("Son Hareketler")
    {
        private static readonly Font AdFontu = Tema.Font(9F, FontStyle.Bold);
        private static readonly Font AltFont = Tema.Font(8.5F);
        private List<(Personel Kisi, string Islem, DateTime Zaman)> _liste = [];

        /// <summary>Verilirse satırlar tıklanır: kişinin personel kaydı açılır.</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Action<Personel>? Tiklandi { get; set; }

        private int Satir(Point yer) => yer.Y < 50 || (yer.Y - 50) / 48 >= _liste.Count || 100 + (yer.Y - 50) / 48 * 48 >= Height ? -1 : (yer.Y - 50) / 48;

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = Tiklandi is not null && Satir(e.Location) >= 0 ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left && Tiklandi is not null && Satir(e.Location) is var i and >= 0) Tiklandi(_liste[i].Kisi);
        }

        public void Goster(List<GirisCikis> kayitlar)
        {
            _liste = kayitlar.SelectMany(k => k.Cikis is { } c
                    ? new[] { (k.Personel, "Giriş", k.Giris), (k.Personel, "Çıkış", c) }
                    : [(k.Personel, "Giriş", k.Giris)])
                .OrderByDescending(h => h.Item3).Take(20).ToList();
            AccessibleDescription = string.Join("; ", _liste.Select(h => $"{h.Kisi.AdSoyad} {h.Islem} {h.Zaman:dd.MM HH:mm}"));
            Invalidate();
        }

        protected override void Icerik(Graphics g)
        {
            if (_liste.Count == 0) Cizim.Yazi(g, "Henüz giriş-çıkış yok", AltFont, ClientRectangle, Tema.SolukYazi);
            for (var i = 0; i < _liste.Count && 100 + i * 48 < Height; i++)
            {
                var (kisi, islem, zaman) = _liste[i];
                var ad = kisi.AdSoyad;
                var y = 50 + i * 48;
                Cizim.Avatar(g, ad, new Rectangle(22, y + 4, 34, 34));
                Cizim.Yazi(g, ad, AdFontu, new Rectangle(66, y + 4, Width - 190, 18), Tema.Yazi, Cizim.Sol);
                Cizim.Yazi(g, islem, AltFont, new Rectangle(66, y + 22, Width - 190, 16), islem == "Giriş" ? Tema.Yesil : Tema.Kirmizi, Cizim.Sol);
                Cizim.Yazi(g, zaman.ToString("dd.MM HH:mm"), AltFont, new Rectangle(Width - 112, y, 88, 42), Tema.SolukYazi,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
    }
}
