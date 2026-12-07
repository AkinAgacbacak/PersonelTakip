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

    public void Ekle(Kullanici kullanici, string sifre)
    {
        if (kullanici is { Rol: Rol.SubeYetkilisi, Personel.Sube: null })
            throw new IsKuraliException("Şube yetkilisinin bir şubesi olmalı. Önce personele şube atayın.");
        kullanici.SifreBelirle(sifre);
        depo.Ekle(kullanici);
    }

    public void SifreDegistir(Kullanici kullanici, string eskiSifre, string yeniSifre)
    {
        if (!kullanici.SifreDogruMu(eskiSifre)) throw new IsKuraliException("Eski şifre hatalı.");
        SifreSifirla(kullanici, yeniSifre);
    }

    /// <summary>Yönetici içindir: eski şifreyi sormaz.</summary>
    public void SifreSifirla(Kullanici kullanici, string yeniSifre)
    {
        kullanici.SifreBelirle(yeniSifre);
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
