using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

[System.ComponentModel.DesignerCategory("Code")]
public class DepartmanModulu : ListeModulu<Departman>
{
    public override string Baslik => "Departmanlar";

    public override string Simge => Simgeler.Bina;

    public DepartmanModulu(Depolar depolar) : base(depolar)
    {
        Kolon("Ad", "Departman");

        UstDugme("Ekle", () =>
        {
            if (AdSor("") is { } ad) Calistir(() => Depolar.Departmanlar.Ekle(new Departman { Ad = ad }));
        }, DugmeTuru.Ana);
        SatirIslemi("Düzenle", d =>
        {
            if (AdSor(d.Ad) is { } ad)
                Calistir(() => Depolar.Departmanlar.Guncelle(new Departman { Id = d.Id, Ad = ad }));
        });
        SatirIslemi("Sil", d =>
        {
            if (Mesaj.Sil(this, $"{d.Ad} silinsin mi?")) Calistir(() => Depolar.Departmanlar.Sil(d.Id));
        });
        CiktiDugmeleri();
    }

    protected override List<Departman> Verileri() => Depolar.Departmanlar.HepsiniGetir();

    private static string? AdSor(string eski)
    {
        var alan = new TextEdit();
        alan.Properties.MaxLength = 50;
        return XtraInputBox.Show(new XtraInputBoxArgs
        {
            Caption = "Departman", Prompt = "Departman adı", DefaultResponse = eski, Editor = alan
        }) as string;
    }
}
