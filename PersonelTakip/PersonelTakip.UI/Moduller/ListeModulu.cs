using System.Diagnostics;
using System.IO;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.Utils.Menu;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>
/// Üstte arama, süzgeç ve düğmeler, altta kart içinde tablo bulunan ekranların atası.
/// Satır işlemleri, yazdırma ve dışa aktarma hepsinde hazırdır.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
public abstract class ListeModulu<T> : ModulTabani where T : class
{
    private const string Tumu = "Tümü";
    private static readonly Font DugmeFontu = Tema.Font(9F, FontStyle.Bold);

    private readonly GridControl _tablo = new() { Dock = DockStyle.Fill };
    private readonly GridView _gorunum;
    private readonly List<(string Metin, Action<T> Islem)> _satirIslemleri = [];
    private readonly List<Func<T, bool>> _suzgecler = [];
    private readonly List<Action<List<T>>> _suzgecDoldur = [];
    private readonly Dictionary<GridColumn, SatirDugmesi> _satirDugmeleri = [];
    private GridColumn? _menuKolonu;
    private GridColumn? _zamanKolonu;
    private Func<T, Color>? _zamanRengi;
    private bool _dolduruluyor;
    private Action<int>? _sekmeSec;
    private int _sekmeSayisi;

    private record SatirDugmesi(string Metin, DugmeTuru Tur, Action<T> Islem, Func<T, bool> Gorunur);

    protected ListeModulu(Depolar depolar) : base(depolar)
    {
        _gorunum = new GridView(_tablo);
        _tablo.MainView = _gorunum;
        Gorunum();

        _gorunum.CustomColumnDisplayText += (_, e) => { if (e.Value is Enum deger) e.DisplayText = deger.Metin(); };
        _gorunum.CustomDrawCell += HucreCiz;
        _gorunum.CustomDrawEmptyForeground += (_, e) =>
            Cizim.Yazi(e.Graphics, "Gösterilecek kayıt yok", Tema.BuyukYazi, e.Bounds, Tema.SolukYazi);
        _gorunum.RowCellClick += (_, e) =>
        {
            if (e.Button != MouseButtons.Left || _gorunum.GetRow(e.RowHandle) is not T satir) return;
            if (e.Column == _menuKolonu) MenuAc(e.Location);
            else if (_satirDugmeleri.TryGetValue(e.Column, out var d) && d.Gorunur(satir)) BeginInvoke(() => d.Islem(satir));
        };
        _gorunum.PopupMenuShowing += (_, e) =>
        {
            if (!e.HitInfo.InRow || _satirIslemleri.Count == 0) return;
            e.Allow = false;
            MenuAc(e.Point);
        };
        _gorunum.KeyDown += (_, e) =>
        {
            // F2 ve Del, satır menüsündeki "Düzenle" ve "Sil" ile aynı işi yapar; yalnızca tablo odaktayken.
            var kisayol = e.KeyCode switch { Keys.F2 => "Düzenle", Keys.Delete => "Sil", _ => null };
            if (kisayol is not null && e.Modifiers == Keys.None && _gorunum.GetFocusedRow() is T odak
                && _satirIslemleri.FirstOrDefault(s => s.Metin == kisayol) is { Islem: { } islem })
            {
                e.Handled = true;
                BeginInvoke(() => islem(odak));
                return;
            }
            if (e.KeyCode is not (Keys.Enter or Keys.Apps) || _satirIslemleri.Count == 0) return;
            e.Handled = true;
            MenuAc(new Point(40, 60));
        };

        var arama = new SearchControl { Client = _tablo, Width = 210, Name = "Ara" };
        arama.Properties.NullValuePrompt = "Ara (Ctrl+F)";
        Kontrol(arama);

        _tablo.SizeChanged += (_, _) => { if (_tablo.DataSource is not null && _tablo.IsHandleCreated) Sigdir(); };

        var kart = new Kart { Dock = DockStyle.Fill };
        kart.Controls.Add(_tablo);
        Govde.Controls.Add(kart);
    }

    protected abstract List<T> Verileri();

    public override void Yenile()
    {
        var veriler = Verileri();
        _dolduruluyor = true;
        _suzgecDoldur.ForEach(doldur => doldur(veriler));
        _dolduruluyor = false;
        _tablo.DataSource = veriler.Where(v => _suzgecler.All(uygun => uygun(v))).ToList();
        Sigdir();
    }

