using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Formlar;

/// <summary>Şirketin kendi tatili (ör. idari izin, köprü günü).</summary>
[System.ComponentModel.DesignerCategory("Code")]
public class TatilForm : DuzenlemeFormu
{
    private readonly DateEdit _gun;
    private readonly TextEdit _ad;
    private readonly CheckEdit _yarim;

    public Tatil Sonuc { get; private set; } = null!;

    public TatilForm() : base("Yeni Tatil", 220)
    {
        Gorunum(Simgeler.Bayrak, Tema.Kirmizi, "Bu günde çalışma beklenmez; çalışılırsa fazla mesai sayılır.");
        _gun = Alan("Tarih", new DateEdit { DateTime = DateTime.Today.AddDays(1) });
        _ad = Alan("Tatil adı", new TextEdit { Text = "İdari izin" });
        _ad.Properties.MaxLength = 100;
        _yarim = Alan("Süre", new CheckEdit { Text = "Yarım gün (13.00'ten sonra)" });
    }

    protected override void SonucuOlustur()
    {
        var gun = _gun.DateTime.Date;
        if (_gun.EditValue is null) throw new IsKuraliException("Tarih seçin.");
        if (ResmiTatiller.TamGun(gun)) throw new IsKuraliException("Bu gün zaten resmî tatil.");
        Sonuc = new Tatil { Gun = gun, Ad = _ad.Text, YarimGun = _yarim.Checked };
    }
}
