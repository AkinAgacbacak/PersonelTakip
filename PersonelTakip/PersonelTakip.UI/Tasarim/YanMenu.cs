using DevExpress.XtraBars.Navigation;
using PersonelTakip.UI.Moduller;

namespace PersonelTakip.UI.Tasarim;

/// <summary>Lacivert menü. Simgeler fareyle büyür ve parlar, seçili satır yumuşakça aydınlanır, panel 300 ms'de daralır.</summary>
sealed class YanMenu : IDisposable
{
    private const int Genis = 236;
    private const int Dar = 64;

    private static readonly Font GrupFontu = Tema.Font(8F, FontStyle.Bold);
    private static readonly Font SatirFontu = Tema.Font(9.75F);
    private static readonly Font SeciliFont = Tema.Font(9.75F, FontStyle.Bold);

    private readonly AccordionControl _menu;
    private readonly Dictionary<AccordionControlElement, (Canlandirma Ustunde, Canlandirma Secili)> _gecisler = [];
    private readonly Canlandirma _daralma;
    private AccordionControlElement? _ustundeki;
    private bool _dar;

    public YanMenu(AccordionControl menu, Control panel)
    {
        _menu = menu;
        _daralma = new Canlandirma(v =>
        {
            panel.Width = (int)Math.Round(Genis - (Genis - Dar) * v);
            menu.Invalidate();
        }, Tema.MenuSuresi);

        panel.Width = Genis;
        panel.BackColor = menu.BackColor = menu.Appearance.AccordionControl.BackColor = Tema.Lacivert;
        menu.ItemHeight = 38;
        menu.GroupHeight = 34;
        // Dar menüde yazı alt satıra inip satırı büyütmesin.
        menu.Appearance.Group.Normal.TextOptions.WordWrap = menu.Appearance.Item.Normal.TextOptions.WordWrap = DevExpress.Utils.WordWrap.NoWrap;
        menu.ShowGroupExpandButtons = false;
        menu.ExpandGroupOnHeaderClick = false;
        menu.ScrollBarMode = ScrollBarMode.Touch;
        menu.CustomDrawElement += Ciz;
        menu.MouseMove += (_, e) => Ustunde(menu.CalcHitInfo(e.Location).ItemInfo?.Element);
        menu.MouseLeave += (_, _) => Ustunde(null);
        menu.SelectedElementChanged += (_, e) =>
        {
            foreach (var (oge, gecis) in _gecisler) gecis.Secili.Git(oge == e.Element ? 1 : 0);
        };
    }

    public void GrupEkle(string ad, IEnumerable<ModulTabani> moduller)
    {
        var grup = new AccordionControlElement(ElementStyle.Group) { Text = ad, Expanded = true };
        foreach (var modul in moduller)
        {
            var oge = new AccordionControlElement(ElementStyle.Item) { Text = modul.Baslik, Tag = modul, Hint = modul.Baslik };
            _gecisler[oge] = (new Canlandirma(_ => _menu.Invalidate()), new Canlandirma(_ => _menu.Invalidate(), 250));
            grup.Elements.Add(oge);
        }
        _menu.Elements.Add(grup);
    }

    public void Sec(ModulTabani modul) => _menu.SelectedElement = _gecisler.Keys.First(o => o.Tag == modul);

    public void Daralt()
    {
        _dar = !_dar;
        _daralma.Git(_dar ? 1 : 0);
    }

    public void Dispose()
    {
        _daralma.Dispose();
        foreach (var (ustunde, secili) in _gecisler.Values)
        {
            ustunde.Dispose();
            secili.Dispose();
        }
    }

    private void Ustunde(AccordionControlElement? oge)
    {
        if (oge == _ustundeki) return;
        if (_ustundeki is not null && _gecisler.TryGetValue(_ustundeki, out var eski)) eski.Ustunde.Git(0);
        _ustundeki = oge;
        if (oge is not null && _gecisler.TryGetValue(oge, out var yeni)) yeni.Ustunde.Git(1);
    }

    private void Ciz(object? sender, CustomDrawElementEventArgs e)
    {
        e.Handled = true;
        var g = e.Graphics;
        var r = new Rectangle(0, e.ObjectInfo.HeaderBounds.Y, _menu.Width, e.ObjectInfo.HeaderBounds.Height); // Panelin tam eni.
        using (var zemin = new SolidBrush(Tema.Lacivert)) g.FillRectangle(zemin, r);
        var yaziOrani = 1 - _daralma.Deger;

        if (!_gecisler.TryGetValue(e.Element, out var gecis))
        {
            if (yaziOrani > 0.5)
            {
                Cizim.Yazi(g, e.Element.Text.ToUpper(), GrupFontu, new Rectangle(r.X + 20, r.Y + 8, r.Width - 24, r.Height - 8),
                    Cizim.Karistir(Tema.Lacivert, Tema.MenuYazi, 0.85), Cizim.Sol);
                return;
            }
            using var kalem = new Pen(Tema.LacivertAcik);
            g.DrawLine(kalem, r.X + 18, r.Y + r.Height / 2, r.Right - 18, r.Y + r.Height / 2);
            return;
        }

        var (u, s) = (gecis.Ustunde.Deger, gecis.Secili.Deger);
        var kutu = new RectangleF(r.X + 8, r.Y + 2, r.Width - 16, r.Height - 4);
        for (var i = 3; i > 0 && s > 0; i--) // Seçili satırın çevresindeki hafif parlama.
            Cizim.Doldur(g, RectangleF.Inflate(kutu, i, i / 2F), 8 + i, Color.FromArgb((int)(14 * s), 150, 190, 255));
        Cizim.Doldur(g, kutu, 8, Cizim.Karistir(Tema.Lacivert, Tema.LacivertAcik, Math.Max(s, u * 0.6)));

        var parlaklik = Math.Max(u, s);
        var simge = new Rectangle(r.X + 16, r.Y, 32, r.Height);
        for (var i = 4; i > 0 && parlaklik > 0; i--)
            Cizim.Daire(g, new RectangleF(simge.X + 16 - 3 * i, r.Y + r.Height / 2F - 3 * i, 6 * i, 6 * i),
                Color.FromArgb((int)(12 * parlaklik), Color.White));
        Cizim.Simge(g, ((ModulTabani)e.Element.Tag).Simge, u > 0.5 ? 13F : 12F, simge, Cizim.Karistir(Tema.MenuYazi, Color.White, parlaklik));
        if (yaziOrani > 0.3)
            Cizim.Yazi(g, e.Element.Text, s > 0.5 ? SeciliFont : SatirFontu, new Rectangle(r.X + 56 + (int)(3 * u), r.Y, r.Width - 66, r.Height),
                Cizim.Karistir(Tema.Lacivert, Cizim.Karistir(Tema.MenuYazi, Color.White, parlaklik), yaziOrani), Cizim.Sol);
    }
}