    /// <summary>
    /// Kaydı seçip görünür yapar. Açık sekmede yoksa sırayla öbür sekmelere bakar; süzgeç ve arama kutusu temizlenmez.
    /// </summary>
    public override void Odakla(int kayitId)
    {
        if (Sec()) return;
        for (var i = 0; i < _sekmeSayisi; i++)
        {
            _sekmeSec!(i);
            if (Sec()) return;
        }

        bool Sec()
        {
            for (var satir = 0; satir < _gorunum.RowCount; satir++)
                if (_gorunum.GetRow(satir) is Varlik v && v.Id == kayitId)
                {
                    _gorunum.FocusedRowHandle = satir;
                    _gorunum.SelectRow(satir);
                    _gorunum.MakeRowVisible(satir);
                    return true;
                }
            return false;
        }
    }

    /// <summary>Kolonlar sığıyorsa genişliği paylaşır. Sığmıyorsa metin kesilmez, tablo yana kayar.</summary>
    private void Sigdir()
    {
        if (_menuKolonu is not null) _menuKolonu.VisibleIndex = _gorunum.Columns.Count; // "..." hep en sağda.
        if (_gorunum.RowCount == 0)
        {
            _gorunum.OptionsView.ColumnAutoWidth = true;
            return;
        }
        _gorunum.OptionsView.ColumnAutoWidth = false;
        _gorunum.BestFitColumns();
        foreach (GridColumn k in _gorunum.Columns)
            if (k != _menuKolonu && k != _zamanKolonu && !_satirDugmeleri.ContainsKey(k))
                k.Width += KisiKolonu(k) ? 48 : Tema.DurumRengi(_gorunum.GetRowCellValue(0, k)) is not null ? 34 : 8;
        _gorunum.OptionsView.ColumnAutoWidth =
            _gorunum.Columns.Sum(k => k.Width) <= _tablo.Width - SystemInformation.VerticalScrollBarWidth;
    }

    /// <summary>Satırın sonundaki "..." menüsüne ekler. Menü sağ tık ve Enter ile de açılır.</summary>
    protected void SatirIslemi(string metin, Action<T> islem)
    {
        _satirIslemleri.Add((metin, islem));
        _menuKolonu ??= IslemKolonu("Menu", 44);
    }

    /// <summary>Doğrudan satırda duran düğme. Yalnızca uygun satırlarda görünür.</summary>
    protected void SatirdaDugme(string metin, DugmeTuru tur, Func<T, bool> gorunur, Action<T> islem) =>
        _satirDugmeleri[IslemKolonu(metin, TextRenderer.MeasureText(metin, DugmeFontu).Width + 30)] = new SatirDugmesi(metin, tur, islem, gorunur);

    /// <summary>Listedeki değerlere göre kendini dolduran açılır süzgeç.</summary>
    protected void Suzgec(string ad, Func<T, string?> deger)
    {
        var kutu = new ComboBoxEdit { Width = 150, Name = ad, ToolTip = ad };
        kutu.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        kutu.Properties.CustomDisplayText += (_, e) => { if (Equals(e.Value, Tumu)) e.DisplayText = $"{ad}: {Tumu}"; };
        kutu.EditValue = Tumu;
        kutu.EditValueChanged += (_, _) => { if (!_dolduruluyor) Yenile(); };
        _suzgecler.Add(v => Equals(kutu.EditValue, Tumu) || deger(v) == kutu.EditValue as string);
        _suzgecDoldur.Add(veriler =>
        {
            var degerler = veriler.Select(deger).Where(d => !string.IsNullOrEmpty(d)).Distinct().Order().ToArray();
            kutu.Properties.Items.Clear();
            kutu.Properties.Items.Add(Tumu);
            kutu.Properties.Items.AddRange(degerler!);
            if (!kutu.Properties.Items.Contains(kutu.EditValue)) kutu.EditValue = Tumu;
        });
        Kontrol(kutu);
    }

    /// <summary>Yan yana sekmeler. İlk sekme açık başlar.</summary>
    protected void Sekmeler(params (string Ad, Func<T, bool> Uygun)[] sekmeler)
    {
        var secili = 0;
        var dugmeler = sekmeler.Select((s, i) => new Dugme(s.Ad, i == 0 ? DugmeTuru.Ana : DugmeTuru.Normal)).ToArray();
        _suzgecler.Add(v => sekmeler[secili].Uygun(v));
        _sekmeSayisi = sekmeler.Length;
        _sekmeSec = i =>
        {
            secili = i;
            foreach (var x in dugmeler) x.Tur = x == dugmeler[i] ? DugmeTuru.Ana : DugmeTuru.Normal;
            Yenile();
        };
        foreach (var d in dugmeler)
        {
            d.Click += (_, _) => _sekmeSec(Array.IndexOf(dugmeler, d));
            Kontrol(d);
        }
    }

