using System.IO;
using System.Diagnostics;
using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Formlar;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>Özlük listesinin satırı. Özlüğü girilmemiş personel de boş bilgilerle görünür.</summary>
public record OzlukSatiri(Personel Personel, Ozluk? Ozluk, int BelgeSayisi, DateTime? EnYakinBitis)
{
    public string AdSoyad => Personel.AdSoyad;
    public string Departman => Personel.Departman?.Ad ?? "";
    public string TcKimlikNo => Ozluk?.TcKimlikNo ?? "";
    public int? Yas => Ozluk?.Yas(DateTime.Today);
    public string Telefon => Ozluk?.Telefon ?? "";
    public string AcilKisi => Ozluk is { AcilKisi: not "" } o ? $"{o.AcilKisi} {o.AcilTelefon}".Trim() : "";
    public string Eksik => Ozluk is null ? "Bilgi yok" : Ozluk.TcKimlikNo == "" ? "TC yok" : BelgeSayisi == 0 ? "Belge yok"
        : Ozluk.EksikEvraklar.Any() ? $"{Ozluk.EksikEvraklar.Count()} evrak eksik" : Ozluk.Iban == "" ? "IBAN yok" : "";
}

[System.ComponentModel.DesignerCategory("Code")]
public class OzlukModulu : ListeModulu<OzlukSatiri>
{
    private readonly OzlukServisi _servis;

    public override string Baslik => "Özlük Dosyaları";

    public override string Simge => Simgeler.Kisiler;

    public OzlukModulu(Depolar depolar) : base(depolar)
    {
        _servis = new OzlukServisi(depolar);
        Kolon("AdSoyad", "Personel");
        Kolon("Departman", "Departman");
        Kolon("TcKimlikNo", "TC Kimlik No");
        Kolon("Yas", "Yaş");
        Kolon("Telefon", "Telefon");
        Kolon("AcilKisi", "Acil Durum");
        Kolon("BelgeSayisi", "Belge");
        Kolon("EnYakinBitis", "En Yakın Bitiş", "dd.MM.yyyy");
        Kolon("Eksik", "Eksik");
        Sekmeler(("Tümü", _ => true), ("Eksik Olanlar", s => s.Eksik != ""));

        SatirdaDugme("Bilgiler", DugmeTuru.Normal, _ => true, s =>
        {
            using var form = new OzlukForm(s.Personel, s.Ozluk);
            if (form.ShowDialog(this) == DialogResult.OK) Calistir(() => _servis.Kaydet(form.Sonuc));
        });
        SatirIslemi("Belge Ekle", s => BelgeModulu.Ekle(this, Depolar, s.Personel));
        CiktiDugmeleri();
    }

    protected override List<OzlukSatiri> Verileri()
    {
        var ozlukler = Depolar.Ozlukler.HepsiniGetir().ToDictionary(o => o.Personel.Id);
        var belgeler = Depolar.Belgeler.HepsiniGetir().ToLookup(b => b.Personel.Id);
        return [.. Depolar.Personeller.HepsiniGetir().OrderBy(p => p.AdSoyad).Select(p => new OzlukSatiri(p,
            ozlukler.GetValueOrDefault(p.Id), belgeler[p.Id].Count(), belgeler[p.Id].Min(b => b.BitisTarihi)))];
    }
}

[System.ComponentModel.DesignerCategory("Code")]
public class BelgeModulu : ListeModulu<PersonelBelgesi>
{
    public override string Baslik => "Belgeler";

    public override string Simge => Simgeler.Rapor;

    public BelgeModulu(Depolar depolar) : base(depolar)
    {
        Kolon("AdSoyad", "Personel");
        Kolon("Tur", "Tür");
        Kolon("DosyaAdi", "Dosya");
        Kolon("BoyutMetni", "Boyut");
        Kolon("YuklemeTarihi", "Yükleme", "dd.MM.yyyy");
        Kolon("BitisTarihi", "Bitiş", "dd.MM.yyyy");
        Kolon("Aciklama", "Açıklama");
        Sekmeler(("Tümü", _ => true),
            ($"Süresi Dolanlar ({OzlukServisi.UyariGunu} gün)", b => b.KalanGun(DateTime.Today) <= OzlukServisi.UyariGunu));
        Suzgec("Tür", b => b.Tur.Metin());

        UstDugme("Belge Ekle", () => Ekle(this, Depolar, null), DugmeTuru.Ana);
        SatirdaDugme("Aç", DugmeTuru.Normal, _ => true, Ac);
        SatirIslemi("Farklı Kaydet", FarkliKaydet);
        SatirIslemi("Sil", b =>
        {
            if (Mesaj.Sil(this, $"{b.AdSoyad} kişisinin {b.DosyaAdi} belgesi silinsin mi?")) Calistir(() => Depolar.Belgeler.Sil(b.Id));
        });
        CiktiDugmeleri();
    }

    protected override List<PersonelBelgesi> Verileri() => Depolar.Belgeler.HepsiniGetir();

    internal static void Ekle(ModulTabani modul, Depolar depolar, Personel? secili)
    {
        using var form = new BelgeForm(depolar.Personeller.HepsiniGetir(), secili);
        if (form.ShowDialog(modul) != DialogResult.OK) return;
        var (personel, tur, yol, bitis, aciklama) = form.Sonuc;
        modul.CalistirDisaridan(() => new OzlukServisi(depolar).BelgeEkle(personel, tur, yol, File.ReadAllBytes(yol), bitis, aciklama));
    }

    /// <summary>Geçici klasöre yazıp Windows'un o türe atadığı programla açar.</summary>
    private void Ac(PersonelBelgesi belge)
    {
        try
        {
            var klasor = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "PersonelTakip", "Belgeler")).FullName;
            var yol = Path.Combine(klasor, $"{belge.Id}-{belge.DosyaAdi}");
            File.WriteAllBytes(yol, belge.Icerik);
            Process.Start(new ProcessStartInfo(yol) { UseShellExecute = true });
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            Mesaj.Hata(this, "Belge açılamadı", hata.Message);
        }
    }

    private void FarkliKaydet(PersonelBelgesi belge)
    {
        using var pencere = new XtraSaveFileDialog { FileName = belge.DosyaAdi, Filter = "Tüm dosyalar|*.*" };
        if (pencere.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            File.WriteAllBytes(pencere.FileName, belge.Icerik);
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            Mesaj.Hata(this, "Belge kaydedilemedi", hata.Message);
        }
    }
}
