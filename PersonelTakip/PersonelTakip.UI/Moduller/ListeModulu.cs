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
using DevExpress.XtraGrid.Views.Grid.ViewInfo;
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
    private readonly SearchControl _arama;
    private readonly Dictionary<string, Func<T, object?>> _hesaplilar = [];
    private Action<T>? _ciftTiklama;
    private readonly List<ComboBoxEdit> _suzgecKutulari = [];
    private string[] _sekmeAdlari = [];
    private readonly Dictionary<string, BaglantiBilgisi> _baglantilar = [];
    private (int Satir, GridColumn? Kolon) _ustundeki = (GridControl.InvalidRowHandle, null);

    /// <summary>Tıklanınca başka ekrana götüren hücre. Uygun değilse düz yazı gibi görünür.</summary>
    private record BaglantiBilgisi(string Ipucu, Func<T, bool> Uygun, Action<T> Git);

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
            else if (Bag(e.Column, satir) is { } bag) BeginInvoke(() => bag.Git(satir));
        };
        // Bağlantılı hücrenin üstüne gelince el imleci, altı çizili yazı ve ipucu.
        _gorunum.MouseMove += (_, e) => UstundekiniAyarla(_gorunum.CalcHitInfo(e.Location));
        _tablo.MouseLeave += (_, _) => UstundekiniAyarla(null);
        _tablo.ToolTipController = new DevExpress.Utils.ToolTipController();
        _tablo.ToolTipController.GetActiveObjectInfo += (_, e) =>
        {
            if (e.SelectedControl != _tablo) return;
            var yer = _gorunum.CalcHitInfo(e.ControlMousePosition);
            if (yer.InRowCell && _gorunum.GetRow(yer.RowHandle) is T s && Bag(yer.Column, s) is { } b)
                e.Info = new DevExpress.Utils.ToolTipControlInfo($"{yer.RowHandle}:{yer.Column.FieldName}", b.Ipucu);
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
            if (kisayol is not null && e.Modifiers == Keys.None && _gorunum.GetFocusedRow() is T odak && Islem(kisayol) is { } islem)
            {
                e.Handled = true;
                BeginInvoke(() => islem(odak));
                return;
            }
            if (e.KeyCode is not (Keys.Enter or Keys.Apps) || _satirIslemleri.Count == 0) return;
            e.Handled = true;
            MenuAc(new Point(40, 60));
        };
        // Çift tıklama: modülün seçtiği iş, yoksa "Düzenle", yoksa satırdaki ilk düğme.
        _gorunum.DoubleClick += (_, _) =>
        {
            var yer = _gorunum.CalcHitInfo(_tablo.PointToClient(MousePosition));
            if (!yer.InRowCell || yer.Column == _menuKolonu || _satirDugmeleri.ContainsKey(yer.Column)
                || _gorunum.GetRow(yer.RowHandle) is not T satir) return;
            var islem = _ciftTiklama ?? Islem("Düzenle")
                ?? _satirDugmeleri.Values.FirstOrDefault(d => d.Gorunur(satir))?.Islem;
            if (islem is not null) BeginInvoke(() => islem(satir));
        };
        _gorunum.CustomUnboundColumnData += (_, e) =>
        {
            if (e.IsGetData && e.Row is T satir && _hesaplilar.TryGetValue(e.Column.FieldName, out var deger)) e.Value = deger(satir);
        };

        _arama = new SearchControl { Client = _tablo, Width = 210, Name = "Ara" };
        _arama.Properties.NullValuePrompt = "Ara (Ctrl+F)";
        Kontrol(_arama);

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
    /// Kaydı seçip görünür yapar. Arama ve süzgeçler temizlenir ki kayıt gizli kalmasın;
    /// açık sekmede yoksa sırayla öbür sekmelere bakar.
    /// </summary>
    public override void Odakla(int kayitId)
    {
        Temizle();
        if (Sec()) return;
        for (var i = 0; i < _sekmeSayisi; i++)
        {
            _sekmeSec!(i);
            if (Sec()) return;
        }

        bool Sec()
        {
            for (var satir = 0; satir < _gorunum.RowCount; satir++)
                if (_gorunum.GetRow(satir) is T v && KayitId(v) == kayitId)
                {
                    _gorunum.FocusedRowHandle = satir;
                    _gorunum.SelectRow(satir);
                    _gorunum.MakeRowVisible(satir);
                    return true;
                }
            return false;
        }
    }

    public override Type? KayitTuru => typeof(Varlik).IsAssignableFrom(typeof(T)) ? typeof(T) : null;

    /// <summary>Satırın temsil ettiği kaydın numarası. Özet satırları (ör. DepartmanOzeti) bunu ezer.</summary>
    protected virtual int? KayitId(T satir) => (satir as Varlik)?.Id;

    /// <summary>Arama kutusuna yazar; başka ekrandan gelen bağlantılar kullanır.</summary>
    public void Ara(string metin)
    {
        _arama.Text = metin;
        _gorunum.ApplyFindFilter(metin);
    }

    /// <summary>Adıyla sekme seçer (ör. "Bekleyenler"). Öyle bir sekme yoksa bir şey yapmaz.</summary>
    public void SekmeSec(string ad)
    {
        var i = Array.IndexOf(_sekmeAdlari, ad);
        if (i >= 0) _sekmeSec!(i);
    }

    /// <summary>Adıyla süzgeç seçer (ör. "Departman" = "Muhasebe"). Değer listede yoksa süzgeç "Tümü" kalır.</summary>
    public void Suz(string ad, string? deger)
    {
        if (_suzgecKutulari.FirstOrDefault(k => k.Name == ad) is not { } kutu) return;
        kutu.EditValue = deger is not null && kutu.Properties.Items.Contains(deger) ? deger : Tumu;
    }

    public override void Temizle()
    {
        if (_arama.Text != "") Ara("");
        foreach (var kutu in _suzgecKutulari) kutu.EditValue = Tumu;
    }

    /// <summary>
    /// Kolonu bağlantı yapar: mavi yazı, üstüne gelince el imleci ve ipucu, tıklanınca <paramref name="git"/>.
    /// <paramref name="uygun"/> false dönen satırda (ör. zimmet sayısı 0) hücre düz yazı kalır.
    /// </summary>
    protected void Baglanti(string alan, string ipucu, Action<T> git, Func<T, bool>? uygun = null) =>
        _baglantilar[alan] = new BaglantiBilgisi(ipucu, uygun ?? (_ => true), git);

    /// <summary>
    /// "Personel.AdSoyad", "Departman.Ad" gibi başka bir kayda ait kolonlar kendiliğinden o kaydın ekranına bağlanır.
    /// Satırın kendisi Varlik değilse (ör. puantaj satırı) "AdSoyad" kolonu satırın Personel'ine bağlanır.
    /// </summary>
    private void KendiligindenBagla(string alan, string baslik)
    {
        var kok = alan.Contains('.') ? alan[..alan.IndexOf('.')]
            : alan == "AdSoyad" && !typeof(Varlik).IsAssignableFrom(typeof(T)) ? "Personel" : null;
        if (kok is null || typeof(T).GetProperty(kok) is not { } ozellik || !typeof(Varlik).IsAssignableFrom(ozellik.PropertyType)) return;
        Baglanti(alan, $"{baslik} kaydını aç", s => KaydaGit((Varlik)ozellik.GetValue(s)!),
            s => KaydaGidilebilir(ozellik.GetValue(s) as Varlik));
    }

    private BaglantiBilgisi? Bag(GridColumn? kolon, T satir) =>
        kolon is not null && _baglantilar.TryGetValue(kolon.FieldName, out var b) && b.Uygun(satir) ? b : null;

    private void UstundekiniAyarla(GridHitInfo? yer)
    {
        var yeni = yer is { InRowCell: true } && _gorunum.GetRow(yer.RowHandle) is T s && Bag(yer.Column, s) is not null
            ? (yer.RowHandle, yer.Column)
            : (GridControl.InvalidRowHandle, (GridColumn?)null);
        if (yeni == _ustundeki) return;
        var eski = _ustundeki;
        _ustundeki = yeni;
        if (eski.Kolon is not null) _gorunum.InvalidateRowCell(eski.Satir, eski.Kolon);
        if (yeni.Item2 is not null) _gorunum.InvalidateRowCell(yeni.Item1, yeni.Item2);
        _tablo.Cursor = yeni.Item2 is null ? Cursors.Default : Cursors.Hand;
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

    /// <summary>Çift tıklamada yapılacak iş. Verilmezse "Düzenle" işlemi veya satırdaki ilk düğme çalışır.</summary>
    protected void CiftTiklama(Action<T> islem) => _ciftTiklama = islem;

    private Action<T>? Islem(string metin) => _satirIslemleri.FirstOrDefault(i => i.Metin == metin).Islem;

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F))
        {
            _arama.Focus();
            _arama.SelectAll();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>Varlıkta olmayan, satırdan hesaplanan sütun (ör. kıdem, bugünkü durum). Sıralama ve aramada da çalışır.</summary>
    protected void Hesapli<TDeger>(string alan, string baslik, Func<T, TDeger> deger, string? bicim = null, bool toplam = false)
    {
        _hesaplilar[alan] = s => deger(s);
        Kolon(alan, baslik, bicim, toplam);
        var tur = Nullable.GetUnderlyingType(typeof(TDeger)) ?? typeof(TDeger);
        _gorunum.Columns[alan].UnboundType = tur == typeof(decimal) ? UnboundColumnType.Decimal
            : tur == typeof(int) ? UnboundColumnType.Integer
            : tur == typeof(DateTime) ? UnboundColumnType.DateTime
            : tur == typeof(string) ? UnboundColumnType.String
            : UnboundColumnType.Object;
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
        _suzgecKutulari.Add(kutu);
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
        _sekmeAdlari = sekmeler.Select(s => s.Ad).ToArray();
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
        if (_gorunum.Columns.Count == 1)
        {
            // İlk sütunun altında, arama ve süzgeçten sonra kalan kayıt sayısı.
            _gorunum.OptionsView.ShowFooter = true;
            kolon.Summary.Add(new GridColumnSummaryItem(SummaryItemType.Count, alan, "{0} kayıt"));
        }
        if (KisiKolonu(kolon)) kolon.MinWidth = 180;
        KendiligindenBagla(alan, baslik);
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
            var bagli = Bag(e.Column, satir) is not null;
            using var yazi = BaglantiFontu(e.Appearance.Font, e);
            Cizim.Yazi(g, e.DisplayText, yazi ?? e.Appearance.Font, new Rectangle(r.X + boy + 14, r.Y, r.Width - boy - 16, r.Height),
                bagli ? Tema.AnaRenk : Tema.Yazi, Cizim.Sol);
        }
        else if (Tema.DurumRengi(e.CellValue) is { } renk)
        {
            Zemin();
            Cizim.Rozet(g, e.DisplayText, renk, r);
        }
        else if (Bag(e.Column, satir) is not null && e.DisplayText != "")
        {
            // Bağlantı hücresi: mavi, üstüne gelinince altı çizili. Sayılar sağa yaslı kalır.
            Zemin();
            using var yazi = BaglantiFontu(e.Appearance.Font, e);
            var sag = e.Column.ColumnType != typeof(string) && e.CellValue is IConvertible and not string and not Enum;
            Cizim.Yazi(g, e.DisplayText, yazi ?? e.Appearance.Font, new Rectangle(r.X + 4, r.Y, r.Width - 10, r.Height), Tema.AnaRenk,
                sag ? TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding : Cizim.Sol);
        }

        void Zemin()
        {
            e.Appearance.FillRectangle(e.Cache, r);
            e.Handled = true;
        }
    }

    /// <summary>Fare bağlantı hücresinin üstündeyse altı çizili yazı tipi; değilse null.</summary>
    private Font? BaglantiFontu(Font font, RowCellCustomDrawEventArgs e) =>
        _ustundeki.Satir == e.RowHandle && _ustundeki.Kolon == e.Column ? new Font(font, font.Style | FontStyle.Underline) : null;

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