    /// <summary>Alt sınıf kendi düğmelerinden sonra çağırır.</summary>
    protected void CiktiDugmeleri(DugmeTuru tur = DugmeTuru.Normal)
    {
        var menu = new DXPopupMenu();
        menu.Items.Add(new DXMenuItem("Yazdır", (_, _) => _tablo.ShowRibbonPrintPreview()));
        menu.Items.Add(new DXMenuItem("Excel", (_, _) => DisaAktar("Excel dosyası|*.xlsx", _tablo.ExportToXlsx)));
        menu.Items.Add(new DXMenuItem("PDF", (_, _) => DisaAktar("PDF dosyası|*.pdf", _tablo.ExportToPdf)));
        Kontrol(Dugme.Menulu("Dışa Aktar", tur, menu));
    }

    protected void Kolon(string alan, string baslik, string? bicim = null, bool toplam = false)
    {
        var kolon = _gorunum.Columns.AddVisible(alan, baslik);
        if (KisiKolonu(kolon)) kolon.MinWidth = 180;
        if (bicim is not null)
        {
            kolon.DisplayFormat.FormatType = FormatType.Custom;
            kolon.DisplayFormat.FormatString = bicim;
        }
        if (toplam)
        {
            _gorunum.OptionsView.ShowFooter = true;
            kolon.Summary.Add(new GridColumnSummaryItem(SummaryItemType.Sum, alan, "{0:n2}"));
        }
    }

    /// <summary>İlk kolonu, satırları birbirine bağlayan zaman çizgisi olarak çizer.</summary>
    protected void ZamanCizgisi(string alan, string baslik, Func<T, Color> renk)
    {
        Kolon(alan, baslik, "dd.MM.yyyy HH:mm");
        _zamanKolonu = _gorunum.Columns[alan];
        _zamanKolonu.MinWidth = _zamanKolonu.MaxWidth = 170;
        _zamanRengi = renk;
    }

    private void Gorunum()
    {
        _tablo.LookAndFeel.UseDefaultLookAndFeel = true;
        _gorunum.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _gorunum.OptionsBehavior.Editable = false;
        _gorunum.OptionsView.ShowGroupPanel = false;
        _gorunum.OptionsView.ShowIndicator = false;
        _gorunum.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        _gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        _gorunum.OptionsSelection.EnableAppearanceHotTrackedRow = DefaultBoolean.True;
        _gorunum.FocusRectStyle = DrawFocusRectStyle.None;
        _gorunum.FixedLineWidth = 1;
        _gorunum.RowHeight = Tema.SatirYuksekligi;
        _gorunum.ColumnPanelRowHeight = 36;
        Action yogunluk = () => _gorunum.RowHeight = Tema.SatirYuksekligi;
        Tema.TabloYogunluguDegisti += yogunluk;
        Disposed += (_, _) => Tema.TabloYogunluguDegisti -= yogunluk;

        var a = _gorunum.Appearance;
        Boya(a.Row, Tema.Kart, Tema.Yazi);
        Boya(a.Empty, Tema.Kart, Tema.Yazi);
        Boya(a.FocusedRow, Cizim.Karistir(Tema.AnaRenk, Color.White, 0.92), Tema.Yazi);
        Boya(a.HideSelectionRow, Cizim.Karistir(Tema.AnaRenk, Color.White, 0.95), Tema.Yazi);
        Boya(a.HotTrackedRow, Tema.Zemin, Tema.Yazi);
        Boya(a.HorzLine, Tema.Cizgi, Tema.Cizgi);
        a.HeaderPanel.Font = DugmeFontu;
        a.HeaderPanel.ForeColor = Tema.SolukYazi;
        a.HeaderPanel.Options.UseFont = a.HeaderPanel.Options.UseForeColor = true;

        static void Boya(AppearanceObject g, Color zemin, Color yazi)
        {
            g.BackColor = zemin;
            g.ForeColor = yazi;
            g.Options.UseBackColor = g.Options.UseForeColor = true;
        }
    }

    private static bool KisiKolonu(GridColumn kolon) => kolon.FieldName.EndsWith("AdSoyad");

