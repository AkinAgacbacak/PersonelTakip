namespace PersonelTakip.Core;

/// <summary>Bir görevin yapabildiği işler. Roller bunların birleşimidir; ekranlar ve depolar tek tek bunlara bakar.</summary>
[Flags]
public enum Yetki
{
    Yok = 0,
    /// <summary>Kapsamdaki personel listesi, departman özeti.</summary>
    PersonelGor = 1 << 0,
    /// <summary>Kapsama personel ekler, düzenler, giriş hesabı açar.</summary>
    PersonelYaz = 1 << 1,
    /// <summary>Personel kaydını siler. Kayıt geçmişi kaybolduğu için dar tutulur.</summary>
    PersonelSil = 1 << 2,
    /// <summary>TC kimlik no, IBAN, işe giriş evrakı ve belgeler.</summary>
    OzlukGor = 1 << 3,
    OzlukYaz = 1 << 4,
    /// <summary>Kapsamdakilerin izin taleplerini onaylar/reddeder.</summary>
    IzinOnay = 1 << 5,
    /// <summary>Kapsamdakilerin fazla mesai taleplerini onaylar/reddeder.</summary>
    MesaiOnay = 1 << 6,
    /// <summary>Kapsamdakilerin giriş-çıkış, puantaj ve şüpheli kayıtları.</summary>
    PuantajGor = 1 << 7,
    /// <summary>Giriş-çıkış düzeltir, elle kayıt ekler, şüpheyi kaldırır.</summary>
    PuantajYaz = 1 << 8,
    /// <summary>Kapsamdakilere vardiya atar, vardiya geçişi yapar.</summary>
    VardiyaAta = 1 << 9,
    /// <summary>Kapsamdakilere demirbaş zimmetler, iade alır.</summary>
    ZimmetYaz = 1 << 10,
    /// <summary>Kapsamın bordrosu ve maliyeti.</summary>
    BordroGor = 1 << 11,
    /// <summary>Özet paneli ve grafikler.</summary>
    RaporGor = 1 << 12,
    /// <summary>Kapsamdakilere giriş hesabı açar, şifre sıfırlar.</summary>
    HesapYonet = 1 << 13,
    /// <summary>Departman, şube, vardiya, tatil tanımları; cihazlar, entegrasyon ve ayarlar.</summary>
    SistemYonet = 1 << 14,
    Tumu = (1 << 15) - 1
}

/// <summary>Görevin hangi kişilerin verisine ulaştığı.</summary>
public enum Kapsam { Kendisi, Departman, Sube, Tumu }

/// <summary>
/// Görev (ünvan) → yetki ve kapsam tablosu. Her rolün ne yapabildiği tek yerde tanımlıdır; depolar, menü ve düğmeler buradan okur.
/// Kural: kimse kendi talebini onaylayamaz, kimse kendinden yetkili bir hesap açamaz.
/// </summary>
public static class YetkiProfili
{
    private const Yetki Yonetimsel = Yetki.PersonelGor | Yetki.IzinOnay | Yetki.MesaiOnay | Yetki.PuantajGor | Yetki.RaporGor;

    public static Yetki Yetkiler(Rol rol) => rol switch
    {
        Rol.Yonetici => Yetki.Tumu,
        // İK bütün personeli yönetir ama sistem ayarlarına ve yönetici hesaplarına dokunmaz.
        Rol.InsanKaynaklari => Yetki.Tumu & ~Yetki.SistemYonet,
        // Muhasebe ücret ve bordro için okur; onay vermez, kayıt değiştirmez. IBAN için özlüğü görür.
        Rol.Muhasebe => Yetki.PersonelGor | Yetki.OzlukGor | Yetki.PuantajGor | Yetki.BordroGor | Yetki.RaporGor,
        // Şube müdürü kendi şubesinin her şeyini yönetir: personel ekler, izin/mesai onaylar, vardiya ve zimmet verir.
        Rol.SubeYetkilisi => Yonetimsel | Yetki.PersonelYaz | Yetki.PuantajYaz | Yetki.VardiyaAta | Yetki.ZimmetYaz
                             | Yetki.HesapYonet | Yetki.OzlukGor | Yetki.OzlukYaz | Yetki.BordroGor,
        // Departman müdürü kendi ekibinin izin ve mesaisini onaylar, puantajı izler; kayıt açmaz.
        Rol.DepartmanYoneticisi => Yonetimsel | Yetki.VardiyaAta,
        // Vardiya amiri sahadaki giriş-çıkışı düzeltir ve vardiya atar; izin onayı vermez.
        Rol.VardiyaAmiri => Yetki.PersonelGor | Yetki.PuantajGor | Yetki.PuantajYaz | Yetki.VardiyaAta,
        _ => Yetki.Yok
    };

    public static Kapsam Kapsami(Rol rol) => rol switch
    {
        Rol.Yonetici or Rol.InsanKaynaklari or Rol.Muhasebe => Kapsam.Tumu,
        Rol.SubeYetkilisi or Rol.VardiyaAmiri => Kapsam.Sube,
        Rol.DepartmanYoneticisi => Kapsam.Departman,
        _ => Kapsam.Kendisi
    };

    public static bool Var(this Kullanici kullanici, Yetki yetki) => (Yetkiler(kullanici.Rol) & yetki) == yetki;

