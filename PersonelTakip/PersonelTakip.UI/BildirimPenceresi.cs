using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI;

/// <summary>
/// Bildirimin açılmış hâli: mesaj, ilgili kaydın ayrıntıları ve kayıt bir ekranda görülebiliyorsa o ekrana giden düğme.
/// "Git" seçilirse <see cref="DialogResult.Yes"/> döner.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
sealed class BildirimPenceresi : XtraForm
{
    private const int En = 520;
    private static readonly Font MetinFontu = Tema.Font(10F);
    private static readonly Font EtiketFontu = Tema.Font(9F);
    private static readonly Font DegerFontu = Tema.Font(9.5F, FontStyle.Bold);

    public BildirimPenceresi(Bildirim b, BildirimDetayi detay, string simge, Color renk, string? hedefEkran)
    {
        FormBorderStyle = FormBorderStyle.None;
        FormBorderEffect = FormBorderEffect.Shadow;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        KeyPreview = true;
        BackColor = Tema.Kart;
        Text = b.Baslik;

        var ust = new DiyalogBasligi
        {
            Baslik = b.Baslik, Aciklama = $"{b.Tur.Metin()} · {b.Zaman:dd.MM.yyyy HH:mm}", Simge = simge, Renk = renk
        };
        var govde = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Kart, Padding = new Padding(24, 16, 24, 12) };
        var y = 16;
        if (b.Metin != "" && !detay.Satirlar.Any(s => Equals(s.Deger, b.Metin)))
        {
            var yazi = Etiket(b.Metin, MetinFontu, Tema.Yazi, En - 48);
            yazi.Location = new Point(24, y);
            govde.Controls.Add(yazi);
            y += yazi.Height + 14;
        }

        if (detay.Satirlar.Count > 0)
        {
            var baslik = Etiket("AYRINTILAR", Tema.Font(8.5F, FontStyle.Bold), Tema.SolukYazi, En - 48);
            baslik.Location = new Point(24, y);
            govde.Controls.Add(baslik);
            y += baslik.Height + 6;
            foreach (var (etiket, deger) in detay.Satirlar)
            {
                var sol = Etiket(etiket, EtiketFontu, Tema.SolukYazi, 150);
                var sag = Etiket(Bicimle(deger), DegerFontu, Tema.Yazi, En - 48 - 160);
                sol.Location = new Point(24, y);
                sag.Location = new Point(24 + 160, y);
                govde.Controls.Add(sol);
                govde.Controls.Add(sag);
                y += Math.Max(sol.Height, sag.Height) + 8;
            }
        }
        else if (detay.Kaynak != BildirimKaynagi.Yok)
        {
            var yok = Etiket("İlgili kayıt bulunamadı; silinmiş olabilir.", EtiketFontu, Tema.SolukYazi, En - 48);
            yok.Location = new Point(24, y);
            govde.Controls.Add(yok);
            y += yok.Height + 8;
        }

        var alt = new DiyalogAlti();
        var kapat = new Tasarim.Dugme("Kapat", hedefEkran is null ? DugmeTuru.Ana : DugmeTuru.Normal) { DialogResult = DialogResult.Cancel };
        kapat.Width = Math.Max(kapat.Width, 96);
        alt.Controls.Add(kapat);
        CancelButton = kapat;
        AcceptButton = kapat;
        if (hedefEkran is not null)
        {
            var git = new Tasarim.Dugme($"{hedefEkran} ekranına git", DugmeTuru.Ana) { DialogResult = DialogResult.Yes };
            alt.Controls.Add(git);
            AcceptButton = git;
        }

        Controls.Add(govde);
        Controls.Add(alt);
        Controls.Add(ust);
        ClientSize = new Size(En, ust.Height + y + 8 + DiyalogAlti.Yukseklik);
        foreach (Control tasiyici in new Control[] { ust, govde }) tasiyici.MouseDown += Tasi;
    }

    private static LabelControl Etiket(string metin, Font font, Color renk, int en)
    {
        var etiket = new LabelControl
        {
            Text = metin, AutoSizeMode = LabelAutoSizeMode.Vertical, Width = en, AllowHtmlString = false
        };
        etiket.Appearance.Font = font;
        etiket.Appearance.ForeColor = renk;
        etiket.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        return etiket;
    }

    /// <summary>Saati olmayan tarih yalnızca gün olarak, enum Türkçe karşılığıyla yazılır.</summary>
    internal static string Bicimle(object? deger) => deger switch
    {
        DateTime t when t.TimeOfDay == TimeSpan.Zero => $"{t:dd.MM.yyyy}",
        DateTime t => $"{t:dd.MM.yyyy HH:mm}",
        Enum e => e.Metin(),
        _ => deger?.ToString() ?? ""
    };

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
