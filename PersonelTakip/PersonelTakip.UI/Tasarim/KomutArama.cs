using System.Globalization;
using DevExpress.XtraEditors;

namespace PersonelTakip.UI.Tasarim;

/// <summary>Ctrl+K ile açılan arama: ekran adı yazınca ekrana, personel adı yazınca kaydına gider.</summary>
[System.ComponentModel.DesignerCategory("Code")]
sealed class KomutArama : XtraForm
{
    /// <summary>Listede bir satır. Tur: "Ekran" veya "Personel".</summary>
    public sealed record Oge(string Ad, string Tur, string Simge, Action Ac);

    private const int SatirYuksekligi = 40;
    private const int EnCok = 8;
    private static readonly Font AdFontu = Tema.Font(10F);
    private static readonly Font TurFontu = Tema.KucukYazi;
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly List<Oge> _hepsi;
    private readonly TextEdit _kutu = new() { Dock = DockStyle.Top };
    private readonly Liste _liste;
    private List<Oge> _sonuc = [];
    private int _secili;
    private bool _kapaniyor;

    public KomutArama(List<Oge> ogeler)
    {
        _hepsi = ogeler;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        KeyPreview = true;
        BackColor = Tema.Kart;
        Padding = new Padding(1); // Kenar çizgisi OnPaint'te.
        Width = 520;

        _kutu.Properties.AutoHeight = false;
        _kutu.Height = 48;
        _kutu.Properties.Appearance.Font = Tema.Font(12F);
        _kutu.Properties.Appearance.Options.UseFont = true;
        _kutu.Properties.NullValuePrompt = "Ekran veya personel ara";
        _kutu.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _kutu.Properties.Padding = new Padding(12, 0, 12, 0);
        _kutu.EditValueChanging += (_, e) => Suz(e.NewValue as string ?? "");

        _liste = new Liste(this) { Dock = DockStyle.Fill };
        Controls.Add(_liste);
        Controls.Add(_kutu);
        Suz("");
        Deactivate += (_, _) => { if (!_kapaniyor) Close(); };
    }

    /// <summary>Pencereyi sahibin üst ortasında açar.</summary>
    public void Goster(Form sahip)
    {
        Location = new Point(sahip.Left + (sahip.Width - Width) / 2, sahip.Top + 96);
        Show(sahip);
        _kutu.Focus();
    }

    /// <summary>
    /// Sorguya uyan öğelerin sırası. Düşük puan önde: ad sorguyla başlıyorsa 0, bir kelimesi başlıyorsa 1,
    /// içinde geçiyorsa 2. Uymuyorsa null. Türkçe harfler ve büyük-küçük harf fark etmez ("sube" → "Şube Ekle").
    /// </summary>
    public static int? Puan(string sorgu, string ad)
    {
        var s = Sadelestir(sorgu.Trim());
        if (s == "") return 0;
        var a = Sadelestir(ad);
        if (a.StartsWith(s)) return 0;
        if (a.Split(' ').Any(k => k.StartsWith(s))) return 1;
        return a.Contains(s) ? 2 : null;
    }

    private static string Sadelestir(string metin) => new(metin.ToLower(Turkce).Select(c => c switch
    {
        'ç' => 'c', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ş' => 's', 'ü' => 'u', _ => c
    }).ToArray());

    private void Suz(string sorgu)
    {
        _sonuc = _hepsi.Select(o => (Oge: o, Puan: Puan(sorgu, o.Ad)))
            .Where(x => x.Puan is not null)
            .OrderBy(x => x.Puan).ThenBy(x => x.Oge.Tur == "Ekran" ? 0 : 1).ThenBy(x => x.Oge.Ad, StringComparer.Create(Turkce, true))
            .Take(EnCok).Select(x => x.Oge).ToList();
        _secili = 0;
        Height = _kutu.Height + 2 + Math.Max(1, _sonuc.Count) * SatirYuksekligi + 8;
        _liste.Invalidate();
    }

    private void Calistir(int sira)
    {
        if (sira < 0 || sira >= _sonuc.Count) return;
        var oge = _sonuc[sira];
        Close();
        oge.Ac();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Escape:
                Close();
                return true;
            case Keys.Enter:
                Calistir(_secili);
                return true;
            case Keys.Down or Keys.Up when _sonuc.Count > 0:
                _secili = (_secili + (keyData == Keys.Down ? 1 : -1) + _sonuc.Count) % _sonuc.Count;
                _liste.Invalidate();
                return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _kapaniyor = true;
        base.OnFormClosing(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var kalem = new Pen(Tema.Kenar);
        e.Graphics.DrawRectangle(kalem, 0, 0, Width - 1, Height - 1);
    }

    /// <summary>Sonuç satırları: simge, ad, sağda tür. Seçili satır vişne zeminli.</summary>
    [System.ComponentModel.DesignerCategory("Code")]
    private sealed class Liste : Control
    {
        private readonly KomutArama _sahip;

        public Liste(KomutArama sahip)
        {
            _sahip = sahip;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                | ControlStyles.UserPaint, true);
            Cursor = Cursors.Hand;
            MouseMove += (_, e) =>
            {
                var sira = (e.Y - 4) / SatirYuksekligi;
                if (sira == _sahip._secili || sira < 0 || sira >= _sahip._sonuc.Count) return;
                _sahip._secili = sira;
                Invalidate();
            };
            MouseClick += (_, e) => _sahip.Calistir((e.Y - 4) / SatirYuksekligi);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Tema.Kart);
            using (var kalem = new Pen(Tema.Cizgi)) g.DrawLine(kalem, 0, 0, Width, 0);
            if (_sahip._sonuc.Count == 0)
            {
                Cizim.Yazi(g, "Eşleşen ekran veya personel yok", AdFontu, new Rectangle(16, 4, Width - 32, SatirYuksekligi),
                    Tema.SolukYazi, Cizim.Sol);
                return;
            }
            for (var i = 0; i < _sahip._sonuc.Count; i++)
            {
                var oge = _sahip._sonuc[i];
                var r = new Rectangle(4, 4 + i * SatirYuksekligi, Width - 8, SatirYuksekligi);
                var secili = i == _sahip._secili;
                if (secili) Cizim.Doldur(g, r, 4, Tema.AnaRenkZemin);
                var renk = secili ? Tema.AnaRenk : Tema.SolukYazi;
                Cizim.Simge(g, oge.Simge, 11F, new Rectangle(r.X + 8, r.Y, 28, r.Height), renk);
                Cizim.Yazi(g, oge.Ad, AdFontu, new Rectangle(r.X + 44, r.Y, r.Width - 140, r.Height), secili ? Tema.AnaRenk : Tema.Yazi, Cizim.Sol);
                Cizim.Yazi(g, oge.Tur, TurFontu, new Rectangle(r.Right - 96, r.Y, 84, r.Height), Tema.SolukYazi,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
    }
}
