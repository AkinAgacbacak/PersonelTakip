using PersonelTakip.Core;
using PersonelTakip.UI.Formlar;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>
/// Bu yılın ve gelecek yılın tatilleri. Resmî tatiller koddan gelir ve değiştirilemez;
/// yönetici idari izin gibi şirket tatillerini ekleyip silebilir.
/// </summary>
public class TatilModulu : ListeModulu<Tatil>
{
    public override string Baslik => "Tatiller";

    public override string Simge => Simgeler.Bayrak;

    public TatilModulu(Depolar depolar) : base(depolar)
    {
        Kolon("Gun", "Tarih", "dd MMMM yyyy dddd");
        Kolon("Ad", "Tatil");
        Kolon("YarimGun", "Yarım Gün");
        Kolon("Tur", "Tür");
        Sekmeler(("Bu Yıl", t => t.Gun.Year == DateTime.Today.Year), ("Gelecek Yıl", t => t.Gun.Year == DateTime.Today.Year + 1),
            ("Şirket Tatilleri", t => !t.Resmi));

        UstDugme("Tatil Ekle", () =>
        {
            using var form = new TatilForm();
            if (form.ShowDialog(this) == DialogResult.OK) Calistir(() => Depolar.Tatiller.Ekle(form.Sonuc));
        }, DugmeTuru.Ana);
        SatirIslemi("Sil", t =>
        {
            if (t.Resmi) { Mesaj.Uyar(this, "Resmî tatiller kanundan gelir, silinemez."); return; }
            if (Mesaj.Sil(this, $"{t.Gun:dd.MM.yyyy} {t.Ad} silinsin mi?")) Calistir(() => Depolar.Tatiller.Sil(t.Id));
        });
        CiktiDugmeleri();
    }

    protected override List<Tatil> Verileri()
    {
        var yil = DateTime.Today.Year;
        return TatilTakvimi.Olustur(Depolar).Aralik(new DateTime(yil, 1, 1), new DateTime(yil + 1, 12, 31));
    }
}
