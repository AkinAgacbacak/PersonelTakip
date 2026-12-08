using PersonelTakip.Core;
using PersonelTakip.UI.Formlar;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

[System.ComponentModel.DesignerCategory("Code")]
public class PersonelModulu : ListeModulu<Personel>
{
    public override string Baslik => "Personel";

    public override string Simge => Simgeler.Kisiler;

    private readonly Kullanici _oturum;

    /// <param name="oturum">Düğmeler ve ücret sütunları oturumdaki kişinin yetkisine göre gösterilir.</param>
    public PersonelModulu(Depolar depolar, Kullanici oturum) : base(depolar)
    {
        _oturum = oturum;
        var ucret = oturum.Var(Yetki.BordroGor);
        var yazar = oturum.Var(Yetki.PersonelYaz);
        Kolon("AdSoyad", "Ad Soyad");
        Kolon("Tur", "Tür");
        Hesapli("Bugun", "Bugün", p => _bugun.GetValueOrDefault(p.Id)?.Durum);
        Kolon("Departman.Ad", "Departman");
        Kolon("Sube.Ad", "Şube");
        Hesapli("Vardiya", "Bugünkü Vardiya", p => _bugun.GetValueOrDefault(p.Id)?.Vardiya?.Ad ?? "");
        Kolon("IseGirisTarihi", "İşe Giriş", "dd.MM.yyyy");
        Hesapli("Kidem", "Kıdem (yıl)", p => Math.Round((decimal)(DateTime.Today - p.IseGirisTarihi).TotalDays / 365.25m, 1), "0.0");
        Hesapli("KalanIzin", "Kalan İzin (gün)", p => _kalanIzin.GetValueOrDefault(p.Id));
        Hesapli("Zimmet", "Zimmet", p => _zimmet.GetValueOrDefault(p.Id));
        // Ücret yalnızca bordro yetkisi olana görünür (departman müdürü ekibinin maaşını görmez).
        if (ucret)
        {
            Kolon("BirimUcret", "Birim Ücret", "n2");
            Kolon("Maas", "Maaş (TL)", "n2", toplam: true);
        }

        Baglanti("Bugun", "Bugünkü puantajını aç", p => Git<PuantajDetayModulu>(m => { m.Donem(0, DateTime.Today); m.Ara(p.AdSoyad); }),
            p => _bugun.ContainsKey(p.Id) && Gidilebilir<PuantajDetayModulu>());
        Baglanti("Vardiya", "Vardiya atamalarını aç", p => Git<AtamaModulu>(m => m.Ara(p.AdSoyad)), _ => Gidilebilir<AtamaModulu>());
        Baglanti("KalanIzin", "İzin geçmişini aç", p => Git<IzinModulu>(m => { m.SekmeSec("Tüm Talepler"); m.Ara(p.AdSoyad); }),
            _ => Gidilebilir<IzinModulu>());
        Baglanti("Zimmet", "Üzerindeki zimmetleri aç", p => Git<ZimmetModulu>(m => m.Ara(p.AdSoyad)),
            p => _zimmet.GetValueOrDefault(p.Id) > 0 && Gidilebilir<ZimmetModulu>());
        Suzgec("Departman", p => p.Departman?.Ad);
        Suzgec("Şube", p => p.Sube?.Ad);
        Suzgec("Bugün", p => _bugun.GetValueOrDefault(p.Id)?.Durum.Metin());
        if (yazar)
        {
            UstDugme("Ekle", YeniKayit, DugmeTuru.Ana);
            SatirIslemi("Düzenle", FormAc);
        }
        if (oturum.Var(Yetki.VardiyaAta)) SatirIslemi("Vardiya Ata", p => AtamaModulu.Ata(this, Depolar, p));
        if (oturum.Var(Yetki.ZimmetYaz)) SatirIslemi("Zimmet Ver", p => ZimmetModulu.Ver(this, Depolar, null, p));
        if (oturum.Var(Yetki.HesapYonet)) SatirIslemi("Hesap Aç", HesapAc);
        if (oturum.Var(Yetki.PersonelSil)) SatirIslemi("Sil", p =>
        {
            if (Mesaj.Sil(this, $"{p.AdSoyad}, izinleri ve giriş-çıkış kayıtlarıyla birlikte silinsin mi?"))
                Calistir(() =>
                {
                    new ZimmetServisi(Depolar).AyrilabilirMi(p); // Üzerinde eşya kalan personel silinmez.
                    Depolar.Personeller.Sil(p.Id);
                });
        });
        CiktiDugmeleri();
    }

