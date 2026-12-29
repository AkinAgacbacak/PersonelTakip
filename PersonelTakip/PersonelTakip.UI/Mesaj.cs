using System.Media;
using DevExpress.XtraEditors;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI;

/// <summary>Uygulamanın bütün bilgi, uyarı ve onay kutuları. Hepsi aynı kart görünümündedir.</summary>
static class Mesaj
{
    public static void Bilgi(IWin32Window? sahip, string baslik, string metin) =>
        Goster(sahip, baslik, metin, Simgeler.Bilgi, Tema.AnaRenk);

    public static void Basari(IWin32Window? sahip, string baslik, string metin) =>
        Goster(sahip, baslik, metin, Simgeler.Tamam, Tema.Basari);

    public static void Uyar(IWin32Window? sahip, string metin, string baslik = "Dikkat")
    {
        SystemSounds.Exclamation.Play();
        Goster(sahip, baslik, metin, Simgeler.Uyari, Tema.Uyari);
    }

    public static void Hata(IWin32Window? sahip, string baslik, string metin)
    {
        SystemSounds.Hand.Play();
        Goster(sahip, baslik, metin, Simgeler.Hata, Tema.Tehlike);
    }

    /// <summary>Geri alınabilir ya da etkisi açıklanmış bir işlem için evet/hayır sorusu.</summary>
    public static bool Onay(IWin32Window? sahip, string metin, string evet = "Devam Et") =>
        Sor(sahip, "Emin misiniz?", metin, Simgeler.Soru, Tema.AnaRenk, evet, DugmeTuru.Ana);

    /// <summary>Silme sorusu. Asıl düğme kırmızıdır, Enter tuşu vazgeçer.</summary>
    public static bool Sil(IWin32Window? sahip, string metin) =>
        Sor(sahip, "Silme onayı", metin, Simgeler.Sil, Tema.Tehlike, "Sil", DugmeTuru.Tehlike);

    /// <summary>İstenen simge ve renkle tek düğmeli kutu. Alt yazı başlığın altında soluk görünür (ör. tarih).</summary>
    public static void Goster(IWin32Window? sahip, string baslik, string metin, string simge, Color renk, string altYazi = "")
    {
        using var kutu = new MesajKutusu(baslik, metin, simge, renk, altYazi);
        kutu.Dugme("Tamam", DugmeTuru.Ana, DialogResult.OK, varsayilan: true, vazgec: true);
        kutu.ShowDialog(sahip);
    }

    /// <summary>Başarı kutusu ve isteğe bağlı ikinci iş (ör. "Kartı Yazdır"). İkinci düğmeye basılırsa true döner.</summary>
    public static bool BasariVeIs(IWin32Window? sahip, string baslik, string metin, string is_)
    {
        using var kutu = new MesajKutusu(baslik, metin, Simgeler.Tamam, Tema.Basari);
        kutu.Dugme(is_, DugmeTuru.Ana, DialogResult.Yes, varsayilan: true);
        kutu.Dugme("Kapat", DugmeTuru.Normal, DialogResult.No, vazgec: true);
        return kutu.ShowDialog(sahip) == DialogResult.Yes;
    }

    private static bool Sor(IWin32Window? sahip, string baslik, string metin, string simge, Color renk, string evet, DugmeTuru tur)
    {
        using var kutu = new MesajKutusu(baslik, metin, simge, renk);
        kutu.Dugme(evet, tur, DialogResult.Yes, varsayilan: tur != DugmeTuru.Tehlike);
        kutu.Dugme("Vazgeç", DugmeTuru.Normal, DialogResult.No, varsayilan: tur == DugmeTuru.Tehlike, vazgec: true);
        return kutu.ShowDialog(sahip) == DialogResult.Yes;
    }
}

/// <summary>Çerçevesiz, gölgeli mesaj kartı. Başlığından tutulup taşınabilir.</summary>
[System.ComponentModel.DesignerCategory("Code")]
sealed class MesajKutusu : XtraForm
{
    private const int En = 440;
    private static readonly Font MetinFontu = Tema.Font(10F);

    private readonly DiyalogAlti _alt = new();

    public MesajKutusu(string baslik, string metin, string simge, Color renk, string altYazi = "")
    {
        FormBorderStyle = FormBorderStyle.None;
        FormBorderEffect = FormBorderEffect.Shadow;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        KeyPreview = true;
        BackColor = Tema.Kart;
        Text = baslik; // Ekran okuyucu ve görev değiştirici için.

        var ust = new DiyalogBasligi { Baslik = baslik, Aciklama = altYazi, Simge = simge, Renk = renk, Cizgili = false, Height = 76 };
        var yazi = new LabelControl
        {
            Text = metin, AutoSizeMode = LabelAutoSizeMode.Vertical, Width = En - 112, Location = new Point(88, 0),
            AllowHtmlString = false
        };
        yazi.Appearance.Font = MetinFontu;
        yazi.Appearance.ForeColor = Tema.Yazi;
        yazi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        var govde = new PanelControl { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder, BackColor = Tema.Kart };
        govde.Controls.Add(yazi);

        Controls.Add(govde);
        Controls.Add(_alt);
        Controls.Add(ust);
        ClientSize = new Size(En, ust.Height + yazi.Height + 24 + DiyalogAlti.Yukseklik);

        foreach (Control tasiyici in new Control[] { ust, govde, yazi }) tasiyici.MouseDown += Tasi;
    }

    public void Dugme(string metin, DugmeTuru tur, DialogResult sonuc, bool varsayilan = false, bool vazgec = false)
    {
        var dugme = new Tasarim.Dugme(metin, tur) { DialogResult = sonuc };
        dugme.Width = Math.Max(dugme.Width, 96);
        _alt.Controls.Add(dugme);
        if (varsayilan) AcceptButton = dugme;
        if (vazgec) CancelButton = dugme;
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        (AcceptButton as Control)?.Focus();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var cerceve = new Pen(Tema.Cizgi);
        e.Graphics.DrawRectangle(cerceve, 0, 0, Width - 1, Height - 1);
    }

    private void Tasi(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        ((Control)sender!).Capture = false;
        var mesaj = Message.Create(Handle, 0xA1, 2, IntPtr.Zero); // WM_NCLBUTTONDOWN, HTCAPTION
        WndProc(ref mesaj);
    }
}
