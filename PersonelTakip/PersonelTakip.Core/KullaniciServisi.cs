namespace PersonelTakip.Core;

public class KullaniciServisi(IDepo<Kullanici> depo)
{
    /// <summary>Yönetici yoksa uygulama ilk yöneticiyi oluşturmayı ister.</summary>
    public bool IlkKurulumGerekli => depo.HepsiniGetir().All(k => k.Rol != Rol.Yonetici);

    public Kullanici GirisYap(string kullaniciAdi, string sifre)
    {
        var kullanici = depo.HepsiniGetir().FirstOrDefault(k =>
            string.Equals(k.KullaniciAdi, kullaniciAdi.Trim(), StringComparison.CurrentCultureIgnoreCase));
        // Hangi bilginin yanlış olduğu söylenmez; kullanıcı adları tahmin edilemesin.
        if (kullanici is null || !kullanici.SifreDogruMu(sifre))
            throw new IsKuraliException("Kullanıcı adı veya şifre hatalı.");
        return kullanici;
    }

    /// <param name="gecici">Geçici şifre: kullanıcı ilk girişte değiştirmek zorundadır.</param>
    public void Ekle(Kullanici kullanici, string sifre, bool gecici = false)
    {
        if (depo.Tumu().Any(k => string.Equals(k.KullaniciAdi, kullanici.KullaniciAdi.Trim(), StringComparison.CurrentCultureIgnoreCase)))
            throw new IsKuraliException($"\"{kullanici.KullaniciAdi}\" kullanıcı adı alınmış.");
        if (kullanici.Personel is { } p && depo.Tumu().Any(k => k.Personel?.Id == p.Id))
            throw new IsKuraliException($"{p.AdSoyad} için zaten bir hesap var.");
        kullanici.SifreDegistirmeli = gecici;
        YetkiProfili.Denetle(kullanici.Rol, kullanici.Personel);
        kullanici.SifreBelirle(sifre);
        depo.Ekle(kullanici);
    }

    public void SifreDegistir(Kullanici kullanici, string eskiSifre, string yeniSifre)
    {
        if (!kullanici.SifreDogruMu(eskiSifre)) throw new IsKuraliException("Eski şifre hatalı.");
        if (eskiSifre == yeniSifre) throw new IsKuraliException("Yeni şifre eskisiyle aynı olamaz.");
        SifreSifirla(kullanici, yeniSifre);
    }

    /// <summary>Yönetici içindir: eski şifreyi sormaz.</summary>
    /// <param name="gecici">Yöneticinin verdiği şifre geçicidir; kullanıcı ilk girişte değiştirir.</param>
    public void SifreSifirla(Kullanici kullanici, string yeniSifre, bool gecici = false)
    {
        kullanici.SifreBelirle(yeniSifre);
        kullanici.SifreDegistirmeli = gecici;
        depo.Guncelle(kullanici);
    }

    public void Sil(Kullanici kullanici, Kullanici oturum)
    {
        if (kullanici.Id == oturum.Id) throw new IsKuraliException("Kendi hesabınızı silemezsiniz.");
        if (kullanici.Rol == Rol.Yonetici && depo.HepsiniGetir().Count(k => k.Rol == Rol.Yonetici) == 1)
            throw new IsKuraliException("Son yönetici silinemez.");
        depo.Sil(kullanici.Id);
    }
}
