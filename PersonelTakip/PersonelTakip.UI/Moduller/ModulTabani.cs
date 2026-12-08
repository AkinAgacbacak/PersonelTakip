using System.Net.Http;
using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.UI.Tasarim;

namespace PersonelTakip.UI.Moduller;

/// <summary>Menüden açılan her ekranın atası.</summary>
[System.ComponentModel.DesignerCategory("Code")]
public abstract class ModulTabani : XtraUserControl
{
    // Pencere daralınca düğmeler taşmaz, alt satıra iner.
    private readonly FlowLayoutPanel _ust = new() { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8, 4, 8, 4), Visible = false };

    protected ModulTabani(Depolar depolar)
    {
        Depolar = depolar;
        BackColor = Govde.BackColor = _ust.BackColor = Tema.Zemin;
        Padding = new Padding(10, 8, 10, 8);
        Controls.Add(Govde);
        Controls.Add(_ust);
    }

    protected Depolar Depolar { get; }

    /// <summary>Üst satırın altında kalan alan.</summary>
    protected Panel Govde { get; } = new() { Dock = DockStyle.Fill };

    public abstract string Baslik { get; }

    /// <summary>Menüde görünen simge.</summary>
    public abstract string Simge { get; }

    /// <summary>Verileri veritabanından yeniden okur. Ekran her açıldığında çağrılır.</summary>
    public abstract void Yenile();

    /// <summary>Bildirimden gelinince ilgili kaydı seçer. Listesi olmayan ekranda bir şey yapmaz.</summary>
    public virtual void Odakla(int kayitId) { }

    /// <summary>Listelediği kayıt türü (ör. Personel). Başka ekrandaki bağlantılar bu ekrana bununla gelir.</summary>
    public virtual Type? KayitTuru => null;

    /// <summary>Arama ve süzgeçleri sıfırlar. Bağlantıyla gelinince önceki ziyaretten kalan süzgeç sonucu gizlemesin diye çağrılır.</summary>
    public virtual void Temizle() { }

    /// <summary>AnaForm bağlar: ekran türüne veya kayıt türüne göre kullanıcının görebildiği ekranı bulur.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Func<Type, ModulTabani?>? EkranBul { get; set; }

    /// <summary>AnaForm bağlar: ekranı menüde seçip açar.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Action<ModulTabani>? EkranAc { get; set; }

    /// <summary>Kullanıcı o ekranı görebiliyor mu? Göremiyorsa bağlantı da gösterilmez.</summary>
    protected bool Gidilebilir<TEkran>() where TEkran : ModulTabani => EkranBul?.Invoke(typeof(TEkran)) is TEkran;

    /// <summary>Başka ekrana geçer; <paramref name="hazirla"/> ekran açıldıktan sonra süzgeç, sekme veya dönem seçer.</summary>
    protected void Git<TEkran>(Action<TEkran>? hazirla = null) where TEkran : ModulTabani
    {
        if (EkranBul?.Invoke(typeof(TEkran)) is not TEkran ekran || EkranAc is null) return;
        EkranAc(ekran);
        ekran.Temizle();
        hazirla?.Invoke(ekran);
    }

    protected bool KaydaGidilebilir(Varlik? kayit) => kayit is not null && EkranBul?.Invoke(kayit.GetType()) is { } e && e != this;

    /// <summary>Kaydın kendi ekranını açıp satırını seçer (ör. izin satırındaki personel adı → Personel ekranı).</summary>
    protected void KaydaGit(Varlik kayit)
    {
        if (EkranBul?.Invoke(kayit.GetType()) is not { } ekran || ekran == this || EkranAc is null) return;
        EkranAc(ekran);
        ekran.Odakla(kayit.Id);
    }

    protected void Kontrol(Control kontrol)
    {
        if (kontrol is BaseEdit alan)
        {
            alan.Properties.AutoHeight = false;
            alan.Height = 36;
            alan.Margin = new Padding(4);
        }
        _ust.Controls.Add(kontrol);
        _ust.Visible = true;
    }

    /// <summary>Ekranın ana işi (ilk "Ana" düğme). Ctrl+N ve Insert bunu çalıştırır.</summary>
    private Action? _anaIslem;

    protected void UstDugme(string metin, Action islem, DugmeTuru tur = DugmeTuru.Normal)
    {
        var dugme = DugmeYap(metin, islem, tur);
        if (tur == DugmeTuru.Ana && _anaIslem is null)
        {
            _anaIslem = islem;
            Ipucu.Ver(dugme, $"{metin} (Ctrl+N)");
        }
        Kontrol(dugme);
    }

    /// <summary>Bütün ekranlarda: F5 yeniler, Ctrl+N / Insert ana işi açar.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F5)
        {
            Calistir(() => { });
            return true;
        }
        if (keyData is (Keys.Control | Keys.N) or Keys.Insert && _anaIslem is not null && Enabled)
        {
            BeginInvoke(_anaIslem);
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected static Dugme DugmeYap(string metin, Action islem, DugmeTuru tur = DugmeTuru.Normal)
    {
        var dugme = new Dugme(metin, tur);
        dugme.Click += (_, _) => islem();
        return dugme;
    }

    /// <summary>Konum okuma gibi bekleyen işler için. Ekran bu sırada kilitlenmez.</summary>
    protected async void CalistirAsync(Func<Task> islem)
    {
        Enabled = false;
        try
        {
            await islem();
            Yenile();
        }
        catch (Exception hata) when (hata is IsKuraliException or ArgumentException or HttpRequestException or TaskCanceledException)
        {
            Mesaj.Uyar(this, hata.Message);
        }
        finally
        {
            Enabled = true;
        }
    }

    /// <summary>Başka modülün açtığı pencereden sonra bu modülde çalıştırmak için.</summary>
    internal void CalistirDisaridan(Action islem) => Calistir(islem);

    /// <summary>İşlemi çalıştırır, iş kuralı hatasını uyarı olarak gösterir.</summary>
    protected void Calistir(Action islem)
    {
        try
        {
            islem();
            Yenile();
        }
        catch (Exception hata) when (hata is IsKuraliException or ArgumentException)
        {
            Mesaj.Uyar(this, hata.Message);
        }
    }
}
