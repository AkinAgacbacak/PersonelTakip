using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;
using PersonelTakip.UI.Formlar;

namespace PersonelTakip.UI.Moduller;

[System.ComponentModel.DesignerCategory("Code")]
public class IzinModulu : ListeModulu<Izin>
{
    private readonly IzinServisi _servis;

    public override string Baslik => "İzinler";

    public override string Simge => Simgeler.Ucak;

    public IzinModulu(Depolar depolar, bool yonetici) : base(depolar)
    {
        _servis = new IzinServisi(depolar.Izinler);

        Kolon("Personel.AdSoyad", "Personel");
        Kolon("Tur", "Tür");
        Kolon("Baslangic", "Başlangıç", "dd.MM.yyyy");
        Kolon("Bitis", "Bitiş", "dd.MM.yyyy");
        Kolon("Sure", "Süre");
        Kolon("Durum", "Durum");
        Kolon("Aciklama", "Açıklama");

        if (yonetici) Sekmeler(("Bekleyenler", Bekliyor), ("Tüm Talepler", _ => true));
        Suzgec("Tür", i => i.Tur.Metin());
        Suzgec("Durum", i => i.Durum.Metin());
        Suzgec("Departman", i => i.Personel.Departman?.Ad);
        UstDugme("Talep Ekle", () =>
        {
            using var form = new IzinForm(Depolar.Personeller.HepsiniGetir());
            if (form.ShowDialog(this) == DialogResult.OK) Calistir(() => _servis.TalepEt(form.Sonuc!));
        }, DugmeTuru.Ana);
        if (yonetici)
        {
            SatirdaDugme("Onayla", DugmeTuru.Ana, Bekliyor, i => Calistir(() => _servis.Onayla(i)));
            SatirdaDugme("Reddet", DugmeTuru.Tehlike, Bekliyor, i => Calistir(() => _servis.Reddet(i)));
        }
        SatirIslemi("Kalan İzin", i => Mesaj.Goster(this, i.Personel.AdSoyad,
            $"Bu izin yılında {_servis.KalanYillikIzin(i.Personel, DateTime.Today)} gün yıllık izni kaldı.", Simgeler.Ucak, Tema.AnaRenk,
            "Kalan yıllık izin"));
        SatirIslemi("Sil", i =>
        {
            if (Mesaj.Sil(this, "Seçili izin silinsin mi?")) Calistir(() => Depolar.Izinler.Sil(i.Id));
        });
        CiktiDugmeleri();
    }

    private static bool Bekliyor(Izin i) => i.Durum == OnayDurumu.Bekliyor;

    protected override List<Izin> Verileri() => Depolar.Izinler.HepsiniGetir();
}