    private GridColumn IslemKolonu(string ad, int en)
    {
        var kolon = _gorunum.Columns.AddVisible($"Islem{ad}", " ");
        kolon.UnboundDataType = typeof(string);
        kolon.OptionsColumn.AllowSort = DefaultBoolean.False;
        kolon.OptionsColumn.AllowSize = false;
        kolon.OptionsColumn.Printable = DefaultBoolean.False; // Düğmeler Excel ve PDF'e gitmez.
        kolon.OptionsColumn.FixedWidth = true;
        kolon.Fixed = FixedStyle.Right; // Tablo yana kaysa da düğmeler görünür kalır.
        kolon.OptionsFilter.AllowFilter = false;
        kolon.MinWidth = kolon.MaxWidth = kolon.Width = en;
        return kolon;
    }

    private void MenuAc(Point yer)
    {
        if (_gorunum.GetFocusedRow() is not T satir) return;
        var menu = new DXPopupMenu();
        foreach (var (metin, islem) in _satirIslemleri) menu.Items.Add(new DXMenuItem(metin, (_, _) => islem(satir)));
        menu.ShowPopup(_tablo, yer);
    }

    private void HucreCiz(object? sender, RowCellCustomDrawEventArgs e)
    {
        if (_gorunum.GetRow(e.RowHandle) is not T satir) return;
        var r = e.Bounds;
        var g = e.Graphics;
        if (e.Column == _menuKolonu)
        {
            Zemin();
            Cizim.Simge(g, Simgeler.Daha, 11F, r, Tema.SolukYazi);
        }
        else if (_satirDugmeleri.TryGetValue(e.Column, out var d))
        {
            Zemin();
            if (!d.Gorunur(satir)) return;
            var boy = Math.Min(28, r.Height - 6);
            var kutu = new Rectangle(r.X + 3, r.Y + (r.Height - boy) / 2, r.Width - 7, boy);
            var ana = d.Tur == DugmeTuru.Ana; // Ana dolu vişne; Normal ve Tehlike çerçeveli (bkz. Dugme).
            Cizim.Doldur(g, kutu, 4, ana ? Tema.AnaRenk : Tema.Kart, ana ? null : Tema.Kenar);
            Cizim.Yazi(g, d.Metin, DugmeFontu, kutu, ana ? Color.White : Dugme.Renk(d.Tur));
        }
        else if (e.Column == _zamanKolonu)
        {
            Zemin();
            var x = r.X + 138;
            using (var kalem = new Pen(Cizim.Karistir(Tema.AnaRenk, Color.White, 0.6), 2)) g.DrawLine(kalem, x, r.Y, x, r.Bottom);
            Cizim.Daire(g, new RectangleF(x - 7, r.Y + r.Height / 2F - 7, 14, 14), Color.White);
            Cizim.Daire(g, new RectangleF(x - 6, r.Y + r.Height / 2F - 6, 12, 12), _zamanRengi!(satir));
            Cizim.Yazi(g, e.DisplayText, e.Appearance.Font, new Rectangle(r.X + 8, r.Y, 120, r.Height), Tema.SolukYazi, Cizim.Sol);
        }
        else if (KisiKolonu(e.Column) && e.DisplayText != "")
        {
            Zemin();
            var boy = Math.Min(32, r.Height - 8);
            Cizim.Avatar(g, e.DisplayText, new Rectangle(r.X + 6, r.Y + (r.Height - boy) / 2, boy, boy));
            Cizim.Yazi(g, e.DisplayText, e.Appearance.Font, new Rectangle(r.X + boy + 14, r.Y, r.Width - boy - 16, r.Height), Tema.Yazi, Cizim.Sol);
        }
        else if (Tema.DurumRengi(e.CellValue) is { } renk)
        {
            Zemin();
            Cizim.Rozet(g, e.DisplayText, renk, r);
        }

        void Zemin()
        {
            e.Appearance.FillRectangle(e.Cache, r);
            e.Handled = true;
        }
    }

    private void DisaAktar(string filtre, Action<string> kaydet)
    {
        using var pencere = new XtraSaveFileDialog { Filter = filtre, FileName = Baslik };
        if (pencere.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            kaydet(pencere.FileName);
            Process.Start(new ProcessStartInfo(pencere.FileName) { UseShellExecute = true });
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException
            or System.ComponentModel.Win32Exception)
        {
            Mesaj.Uyar(this, hata.Message);
        }
    }
}
