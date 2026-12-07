using PersonelTakip.Core;

namespace PersonelTakip.Tests;

public class TatilTestleri
{
    private static readonly DateTime Cumhuriyet = new(2026, 10, 29); // Perşembe
    private static readonly DateTime Arife = new(2026, 10, 28); // Çarşamba, 13.00'ten sonra tatil

    private readonly Depolar _d = BellekDeposu.Depolar();

    private Personel Kisi(double bas = 9, double bit = 18)
    {
        var p = new TamZamanliPersonel { Ad = "A", Soyad = "Test", BirimUcret = 22500, IseGirisTarihi = new(2020, 1, 1) };
        _d.Personeller.Ekle(p);
        var v = new Vardiya { Ad = "V" + bas, Baslangic = TimeSpan.FromHours(bas), Bitis = TimeSpan.FromHours(bit) };
        _d.Vardiyalar.Ekle(v);
        _d.Atamalar.Ekle(new VardiyaAtama(p, v, new(2026, 1, 1)));
        return p;
    }

    private PuantajGunu Gun(DateTime gun) => new PuantajHesabi(_d).Hesapla(gun, gun, gun.AddDays(3)).Single();

    [Fact]
    public void Yil_tablosu_sabit_ve_dini_bayramlari_icerir()
    {
        var tatiller = ResmiTatiller.Yil(2026);
        Assert.Equal(17, tatiller.Count); // 8 sabit gün + Ramazan (arife + 3) + Kurban (arife + 4)
        Assert.Contains(tatiller, t => t.Gun == new DateTime(2026, 3, 19) && t.YarimGun);
        Assert.Contains(tatiller, t => t.Gun == new DateTime(2026, 5, 30) && t.Ad == "Kurban Bayramı 4. gün");
        Assert.True(ResmiTatiller.TamGun(Cumhuriyet));
        Assert.False(ResmiTatiller.TamGun(Arife));
        // Tablo dışındaki yılda yalnızca sabit tatiller döner.
        Assert.Equal(8, ResmiTatiller.Yil(2040).Count);
    }

    [Fact]
    public void Ayni_gune_dusen_tatillerden_tam_gun_olan_gecerlidir()
    {
        // 2027'de Kurban Bayramı'nın 4. günü 19 Mayıs'a denk gelir.
        var takvim = new TatilTakvimi([new Tatil { Gun = Arife, Ad = "Köprü", YarimGun = false }]);
        Assert.False(takvim.Bul(Arife)!.YarimGun);
        Assert.Equal(new DateTime(2027, 5, 19), takvim.Aralik(new(2027, 5, 19), new(2027, 5, 19)).Single().Gun);
    }

    [Fact]
    public void Tatilde_gelmeyen_devamsiz_sayilmaz_calisan_fazla_mesai_yazar()
    {
        var p = Kisi();
        var g = Gun(Cumhuriyet);
        Assert.Equal((GunDurumu.Tatil, 0, "Cumhuriyet Bayramı"), (g.Durum, g.PlanlananDakika, g.TatilAdi));

        _d.GirisCikislar.Ekle(new GirisCikis(p, Cumhuriyet.AddHours(10), Cumhuriyet.AddHours(14), 0));
        g = Gun(Cumhuriyet);
        Assert.Equal((GunDurumu.Calisti, 240, 0), (g.Durum, g.FazlaDakika, g.GecDakika));
    }

    [Fact]
    public void Yarim_gunde_plan_saat_13te_biter()
    {
        var p = Kisi();
        Assert.Equal((GunDurumu.Devamsiz, 240), (Gun(Arife).Durum, Gun(Arife).PlanlananDakika));

        _d.GirisCikislar.Ekle(new GirisCikis(p, Arife.AddHours(9), Arife.AddHours(13), 0));
        var g = Gun(Arife);
        Assert.Equal((GunDurumu.Calisti, 0, 0), (g.Durum, g.ErkenDakika, g.FazlaDakika));
    }

    [Fact]
    public void Yarim_gunde_ogleden_sonra_baslayan_vardiya_tatildir()
    {
        Kisi(16, 24);
        Assert.Equal(GunDurumu.Tatil, Gun(Arife).Durum);
    }

    [Fact]
    public void Sirket_tatili_puantaja_yansir_ama_personel_ekleyemez()
    {
        var p = Kisi();
        var pazartesi = new DateTime(2026, 12, 7);
        _d.Tatiller.Ekle(new Tatil { Gun = pazartesi, Ad = "İdari izin" });
        Assert.Equal(GunDurumu.Tatil, Gun(pazartesi).Durum);

        var kendi = _d.Yetkili(new Kullanici("a", Rol.Personel, p));
        Assert.Single(kendi.Tatiller.HepsiniGetir());
        Assert.Throws<IsKuraliException>(() => kendi.Tatiller.Ekle(new Tatil { Gun = pazartesi.AddDays(1), Ad = "Kaçak" }));
    }

    [Fact]
    public void Yillik_izin_resmi_tatili_ve_pazari_saymaz()
    {
        var p = Kisi();
        // 26 Ekim pazartesi - 1 Kasım pazar: 29 Ekim ve pazar düşer, yarım gün arife sayılır.
        Assert.Equal(5, new YillikIzin(p, new(2026, 10, 26), new(2026, 11, 1)).GunSayisi);
        Assert.Equal(7, new RaporluIzin(p, new(2026, 10, 26), new(2026, 11, 1)).GunSayisi);
    }
}
