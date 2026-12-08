using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>Günlük, haftalık veya aylık dönem seçilen raporların atası.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public abstract class DonemRaporu<T> : ListeModulu<T> where T : class
{
    private readonly ComboBoxEdit _donem = new() { Width = 110, Name = "Dönem" };
    private readonly DateEdit _tarih = new() { Width = 130, DateTime = DateTime.Today };

    protected DonemRaporu(Depolar depolar) : base(depolar)
    {
        _donem.Properties.Items.AddRange(new[] { "Günlük", "Haftalık", "Aylık" });
        _donem.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _donem.SelectedIndex = 1;
        _tarih.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.False;
        _donem.SelectedIndexChanged += (_, _) => Yenile();
        _tarih.EditValueChanged += (_, _) => Yenile();
        Kontrol(_donem);
        Kontrol(_tarih);
        CiktiDugmeleri(DugmeTuru.Ana);
    }

    /// <summary>Başka ekrandan gelinince dönemi seçer: 0 günlük, 1 haftalık, 2 aylık.</summary>
    public void Donem(int tur, DateTime tarih)
    {
        _tarih.DateTime = tarih.Date;
        _donem.SelectedIndex = tur;
    }

    protected List<PuantajGunu> Gunler()
    {
        var t = _tarih.DateTime.Date;
        var pazartesi = t.AddDays(-(((int)t.DayOfWeek + 6) % 7));
        var ayBasi = new DateTime(t.Year, t.Month, 1);
        var (bas, son) = _donem.SelectedIndex switch
        {
            0 => (t, t),
            1 => (pazartesi, pazartesi.AddDays(6)),
            _ => (ayBasi, ayBasi.AddMonths(1).AddDays(-1))
        };
        return new PuantajHesabi(Depolar).Hesapla(bas, son, DateTime.Now);
    }
}

[System.ComponentModel.DesignerCategory("Code")]
public class PuantajDetayModulu : DonemRaporu<PuantajGunu>
{
    public override string Baslik => "Puantaj Detayı";

    public override string Simge => Simgeler.Liste;

    public PuantajDetayModulu(Depolar depolar) : base(depolar)
    {
        Kolon("AdSoyad", "Personel");
        Kolon("Gun", "Gün", "dd.MM ddd");
        Kolon("VardiyaAdi", "Vardiya");
        Kolon("Durum", "Durum");
        Kolon("IlkGiris", "Giriş", "HH:mm");
        Kolon("SonCikis", "Çıkış", "HH:mm");
        Kolon("CalisilanSaat", "Çalışma (sa)", "n2", toplam: true);
        Kolon("MolaDakika", "Mola (dk)");
        Kolon("MolaAsimi", "Mola Aşımı");
        Kolon("GecDakika", "Geç (dk)");
        Kolon("ErkenDakika", "Erken (dk)");
        Kolon("FazlaSaat", "Fazla (sa)", "n2", toplam: true);
        Kolon("TatilAdi", "Tatil");
        Kolon("Mazeret", "Mazeret");
        Suzgec("Departman", g => g.Personel.Departman?.Ad);
        Suzgec("Durum", g => g.Durum.Metin());
    }

    protected override List<PuantajGunu> Verileri() => Gunler();
}

[System.ComponentModel.DesignerCategory("Code")]
public class PuantajOzetModulu : DonemRaporu<PuantajOzeti>
{
    public override string Baslik => "Puantaj Özeti";

    public override string Simge => Simgeler.Rapor;

    public PuantajOzetModulu(Depolar depolar) : base(depolar)
    {
        Kolon("AdSoyad", "Personel");
        Kolon("CalistigiGun", "Çalıştığı Gün");
        Kolon("IzinliGun", "İzinli Gün");
        Kolon("DevamsizGun", "Devamsız Gün");
        Kolon("TatilGunu", "Tatil Günü");
        Kolon("PlanlananSaat", "Plan (sa)", "n2", toplam: true);
        Kolon("CalisilanSaat", "Çalışma (sa)", "n2", toplam: true);
        Kolon("FazlaSaat", "Fazla (sa)", "n2", toplam: true);
        Kolon("MolaSaat", "Mola (sa)", "n2");
        Kolon("GecKalma", "Geç Kalma");
        Kolon("GecDakika", "Geç (dk)");
        Kolon("ErkenCikma", "Erken Çıkma");
        Kolon("ErkenDakika", "Erken (dk)");
    }

    protected override List<PuantajOzeti> Verileri() => PuantajHesabi.Ozetle(Gunler());
}
