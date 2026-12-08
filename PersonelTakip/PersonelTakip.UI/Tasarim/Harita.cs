using System.Collections.Concurrent;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.Http;
using DevExpress.XtraEditors;
using PersonelTakip.Core;

namespace PersonelTakip.UI.Tasarim;

/// <summary>
/// Şubenin yerini ve izinli uzaklığı sokak haritasında gösterir. Görüntü OpenStreetMap'ten gelir:
/// uygulamanın adı ve bakılan bölge o sunucuya iletilir. Konumu girilmemiş şubede internete çıkılmaz.
/// Görüntü alınamazsa daire ve işaret düz zeminde görünür.
/// </summary>
[System.ComponentModel.DesignerCategory("Code")]
class Harita : XtraUserControl
{
    private static readonly Font KaynakFontu = Tema.Font(8F);

    private readonly Dugme _yakin = new("+") { Size = new Size(36, 36), AccessibleName = "Yakınlaştır" };
    private readonly Dugme _uzak = new("−") { Size = new Size(36, 36), AccessibleName = "Uzaklaştır" };
    private Sube? _sube;
    private int _yakinlik;

    public Harita()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        _yakin.Location = new Point(8, 8);
        _uzak.Location = new Point(8, 48);
        _yakin.Click += (_, _) => Yakinlastir(1);
        _uzak.Click += (_, _) => Yakinlastir(-1);
        Controls.AddRange([_yakin, _uzak]);
        Goster(null);
    }

    public void Goster(Sube? sube)
    {
        _sube = sube;
        _yakin.Visible = _uzak.Visible = sube?.Konum is not null;
        _yakinlik = 0;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Tema.Zemin);
        if (_sube?.Konum is not { } konum)
        {
            Cizim.Yazi(g, _sube is null ? "Şube seçilmedi." : "Bu şubenin konumu girilmemiş.\nKonum doğrulaması yapılmaz.",
                Font, ClientRectangle, Tema.SolukYazi, Cizim.Orta & ~TextFormatFlags.SingleLine | TextFormatFlags.WordBreak);
            return;
        }
        if (_yakinlik == 0) _yakinlik = UygunYakinlik(konum, _sube.YaricapMetre);

        // Web Mercator: dünya, her yakınlıkta kenarı 256 * 2^z piksel olan bir karedir.
        var kare = 1 << _yakinlik;
        var enlem = konum.Enlem * Math.PI / 180;
        var merkezX = (konum.Boylam + 180) / 360 * kare * HaritaKareleri.Boyut;
        var merkezY = (1 - Math.Asinh(Math.Tan(enlem)) / Math.PI) / 2 * kare * HaritaKareleri.Boyut;
        var solX = merkezX - Width / 2.0;
        var ustY = merkezY - Height / 2.0;

        for (var x = (int)Math.Floor(solX / HaritaKareleri.Boyut); x * HaritaKareleri.Boyut < solX + Width; x++)
            for (var y = (int)Math.Floor(ustY / HaritaKareleri.Boyut); y * HaritaKareleri.Boyut < ustY + Height; y++)
                if (y >= 0 && y < kare && HaritaKareleri.Al(_yakinlik, (x % kare + kare) % kare, y, this) is { } resim)
                    g.DrawImage(resim, (int)Math.Round(x * HaritaKareleri.Boyut - solX), (int)Math.Round(y * HaritaKareleri.Boyut - ustY),
                        HaritaKareleri.Boyut, HaritaKareleri.Boyut);

        var yaricap = (float)(_sube.YaricapMetre / MetrePiksel(konum, _yakinlik));
        var (ox, oy) = (Width / 2F, Height / 2F);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var dolgu = new SolidBrush(Color.FromArgb(60, Tema.AnaRenk)))
            g.FillEllipse(dolgu, ox - yaricap, oy - yaricap, 2 * yaricap, 2 * yaricap);
        using (var kalem = new Pen(Tema.AnaRenk, 2))
            g.DrawEllipse(kalem, ox - yaricap, oy - yaricap, 2 * yaricap, 2 * yaricap);
        Cizim.Daire(g, new RectangleF(ox - 9, oy - 9, 18, 18), Color.White);
        Cizim.Daire(g, new RectangleF(ox - 6, oy - 6, 12, 12), Tema.AnaRenk);

        const string kaynak = "© OpenStreetMap katkıda bulunanlar";
        var en = TextRenderer.MeasureText(kaynak, KaynakFontu).Width + 8;
        var kutu = new Rectangle(Width - en, Height - 18, en, 18);
        g.FillRectangle(Brushes.White, kutu);
        Cizim.Yazi(g, kaynak, KaynakFontu, kutu, Tema.SolukYazi);
    }

    private void Yakinlastir(int fark)
    {
        _yakinlik = Math.Clamp(_yakinlik + fark, 5, HaritaKareleri.EnYakin);
        Invalidate();
    }

    /// <summary>Daire haritaya sığsın, ama olabildiğince yakın olsun.</summary>
    private int UygunYakinlik(Konum konum, int yaricapMetre)
    {
        var z = HaritaKareleri.EnYakin;
        while (z > 5 && 2 * yaricapMetre / MetrePiksel(konum, z) > Math.Max(60, Math.Min(Width, Height)) * 0.8) z--;
        return z;
    }

    private static double MetrePiksel(Konum konum, int yakinlik) =>
        156543.03 * Math.Cos(konum.Enlem * Math.PI / 180) / (1 << yakinlik);
}

