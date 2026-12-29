using System.Globalization;
using DevExpress.XtraEditors;
using PersonelTakip.Core;
using PersonelTakip.Core.Entegrasyon;
using PersonelTakip.Data;
using PersonelTakip.UI.Formlar;

namespace PersonelTakip.UI;

static class Program
{
    [STAThread]
    static void Main()
    {
        // Tarih ve para, Windows dili ne olursa olsun Türkçe biçimde görünsün.
        var turkce = new CultureInfo("tr-TR");
        CultureInfo.CurrentCulture = turkce;
        CultureInfo.DefaultThreadCurrentCulture = turkce;

        ApplicationConfiguration.Initialize();
        Tema.Uygula();
        Turkce.Uygula();
        // DevExpress'in kendi çizdiği dosya penceresi klasörleri (OneDrive, Ağ) arayüz iş parçacığında taradığı için
        // donabiliyor. Xtra*FileDialog sınıfları bu ayarla Windows'un yerel penceresini açar.
        WindowsFormsSettings.UseDXDialogs = DevExpress.Utils.DefaultBoolean.False;

        try
        {
            var depolar = new Veritabani().DepolariOlustur();
            using var entegrasyon = new EntegrasyonServisi(depolar);
            entegrasyon.ApiyiBaslat();
            YapayZekaBaglantisi.Yukle(entegrasyon.Ayarlar);
            while (true)
            {
                using var giris = new GirisForm(depolar);
                if (giris.ShowDialog() != DialogResult.OK) return;
                if (giris.Sonuc!.SifreDegistirmeli)
                {
                    // Geçici şifreyle girildi: kendi şifresini belirlemeden ana ekran açılmaz.
                    using var ilk = new SifreForm(new KullaniciServisi(depolar.Kullanicilar), giris.Sonuc, eskiSor: false, ilkGiris: true);
                    if (ilk.ShowDialog() != DialogResult.OK) continue;
                }

                using var ana = new AnaForm(depolar, entegrasyon, giris.Sonuc!) { WindowState = FormWindowState.Maximized };
                Application.Run(ana);
                if (!ana.OturumKapatildi) return;
            }
        }
        catch (Microsoft.Data.SqlClient.SqlException hata)
        {
            Mesaj.Hata(null, "Veritabanına bağlanılamadı", hata.Message);
        }
    }
}
