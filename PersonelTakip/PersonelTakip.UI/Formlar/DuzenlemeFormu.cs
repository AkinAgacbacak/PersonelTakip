using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraLayout;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Formlar;

/// <summary>
/// Kaydet/İptal düğmeli veri giriş formlarının atası. Alt sınıf alanlarını ve sonucu tanımlar.
/// Üstte simgeli başlık, altta gri düğme şeridi vardır; etiketler alanların üstünde durur ve yükseklik alanlara göre ayarlanır.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
public abstract class DuzenlemeFormu : XtraForm
{
    private const int En = 460;

    private readonly LayoutControl _duzen = new() { Dock = DockStyle.Fill, BackColor = Tema.Kart };
    private readonly DiyalogAlti _alt = new();

    /// <param name="yukseklik">Eski sabit yükseklik. Artık alanlardan hesaplanır; yalnızca alt sınır olarak kullanılır.</param>
    protected DuzenlemeFormu(string baslik, int yukseklik, string kaydetMetni = "Kaydet", string iptalMetni = "İptal")
    {
        Text = baslik;
        BackColor = Tema.Kart;
        ClientSize = new Size(En, yukseklik);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Ust.Baslik = baslik;
        _duzen.Root.Padding = new DevExpress.XtraLayout.Utils.Padding(14, 14, 12, 4);
        _duzen.Root.GroupBordersVisible = false;

        var kaydet = new Dugme(kaydetMetni, DugmeTuru.Ana);
        var iptal = new Dugme(iptalMetni) { DialogResult = DialogResult.Cancel };
        kaydet.Width = Math.Max(kaydet.Width, 110);
        iptal.Width = Math.Max(iptal.Width, 96);
        kaydet.Click += (_, _) => Dene();
        _alt.Controls.Add(iptal); // İlk eklenen en sağda durur.
        _alt.Controls.Add(kaydet);

        Controls.Add(_duzen);
        Controls.Add(_alt);
        Controls.Add(Ust);
        AcceptButton = kaydet;
        CancelButton = iptal;
    }

    /// <summary>Simgeli başlık. Alt sınıf simgesini, rengini ve açıklamasını <see cref="Gorunum"/> ile verir.</summary>
    private protected DiyalogBasligi Ust { get; } = new();

    protected void Gorunum(string simge, Color renk, string aciklama, string? baslik = null)
    {
        Ust.Simge = simge;
        Ust.Renk = renk;
        Ust.Aciklama = aciklama;
        if (baslik is not null) Ust.Baslik = baslik;
    }

    /// <summary>Pencere yüksekliği alanlara göre ayarlanır; böylece alan eklemek için sayı hesaplamak gerekmez.</summary>
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        // Başlık, bant ve alt satırlar gibi yanaşan her parça kendi yüksekliğini getirir.
        var seritler = Controls.Cast<Control>().Where(c => c.Visible && c.Dock is DockStyle.Top or DockStyle.Bottom).Sum(c => c.Height);
        // Çok alanlı formlar küçük ekranda taşmasın: ekrana sığmayan kısım kaydırılır.
        var sigan = Screen.FromControl(this).WorkingArea.Height - (Height - ClientSize.Height) - 40;
        ClientSize = new Size(En, Math.Min(seritler + _duzen.Root.MinSize.Height + 8, sigan));
    }

    protected abstract void SonucuOlustur();

    protected T Alan<T>(string etiket, T kontrol) where T : Control
    {
        kontrol.Name = etiket;
        var oge = _duzen.AddItem(etiket, kontrol);
        oge.TextLocation = DevExpress.Utils.Locations.Top;
        oge.Padding = new DevExpress.XtraLayout.Utils.Padding(10, 10, 6, 6);
        oge.AppearanceItemCaption.ForeColor = Tema.Yazi;
        return kontrol;
    }

    protected static TimeEdit SaatAlani(double saat)
    {
        var alan = new TimeEdit { Time = DateTime.Today.AddHours(saat) };
        alan.Properties.MaskSettings.Set("mask", "HH:mm");
        return alan;
    }

    protected static LookUpEdit Secim<T>(List<T> liste, string baslik, string bosMetin = "Seçin", string gorunen = "Ad") where T : Varlik
    {
        var secim = new LookUpEdit();
        secim.Properties.DataSource = liste;
        secim.Properties.DisplayMember = gorunen;
        secim.Properties.ValueMember = nameof(Varlik.Id);
        secim.Properties.NullText = bosMetin;
        secim.Properties.Columns.Add(new LookUpColumnInfo(gorunen, baslik));
        return secim;
    }

    protected static SpinEdit SayiAlani(int deger, int enAz, int enCok)
    {
        var alan = new SpinEdit();
        alan.Properties.IsFloatValue = false;
        alan.Properties.MinValue = enAz;
        alan.Properties.MaxValue = enCok;
        alan.EditValue = deger; // Sınırlardan sonra verilir; önce verilirse alt sınıra çekilir.
        return alan;
    }

    protected static TextEdit SifreAlani()
    {
        var alan = new TextEdit();
        alan.Properties.UseSystemPasswordChar = true;
        return alan;
    }

    /// <summary>Alanların altına, ince çizgiyle ayrılmış açıklamalı bir düğme satırı ekler.</summary>
    protected void AltSatir(string baslik, params SimpleButton[] dugmeler)
    {
        var satir = new PanelControl { Dock = DockStyle.Bottom, Height = 92, BackColor = Tema.Kart, BorderStyle = BorderStyles.NoBorder };
        satir.Paint += (_, e) =>
        {
            using var cizgi = new Pen(Tema.Cizgi);
            e.Graphics.DrawLine(cizgi, 24, 0, satir.Width - 24, 0);
        };
        var yazi = new LabelControl { Text = baslik, Location = new Point(24, 14) };
        yazi.Appearance.ForeColor = Tema.SolukYazi;
        satir.Controls.Add(yazi);
        var x = 24;
        foreach (var dugme in dugmeler)
        {
            dugme.Location = new Point(x, 40);
            dugme.Height = 36;
            satir.Controls.Add(dugme);
            x += dugme.Width + 10;
        }
        Controls.Add(satir);
        satir.BringToFront();
        _duzen.BringToFront(); // Yanaşma sırası: doldurulan alan en son yerleşir.
    }

    /// <summary>Başlığın yerine kendi bandını koyan formlar (ör. giriş ekranı) için.</summary>
    protected void BasligiGizle() => Ust.Visible = false;

    protected static LookUpEdit PersonelSecimi(List<Personel> personeller)
    {
        var secim = new LookUpEdit();
        secim.Properties.DataSource = personeller;
        secim.Properties.DisplayMember = nameof(Personel.AdSoyad);
        secim.Properties.ValueMember = nameof(Personel.Id);
        secim.Properties.NullText = "Seçin";
        secim.Properties.Columns.Add(new LookUpColumnInfo(nameof(Personel.AdSoyad), "Personel"));
        return secim;
    }

    protected static Personel Secilen(LookUpEdit secim) =>
        secim.GetSelectedDataRow() as Personel ?? throw new IsKuraliException("Personel seçin.");

    private void Dene()
    {
        try
        {
            SonucuOlustur();
            DialogResult = DialogResult.OK;
        }
        catch (Exception hata) when (hata is IsKuraliException or ArgumentException)
        {
            Mesaj.Uyar(this, hata.Message);
        }
    }
}
