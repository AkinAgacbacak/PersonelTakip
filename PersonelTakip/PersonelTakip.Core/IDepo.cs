namespace PersonelTakip.Core;

public interface IDepo<T> where T : Varlik
{
    List<T> HepsiniGetir();
    void Ekle(T varlik);
    void Guncelle(T varlik);
    void Sil(int id);
}

/// <summary>Uygulamanın kullandığı bütün depolar.</summary>
public record Depolar(
    IDepo<Departman> Departmanlar,
    IDepo<Personel> Personeller,
    IDepo<Izin> Izinler,
    IDepo<GirisCikis> GirisCikislar,
    IDepo<Kullanici> Kullanicilar,
    IDepo<Sube> Subeler,
    IDepo<Vardiya> Vardiyalar,
    IDepo<VardiyaAtama> Atamalar,
    IDepo<Mesai> Mesailer,
    IDepo<Bildirim> Bildirimler,
    IDepo<Cihaz> Cihazlar,
    IDepo<Ayar> Ayarlar,
    IDepo<Tatil> Tatiller,
    IDepo<Demirbas> Demirbaslar,
    IDepo<Zimmet> Zimmetler,
    IDepo<Ozluk> Ozlukler,
    IDepo<PersonelBelgesi> Belgeler)
{
    /// <summary>
    /// Yönetici her şeyi, şube yetkilisi kendi şubesini, personel yalnızca kendi kayıtlarını görür.
    /// Giriş-çıkış yazma işi <see cref="PdksServisi"/> üzerinden yapılır; personele doğrudan yazma verilmez.
    /// </summary>
    public Depolar Yetkili(Kullanici kullanici)
    {
        if (kullanici.Rol == Rol.Yonetici) return this;
        var ben = kullanici.Personel!;
        var yetkili = kullanici.Rol == Rol.SubeYetkilisi;

        bool Kendim(Personel p) => p.Id == ben.Id;
        bool Kapsamda(Personel p) => Kendim(p) || (yetkili && ben.Sube is not null && p.Sube?.Id == ben.Sube.Id);
        // Yetkili, kendi talebini onaylayamaz.
        bool Yonetebilir(Personel p) => yetkili && Kapsamda(p) && !Kendim(p);

        return new Depolar(
            new KisiselDepo<Departman>(Departmanlar, _ => true),
            new KisiselDepo<Personel>(Personeller, Kapsamda),
            new KisiselDepo<Izin>(Izinler, i => Kapsamda(i.Personel),
                ekleyebilir: i => i.Durum == OnayDurumu.Bekliyor,
                guncelleyebilir: i => Yonetebilir(i.Personel),
                silebilir: i => i.Durum == OnayDurumu.Bekliyor),
            new KisiselDepo<GirisCikis>(GirisCikislar, k => Kapsamda(k.Personel),
                ekleyebilir: k => Yonetebilir(k.Personel),
                guncelleyebilir: k => Yonetebilir(k.Personel),
                silebilir: k => Yonetebilir(k.Personel)),
            new KisiselDepo<Kullanici>(Kullanicilar, k => k.Id == kullanici.Id, guncelleyebilir: _ => true),
            new KisiselDepo<Sube>(Subeler, _ => true),
            new KisiselDepo<Vardiya>(Vardiyalar, _ => true),
            new KisiselDepo<VardiyaAtama>(Atamalar, a => Kapsamda(a.Personel),
                ekleyebilir: a => Yonetebilir(a.Personel), silebilir: a => Yonetebilir(a.Personel)),
            new KisiselDepo<Mesai>(Mesailer, m => Kapsamda(m.Personel),
                ekleyebilir: m => m.Durum == OnayDurumu.Bekliyor,
                guncelleyebilir: m => Yonetebilir(m.Personel),
                silebilir: m => m.Durum == OnayDurumu.Bekliyor),
            new KisiselDepo<Bildirim>(Bildirimler, b => b.Alici is not null && Kendim(b.Alici),
                guncelleyebilir: _ => true, silebilir: _ => true),
            new KisiselDepo<Cihaz>(Cihazlar, c => Kendim(c.Personel)),
            new KisiselDepo<Ayar>(Ayarlar, _ => false),
            new KisiselDepo<Tatil>(Tatiller, _ => true),
            new KisiselDepo<Demirbas>(Demirbaslar, _ => true),
            new KisiselDepo<Zimmet>(Zimmetler, z => Kapsamda(z.Personel)),
            // TC kimlik no ve belgeler yalnızca yöneticiye görünür.
            new KisiselDepo<Ozluk>(Ozlukler, _ => false),
            new KisiselDepo<PersonelBelgesi>(Belgeler, _ => false));
    }
}
