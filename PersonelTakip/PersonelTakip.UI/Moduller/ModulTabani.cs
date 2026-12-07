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

    protected void UstDugme(string metin, Action islem, DugmeTuru tur = DugmeTuru.Normal) => Kontrol(DugmeYap(metin, islem, tur));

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
