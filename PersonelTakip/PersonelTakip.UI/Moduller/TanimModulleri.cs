using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;
using PersonelTakip.UI.Formlar;

namespace PersonelTakip.UI.Moduller;

[System.ComponentModel.DesignerCategory("Code")]
public class VardiyaModulu : ListeModulu<Vardiya>
{
    public override string Baslik => "Vardiyalar";

    public override string Simge => Simgeler.Saat;

    public VardiyaModulu(Depolar depolar) : base(depolar)
    {
        Kolon("Ad", "Vardiya");
        Kolon("Baslangic", "Başlangıç", "hh\\:mm");
        Kolon("Bitis", "Bitiş", "hh\\:mm");
        Kolon("MolaDakika", "Mola (dk)");
        Kolon("ToleransDakika", "Tolerans (dk)");
        Kolon("NetDakika", "Net Çalışma (dk)");
        Kolon("Gunler", "Günler");
        Kolon("HaftalikSaat", "Haftalık Saat", "0.0");
        Hesapli("Atanan", "Atanan Kişi", v => _atanan.GetValueOrDefault(v.Id));
        Baglanti("Atanan", "Bu vardiyadaki kişileri listele", v => Git<AtamaModulu>(m => m.Suz("Vardiya", v.Ad)),
            v => _atanan.GetValueOrDefault(v.Id) > 0 && Gidilebilir<AtamaModulu>());

        UstDugme("Ekle", () => FormAc(null), DugmeTuru.Ana);
        SatirIslemi("Düzenle", FormAc);
        SatirIslemi("Sil", v =>
        {
            if (Mesaj.Sil(this, $"{v.Ad} silinsin mi?")) Calistir(() => Depolar.Vardiyalar.Sil(v.Id));
        });
        CiktiDugmeleri();
    }

    /// <summary>Vardiya Id → bugün süren ataması olan kişi sayısı.</summary>
    private Dictionary<int, int> _atanan = [];

    protected override List<Vardiya> Verileri()
    {
        _atanan = Depolar.Atamalar.HepsiniGetir().Where(a => a.Kapsar(DateTime.Today))
            .GroupBy(a => a.Vardiya.Id).ToDictionary(g => g.Key, g => g.Select(a => a.Personel.Id).Distinct().Count());
        return Depolar.Vardiyalar.HepsiniGetir();
    }

    private void FormAc(Vardiya? vardiya)
    {
        using var form = new VardiyaForm(vardiya);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        Calistir(() => { if (vardiya is null) Depolar.Vardiyalar.Ekle(form.Sonuc); else Depolar.Vardiyalar.Guncelle(form.Sonuc); });
    }
}

[System.ComponentModel.DesignerCategory("Code")]
public class AtamaModulu : ListeModulu<VardiyaAtama>
{
    public override string Baslik => "Vardiya Atama";

    public override string Simge => Simgeler.Vardiya;

    public AtamaModulu(Depolar depolar) : base(depolar)
    {
        Kolon("Personel.AdSoyad", "Personel");
        Kolon("Vardiya.Ad", "Vardiya");
        Kolon("Baslangic", "Başlangıç", "dd.MM.yyyy");
        Kolon("Bitis", "Bitiş", "dd.MM.yyyy");
        Hesapli("Saatler", "Saatler", a => $"{a.Vardiya.Baslangic:hh\\:mm}-{a.Vardiya.Bitis:hh\\:mm}");
        Kolon("GunSayisi", "Gün");
        Hesapli("DurumMetni", "Durum", a => a.DurumMetni(DateTime.Today));
        Suzgec("Vardiya", a => a.Vardiya.Ad);
        Suzgec("Durum", a => a.DurumMetni(DateTime.Today));
        Sekmeler(("Güncel", a => a.Bitis is null || a.Bitis >= DateTime.Today), ("Tümü", _ => true));

        UstDugme("Ata", () => Ata(this, Depolar, null), DugmeTuru.Ana);
        // Seçili kişiyle devam: eski atama yeni başlangıçtan bir gün önce kapanır.
        SatirdaDugme("Yeni Vardiya", DugmeTuru.Normal, _ => true, a => Ata(this, Depolar, a.Personel,
            Max(DateTime.Today, (a.Bitis ?? a.Baslangic).AddDays(1))));
        SatirIslemi("Bitir", a =>
        {
            if (TarihSor("Atama hangi gün bitsin?", a.Bitis ?? DateTime.Today) is { } son)
                Calistir(() => new VardiyaServisi(Depolar).Bitir(a, son));
        });
        SatirIslemi("Sil", a =>
        {
            if (Mesaj.Sil(this, "Atama silinsin mi? Bu tarihlerin puantajı plansız görünür."))
                Calistir(() => Depolar.Atamalar.Sil(a.Id));
        });
        CiktiDugmeleri();
    }

