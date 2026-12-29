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
    IDepo<PersonelBelgesi> Belgeler,
    IDepo<YapayZeka.Sohbet> Sohbetler)
{
    /// <summary>
    /// Oturumdaki kişinin görebildiği ve değiştirebildiği veri. Neyi yapabileceğini rolün yetkileri,
    /// kimin verisine ulaşacağını rolün kapsamı (kendisi, departmanı, şubesi, herkes) belirler; bkz. <see cref="YetkiProfili"/>.
    /// Kapsam dışındaki kayıt hiç görünmez; yetkisiz yazma "Bu işlem için yetkiniz yok." hatası verir.
    /// Giriş-çıkış yazma işi <see cref="PdksServisi"/> üzerinden yapılır; personele doğrudan yazma verilmez.
    /// </summary>
    public Depolar Yetkili(Kullanici kullanici)
    {
        if (kullanici.Rol == Rol.Yonetici) return this;
        var ben = kullanici.Personel!;
        var kapsam = kullanici.Kapsami();
        bool Var(Yetki y) => kullanici.Var(y);

        bool Kendim(Personel p) => p.Id == ben.Id;
        bool Kapsamda(Personel p) => Kendim(p) || kapsam switch
        {
            Kapsam.Tumu => true,
            Kapsam.Sube => ben.Sube is not null && p.Sube?.Id == ben.Sube.Id,
            Kapsam.Departman => ben.Departman is not null && p.Departman?.Id == ben.Departman.Id,
            _ => false
        };
        // Görme yetkisi yoksa yalnızca kendi kaydı; varsa kapsamdakiler.
        Func<Personel, bool> Gorur(Yetki y) => p => Kendim(p) || (Var(y) && Kapsamda(p));
        // Yönetme: kapsamdaki başkası. Kimse kendi talebini onaylayamaz, kendi kaydını düzeltemez.
        Func<Personel, bool> Yonetir(Yetki y) => p => Var(y) && Kapsamda(p) && !Kendim(p);
        var personelGorur = Gorur(Yetki.PersonelGor);

        return new Depolar(
            new KisiselDepo<Departman>(Departmanlar, d => kapsam != Kapsam.Departman || d.Id == ben.Departman?.Id),
            new KisiselDepo<Personel>(Personeller, personelGorur,
                ekleyebilir: p => Var(Yetki.PersonelYaz) && Kapsamda(p),
                guncelleyebilir: p => Var(Yetki.PersonelYaz) && Kapsamda(p) && !Kendim(p),
                silebilir: p => Var(Yetki.PersonelSil) && Kapsamda(p) && !Kendim(p)),
            new KisiselDepo<Izin>(Izinler, i => Gorur(Yetki.IzinOnay)(i.Personel),
                ekleyebilir: i => i.Durum == OnayDurumu.Bekliyor && (Kendim(i.Personel) || Yonetir(Yetki.IzinOnay)(i.Personel)),
                guncelleyebilir: i => Yonetir(Yetki.IzinOnay)(i.Personel),
                silebilir: i => i.Durum == OnayDurumu.Bekliyor),
            new KisiselDepo<GirisCikis>(GirisCikislar, k => Gorur(Yetki.PuantajGor)(k.Personel),
                ekleyebilir: k => Yonetir(Yetki.PuantajYaz)(k.Personel),
                guncelleyebilir: k => Yonetir(Yetki.PuantajYaz)(k.Personel),
                silebilir: k => Yonetir(Yetki.PuantajYaz)(k.Personel)),
            // Hesap yöneten kapsamındaki personel hesaplarını görür ve açar; yönetici hesapları hiç görünmez.
            new KisiselDepo<Kullanici>(Kullanicilar,
                k => k.Id == kullanici.Id || (Var(Yetki.HesapYonet) && k.Personel is { } kp && Kapsamda(kp) && k.Rol != Rol.Yonetici),
                ekleyebilir: k => Var(Yetki.HesapYonet) && k.Personel is { } kp && Kapsamda(kp) && !Kendim(kp)
                                  && YetkiProfili.Verebilecegi(kullanici.Rol).Contains(k.Rol),
                guncelleyebilir: k => k.Id == kullanici.Id || (Var(Yetki.HesapYonet) && YetkiProfili.Verebilecegi(kullanici.Rol).Contains(k.Rol)),
                silebilir: k => k.Id != kullanici.Id && Var(Yetki.HesapYonet) && YetkiProfili.Verebilecegi(kullanici.Rol).Contains(k.Rol)),
            new KisiselDepo<Sube>(Subeler, s => kapsam != Kapsam.Sube || s.Id == ben.Sube?.Id),
            new KisiselDepo<Vardiya>(Vardiyalar, _ => true),
            new KisiselDepo<VardiyaAtama>(Atamalar, a => Gorur(Yetki.PuantajGor)(a.Personel) || Gorur(Yetki.VardiyaAta)(a.Personel),
                ekleyebilir: a => Yonetir(Yetki.VardiyaAta)(a.Personel),
                guncelleyebilir: a => Yonetir(Yetki.VardiyaAta)(a.Personel),
                silebilir: a => Yonetir(Yetki.VardiyaAta)(a.Personel)),
            new KisiselDepo<Mesai>(Mesailer, m => Gorur(Yetki.MesaiOnay)(m.Personel) || Gorur(Yetki.BordroGor)(m.Personel),
                ekleyebilir: m => m.Durum == OnayDurumu.Bekliyor && (Kendim(m.Personel) || Yonetir(Yetki.MesaiOnay)(m.Personel)),
                guncelleyebilir: m => Yonetir(Yetki.MesaiOnay)(m.Personel),
                silebilir: m => m.Durum == OnayDurumu.Bekliyor),
            // Genel (alıcısız) bildirimleri yalnızca yönetici ve İK görür. Kayıt açan şube müdürü işe giriş hatırlatmasını
            // genel bildirim olarak bırakabilir ama başka şubelerinkini göremez.
            new KisiselDepo<Bildirim>(Bildirimler, b => b.Alici is null ? kullanici.GenelBildirimAlir() : Kendim(b.Alici),
                ekleyebilir: b => b.Alici is null && b.Tur == BildirimTuru.Sistem && Var(Yetki.PersonelYaz),
                guncelleyebilir: _ => true, silebilir: b => b.Alici is not null),
            new KisiselDepo<Cihaz>(Cihazlar, c => Kendim(c.Personel)),
            new KisiselDepo<Ayar>(Ayarlar, _ => false),
            new KisiselDepo<Tatil>(Tatiller, _ => true),
            new KisiselDepo<Demirbas>(Demirbaslar, _ => true,
                ekleyebilir: _ => Var(Yetki.ZimmetYaz) && kapsam == Kapsam.Tumu,
                guncelleyebilir: _ => Var(Yetki.ZimmetYaz)),
            new KisiselDepo<Zimmet>(Zimmetler, z => Gorur(Yetki.ZimmetYaz)(z.Personel),
                ekleyebilir: z => Yonetir(Yetki.ZimmetYaz)(z.Personel),
                guncelleyebilir: z => Yonetir(Yetki.ZimmetYaz)(z.Personel)),
            // TC kimlik no, IBAN ve belgeler: yalnızca özlük yetkisi olana, kapsamındakiler için.
            new KisiselDepo<Ozluk>(Ozlukler, o => Var(Yetki.OzlukGor) && Kapsamda(o.Personel),
                ekleyebilir: o => Var(Yetki.OzlukYaz) && Kapsamda(o.Personel),
                guncelleyebilir: o => Var(Yetki.OzlukYaz) && Kapsamda(o.Personel)),
            new KisiselDepo<PersonelBelgesi>(Belgeler, b => Var(Yetki.OzlukGor) && Kapsamda(b.Personel),
                ekleyebilir: b => Var(Yetki.OzlukYaz) && Kapsamda(b.Personel),
                silebilir: b => Var(Yetki.OzlukYaz) && Kapsamda(b.Personel)),
            // Sohbet geçmişi yalnızca yöneticide tutulur.
            new KisiselDepo<YapayZeka.Sohbet>(Sohbetler, _ => false));
    }
}