    public static Kapsam Kapsami(this Kullanici kullanici) => Kapsami(kullanici.Rol);

    /// <summary>
    /// Alıcısı olmayan (sisteme/kuruma giden) bildirimleri görür mü? Bütün personelden sorumlu olanlar (yönetici, İK) görür;
    /// diğerleri yalnızca kendisine yazılanları.
    /// </summary>
    public static bool GenelBildirimAlir(this Kullanici kullanici) => kullanici.Var(Yetki.PersonelYaz) && kullanici.Kapsami() == Kapsam.Tumu;

    /// <summary>Rol seçerken gösterilen kısa açıklama.</summary>
    public static string Aciklama(Rol rol) => rol switch
    {
        Rol.Yonetici => "Her şey: tanımlar, ayarlar, bütün personel ve hesaplar.",
        Rol.InsanKaynaklari => "Bütün personel: kayıt, özlük, izin/mesai onayı, zimmet, bordro, hesaplar. Ayarlar hariç.",
        Rol.Muhasebe => "Bütün personelin ücret, IBAN, puantaj ve bordrosunu görür; değiştirmez.",
        Rol.SubeYetkilisi => "Kendi şubesi: personel ekler, izin/mesai onaylar, giriş-çıkış düzeltir, vardiya ve zimmet verir.",
        Rol.DepartmanYoneticisi => "Kendi departmanı: izin/mesai onaylar, vardiya atar, puantajı ve raporları görür.",
        Rol.VardiyaAmiri => "Kendi şubesi: giriş-çıkış düzeltir, vardiya atar, puantajı görür.",
        _ => "Yalnızca kendi kayıtları: giriş-çıkış, izin ve mesai talebi, bordro, zimmet."
    };

    /// <summary>
    /// Ünvana göre rol önerir (ör. "Şube Müdürü" → şube yetkilisi). Öneri yalnızca başlangıçtır; hesabı açan değiştirebilir.
    /// Sıra önemlidir: "İnsan Kaynakları Müdürü" önce İK'ya, "Muhasebe Şefi" önce muhasebeye düşer.
    /// </summary>
    public static Rol Oner(string unvan, string? departman = null)
    {
        var metin = $"{unvan} {departman}".ToLower(new System.Globalization.CultureInfo("tr-TR"));
        bool Icerir(params string[] sozcukler) => sozcukler.Any(metin.Contains);
        var yonetici = Icerir("müdür", "yönetici", "direktör", "koordinatör");
        if (Icerir("genel müdür")) return Rol.Yonetici;
        if (Icerir("insan kaynak", "ik uzman", "personel uzman", "özlük")) return Rol.InsanKaynaklari;
        if (Icerir("muhasebe", "bordro", "finans", "mali işler")) return Rol.Muhasebe;
        if (Icerir("şube müdür", "şube sorumlu", "mağaza müdür", "bölge müdür")) return Rol.SubeYetkilisi;
        if (Icerir("vardiya amir", "vardiya sorumlu", "ustabaşı", "formen", "şef", "ekip lider", "takım lider")) return Rol.VardiyaAmiri;
        if (yonetici || Icerir("sorumlusu", "müdürü")) return Rol.DepartmanYoneticisi;
        return Rol.Personel;
    }

    /// <summary>
    /// Hesabı açan kişinin verebileceği roller. Kimse kendisiyle aynı ya da daha geniş yetkili rol veremez;
    /// yönetici hesabı yalnızca yöneticinin Kullanıcılar ekranından açılır.
    /// </summary>
    public static IReadOnlyList<Rol> Verebilecegi(Rol olusturan) => olusturan switch
    {
        Rol.Yonetici => [Rol.Personel, Rol.VardiyaAmiri, Rol.DepartmanYoneticisi, Rol.SubeYetkilisi, Rol.Muhasebe, Rol.InsanKaynaklari],
        Rol.InsanKaynaklari => [Rol.Personel, Rol.VardiyaAmiri, Rol.DepartmanYoneticisi, Rol.SubeYetkilisi, Rol.Muhasebe],
        Rol.SubeYetkilisi => [Rol.Personel, Rol.VardiyaAmiri],
        _ => []
    };

    /// <summary>Rolün kapsamı kişide tanımlı olmalı: şube müdürünün şubesi, departman müdürünün departmanı.</summary>
    public static void Denetle(Rol rol, Personel? personel)
    {
        switch (Kapsami(rol))
        {
            case Kapsam.Sube when personel?.Sube is null:
                throw new IsKuraliException($"{RolAdi(rol)} rolü için personelin bir şubesi olmalı.");
            case Kapsam.Departman when personel?.Departman is null:
                throw new IsKuraliException($"{RolAdi(rol)} rolü için personelin bir departmanı olmalı.");
        }
    }

    /// <summary>Çekirdekte kullanılan Türkçe rol adı (arayüz EnumMetni ile aynı adları verir).</summary>
    public static string RolAdi(Rol rol) => rol switch
    {
        Rol.Yonetici => "Yönetici",
        Rol.InsanKaynaklari => "İnsan kaynakları",
        Rol.Muhasebe => "Muhasebe",
        Rol.SubeYetkilisi => "Şube müdürü",
        Rol.DepartmanYoneticisi => "Departman müdürü",
        Rol.VardiyaAmiri => "Vardiya amiri",
        _ => "Personel"
    };
}