    protected override List<VardiyaAtama> Verileri() => Depolar.Atamalar.HepsiniGetir();

    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;

    /// <summary>
    /// Atama formunu açar. Kişinin süren ataması varsa onay alınır ve o atama yeni başlangıçtan bir gün önce biter.
    /// Personel ekranından da çağrılır.
    /// </summary>
    internal static void Ata(ModulTabani modul, Depolar depolar, Personel? personel, DateTime? baslangic = null)
    {
        using var form = new AtamaForm(depolar.Personeller.HepsiniGetir(), depolar.Vardiyalar.HepsiniGetir(), personel, baslangic);
        if (form.ShowDialog(modul) != DialogResult.OK) return;
        var servis = new VardiyaServisi(depolar);
        var yeni = form.Sonuc;
        List<VardiyaAtama> kapanacaklar;
        try { kapanacaklar = servis.Kapanacaklar(yeni); }
        catch (IsKuraliException hata) { Mesaj.Uyar(modul, hata.Message); return; }
        if (kapanacaklar.Count > 0 && !Mesaj.Onay(modul,
                $"{yeni.Personel.AdSoyad} şu an {string.Join(", ", kapanacaklar.Select(a => a.Vardiya.Ad))} vardiyasında. "
                + $"Bu atama {yeni.Baslangic.AddDays(-1):dd.MM.yyyy} tarihinde bitirilip {yeni.Vardiya.Ad} başlatılsın mı?", "Geçir"))
            return;
        modul.CalistirDisaridan(() => servis.Gecir(yeni));
    }

    private DateTime? TarihSor(string soru, DateTime varsayilan)
    {
        var alan = new DateEdit { DateTime = varsayilan };
        return XtraInputBox.Show(new XtraInputBoxArgs
        {
            Owner = this, Caption = "Atamayı Bitir", Prompt = soru, DefaultResponse = varsayilan, Editor = alan
        }) as DateTime?;
    }
}

[System.ComponentModel.DesignerCategory("Code")]
public class CihazModulu : ListeModulu<Cihaz>
{
    public override string Baslik => "Cihazlar";

    public override string Simge => Simgeler.Cihaz;

    public CihazModulu(Depolar depolar) : base(depolar)
    {
        Kolon("Personel.AdSoyad", "Personel");
        Kolon("Personel.Departman.Ad", "Departman");
        Kolon("Personel.Sube.Ad", "Şube");
        Kolon("Ad", "Bilgisayar");
        Kolon("Durum", "Durum");
        Suzgec("Durum", c => c.Durum.Metin());
        SatirdaDugme("Onayla", DugmeTuru.Ana, c => c.Durum != OnayDurumu.Onaylandi, c => Calistir(() => DurumYaz(c, OnayDurumu.Onaylandi)));
        SatirdaDugme("Engelle", DugmeTuru.Tehlike, c => c.Durum != OnayDurumu.Reddedildi, c => Calistir(() => DurumYaz(c, OnayDurumu.Reddedildi)));
        SatirIslemi("Sil", c =>
        {
            if (Mesaj.Sil(this, "Cihaz kaydı silinsin mi? Sonraki işlemde yeniden tanınır.")) Calistir(() => Depolar.Cihazlar.Sil(c.Id));
        });
    }

    protected override List<Cihaz> Verileri() => Depolar.Cihazlar.HepsiniGetir();

    private void DurumYaz(Cihaz c, OnayDurumu durum)
    {
        c.Durum = durum;
        Depolar.Cihazlar.Guncelle(c);
    }
}