    private Dictionary<int, PuantajGunu> _bugun = [];
    private Dictionary<int, int> _kalanIzin = [];
    private Dictionary<int, int> _zimmet = [];

    /// <summary>Bugünkü durum, kalan izin ve zimmet sayısı listeyle birlikte bir kez hesaplanır.</summary>
    protected override List<Personel> Verileri()
    {
        var personeller = Depolar.Personeller.HepsiniGetir();
        var simdi = DateTime.Now;
        _bugun = new PuantajHesabi(Depolar).Hesapla(simdi.Date, simdi.Date, simdi)
            .GroupBy(g => g.Personel.Id).ToDictionary(g => g.Key, g => g.First());
        var izin = new IzinServisi(Depolar.Izinler);
        _kalanIzin = personeller.ToDictionary(p => p.Id, p => izin.KalanYillikIzin(p, simdi.Date));
        _zimmet = Depolar.Zimmetler.HepsiniGetir().Where(z => z.Acik).GroupBy(z => z.Personel.Id).ToDictionary(g => g.Key, g => g.Count());
        return personeller;
    }

    /// <summary>Yeni personel sihirbazı: kimlik, iletişim, görev, ücret, evrak ve giriş hesabı birlikte kaydedilir.</summary>
    private void YeniKayit()
    {
        using var sihirbaz = new YeniPersonelSihirbazi(Depolar, _oturum);
        if (sihirbaz.ShowDialog(this) != DialogResult.OK || sihirbaz.Sonuc is not { } sonuc) return;
        Yenile();
        if (sonuc.Kullanici is { } k && sonuc.GeciciSifre is { } sifre) HesapKarti.Goster(this, k, sifre, sonuc.Hatirlatmalar);
        else Mesaj.Basari(this, "Personel kaydedildi",
            $"{sonuc.Personel.AdSoyad} kaydedildi. Giriş hesabı açılmadı; gerekirse satırdaki \"Hesap Aç\" ile açabilirsiniz."
            + (sonuc.Hatirlatmalar.Count > 0 ? "\r\n\r\nHatırlatmalar:\r\n• " + string.Join("\r\n• ", sonuc.Hatirlatmalar) : ""));
    }

    private void HesapAc(Personel p)
    {
        var hesaplar = Depolar.Kullanicilar.HepsiniGetir();
        if (hesaplar.FirstOrDefault(k => k.Personel?.Id == p.Id) is { } mevcut)
        {
            Mesaj.Bilgi(this, "Hesap zaten var", $"{p.AdSoyad} için \"{mevcut.KullaniciAdi}\" hesabı açık. Şifre unutulduysa Kullanıcılar ekranından \"Şifre Sıfırla\" kullanın.");
            return;
        }
        using var form = new HesapAcForm(new KullaniciServisi(Depolar.Kullanicilar), p, Depolar.Kullanicilar.AlinmisKullaniciAdlari(), _oturum.Rol,
            Depolar.Ozlukler.HepsiniGetir().FirstOrDefault(o => o.Personel.Id == p.Id)?.Unvan ?? "");
        if (form.ShowDialog(this) == DialogResult.OK) HesapKarti.Goster(this, form.Kullanici!, form.GeciciSifre!);
    }

    private void FormAc(Personel? personel)
    {
        using var form = new PersonelForm(Depolar.Departmanlar.HepsiniGetir(), Depolar.Subeler.HepsiniGetir(), personel);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        if (personel is null) Calistir(() => Depolar.Personeller.Ekle(form.Sonuc!));
        else Calistir(() => Depolar.Personeller.Guncelle(form.Sonuc!));
    }
}
