using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Formlar;

namespace PersonelTakip.UI;

/// <summary>
/// Oturumdaki kişinin kendi giriş, çıkış ve molası. Giriş-Çıkış ekranı ile telefon görünümlü ekran aynı kuralları kullanır.
/// </summary>
class KendiIslemi(Depolar depolar, PdksServisi pdks, Kullanici kullanici)
{
    public async Task Yap(IslemTuru tur, IslemYontemi yontem, Sube? sube, string konumDisi = "")
    {
        var p = kullanici.Personel!;
        var girisCikis = tur is IslemTuru.Giris or IslemTuru.Cikis;
        if (girisCikis && sube is null && konumDisi == "" && depolar.Subeler.HepsiniGetir().Count > 0)
            throw new IsKuraliException("Şube seçin. Şubede değilseniz Konum Dışı düğmesini kullanın.");

        var mazeret = "";
        if (tur == IslemTuru.Giris && pdks.GecKalmaDakikasi(p) is > 0 and var gec)
            mazeret = MetinSor($"{gec} dakika geç kaldınız. Mazeretiniz (isteğe bağlı)", "") ?? "";

        var konum = girisCikis && konumDisi == "" && sube?.Konum is not null ? await Donanim.KonumAl() : null;
        pdks.Isle(p, tur, new IslemBilgisi(yontem, girisCikis ? sube : null, Donanim.CihazKimligi, Environment.MachineName,
            konum, mazeret, konumDisi));
    }

    /// <summary>Kamerayı açar. Vazgeçilirse hiçbir şey yapmaz.</summary>
    public async Task QrOkut(IWin32Window sahip)
    {
        using var form = new KameraForm();
        if (form.ShowDialog(sahip) == DialogResult.OK) await Yap(Siradaki(), IslemYontemi.SubeQr, pdks.SubeQrCoz(form.Sonuc!));
    }

    public async Task KonumDisi()
    {
        if (MetinSor("Konum dışı işlemin nedeni", "") is { } neden) await Yap(Siradaki(), IslemYontemi.KonumSecimi, null, neden);
    }

    /// <summary>Boş metin ve vazgeçme null döner.</summary>
    public static string? MetinSor(string soru, string eski)
    {
        var alan = new TextEdit();
        alan.Properties.MaxLength = 200;
        var sonuc = XtraInputBox.Show(new XtraInputBoxArgs
        {
            Caption = "Giriş-Çıkış", Prompt = soru, DefaultResponse = eski, Editor = alan
        }) as string;
        return string.IsNullOrWhiteSpace(sonuc) ? null : sonuc.Trim();
    }

    /// <summary>İçerideyse çıkış, değilse giriş.</summary>
    private IslemTuru Siradaki() =>
        new PuantajServisi(depolar.GirisCikislar).AcikKayit(kullanici.Personel!) is null ? IslemTuru.Giris : IslemTuru.Cikis;
}