/// <summary>
/// Harita karelerini indirir ve saklar. OpenStreetMap kuralları: istek uygulamanın adını taşır,
/// aynı anda en çok iki istek gider, kareler en az 7 gün yeniden istenmez.
/// </summary>
static class HaritaKareleri
{
    public const int Boyut = 256;
    public const int EnYakin = 18;

    private static readonly string Klasor = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PersonelTakip", "Harita");
    private static readonly HttpClient Istemci = IstemciOlustur();
    private static readonly SemaphoreSlim Sira = new(2);
    private static readonly ConcurrentDictionary<string, Task<Bitmap?>> Kareler = new();

    /// <summary>Kare hazırsa döndürür. Değilse indirmeyi başlatır, bitince kontrolü yeniden çizdirir.</summary>
    public static Bitmap? Al(int z, int x, int y, Control kontrol)
    {
        var ad = $"{z}/{x}/{y}.png";
        var kare = Kareler.GetOrAdd(ad, a => Task.Run(() => Getir(a)));
        if (kare.IsCompleted) return kare.IsCompletedSuccessfully ? kare.Result : null;
        kare.ContinueWith(_ =>
        {
            try { kontrol.BeginInvoke(kontrol.Invalidate); }
            catch (InvalidOperationException) { /* Ekran bu sırada kapanmış. */ }
        }, TaskScheduler.Default);
        return null;
    }

    private static async Task<Bitmap?> Getir(string ad)
    {
        var dosya = Path.Combine(Klasor, ad.Replace('/', '_'));
        await Sira.WaitAsync();
        try
        {
            if (!File.Exists(dosya) || File.GetLastWriteTimeUtc(dosya) < DateTime.UtcNow.AddDays(-7))
            {
                // Hata yanıtı istisna olur; "engellendi" görüntüsü önbelleğe girmez.
                var veri = await Istemci.GetByteArrayAsync(ad);
                Directory.CreateDirectory(Klasor);
                await File.WriteAllBytesAsync(dosya, veri);
            }
            using var akis = new MemoryStream(await File.ReadAllBytesAsync(dosya));
            using var resim = Image.FromStream(akis);
            return new Bitmap(resim);
        }
        catch (Exception hata) when (hata is HttpRequestException or TaskCanceledException or IOException
            or UnauthorizedAccessException or ArgumentException)
        {
            return null; // İnternet yoksa düz zemin kalır. Uygulama yeniden açılınca tekrar denenir.
        }
        finally
        {
            Sira.Release();
        }
    }

    private static HttpClient IstemciOlustur()
    {
        var istemci = new HttpClient { BaseAddress = new Uri("https://tile.openstreetmap.org/"), Timeout = TimeSpan.FromSeconds(10) };
        istemci.DefaultRequestHeaders.UserAgent.ParseAdd("PersonelTakip/1.0");
        return istemci;
    }
}
